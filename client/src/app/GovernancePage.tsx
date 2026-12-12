import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { Actor } from '../shared/api';
import type { Account } from './types/Governance/Account';
import type { Audit } from './types/Governance/Audit';
import type { Page } from './types/Governance/Page';
import type { Roles } from './types/Governance/Roles';
import type { Role } from './types/Governance/Role';

const root = '/admin/governance';

export function GovernancePage({
  actor,
  onDenied,
}: {
  actor: Actor;
  onDenied: () => void;
}) {
  const [tab, setTab] = useState<'roles' | 'accounts' | 'audit'>('roles');
  const [page, setPage] = useState(1);
  const [reload, setReload] = useState(0);
  const [roles, setRoles] = useState<Roles | null>(null);
  const [accounts, setAccounts] = useState<Page<Account> | null>(null);
  const [audit, setAudit] = useState<Page<Audit> | null>(null);
  const [selected, setSelected] = useState<Role | null>(null);
  const [target, setTarget] = useState<Account | null>(null);
  const [name, setName] = useState('');
  const [codes, setCodes] = useState<string[]>([]);
  const [roleId, setRoleId] = useState('');
  const [roleChoices, setRoleChoices] = useState<Role[]>([]);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const can = (code: string) => actor.permissions.includes(code);
  const canRoles = can('roles.manage');
  const canAccounts =
    can('roles.assign') ||
    can('users.suspend') ||
    can('users.reinstate') ||
    can('teachers.activation.reissue');
  const canAudit = can('audit.read');
  const currentTab =
    tab === 'roles' && !canRoles ? (canAccounts ? 'accounts' : 'audit') : tab;
  function clear() {
    setRoles(null);
    setAccounts(null);
    setAudit(null);
    setTarget(null);
    setSelected(null);
    setRoleChoices([]);
    setRoleId('');
    setName('');
    setCodes([]);
  }
  function fail(e: unknown) {
    if (e instanceof ApiError && (e.status === 401 || e.status === 403)) {
      clear();
      onDenied();
      setError(
        e.code === 'identity.step_up_required'
          ? 'Cần xác thực MFA gần đây (step-up).'
          : 'Cần MFA hoặc quyền hiện hành / scope phù hợp.'
      );
    } else setError(e instanceof Error ? e.message : 'Yêu cầu thất bại.');
  }
  useEffect(() => {
    let active = true;
    clear();
    setError('');
    void (async () => {
      try {
        if (currentTab === 'roles') {
          const value = await api<Roles>(root + '/roles?page=' + page);
          if (active) setRoles(value);
        } else if (currentTab === 'accounts') {
          const value = await api<Page<Account>>(
            root + '/accounts?page=' + page
          );
          if (active) setAccounts(value);
          if (canRoles && can('roles.assign')) {
            const choices = await api<Roles>(root + '/roles?page=1');
            if (active)
              setRoleChoices(
                choices.roles.items.filter(x => x.editable && !x.archived)
              );
          }
        } else {
          const value = await api<Page<Audit>>(root + '/audit?page=' + page);
          if (active) setAudit(value);
        }
      } catch (e) {
        if (active) fail(e);
      }
    })();
    return () => {
      active = false;
    };
  }, [actor.id, actor.permissions.join('|'), currentTab, page, reload]);
  function switchTab(next: typeof tab) {
    setTab(next);
    setPage(1);
    setNotice('');
    clear();
  }
  async function mutate(path: string, body: object) {
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await api(root + path, { ...body, expectedAccountId: actor.id });
      setNotice('Đã lưu thay đổi.');
      clear();
      setReload(v => v + 1);
      onDenied();
    } catch (e) {
      fail(e);
      if (e instanceof ApiError && e.status === 409) {
        clear();
        setReload(v => v + 1);
        setNotice('Dữ liệu đã thay đổi. Hãy chọn lại đối tượng.');
      }
    } finally {
      setBusy(false);
    }
  }
  async function lookup(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setTarget(null);
    setError('');
    const id = String(
      new FormData(e.currentTarget).get('account') ?? ''
    ).trim();
    setBusy(true);
    try {
      setTarget(
        await api<Account>(root + '/accounts/' + encodeURIComponent(id))
      );
    } catch (error) {
      fail(error);
    } finally {
      setBusy(false);
    }
  }
  const edit = (role: Role) => {
    setSelected(role);
    setName(role.name);
    setCodes(role.permissions);
  };
  const more =
    currentTab === 'roles'
      ? roles?.roles.hasMore
      : currentTab === 'accounts'
        ? accounts?.hasMore
        : audit?.hasMore;
  return (
    <section className="panel">
      <h2>Quản trị hệ thống</h2>
      <p>
        Yêu cầu MFA hiện hành; thao tác nhạy cảm yêu cầu step-up trong 5 phút.
        Chỉ quyền được phép cấp mới xuất hiện.
      </p>
      <div className="actions">
        {canRoles && (
          <button onClick={() => switchTab('roles')}>Quản lý role</button>
        )}
        {canAccounts && (
          <button onClick={() => switchTab('accounts')}>
            Quản lý tài khoản
          </button>
        )}
        {canAudit && (
          <button onClick={() => switchTab('audit')}>Nhật ký audit</button>
        )}
        <button
          className="secondary"
          onClick={() => setReload(v => v + 1)}
        >
          Tải lại dữ liệu quản trị
        </button>
      </div>
      {notice && <p role="status">{notice}</p>}
      {error && <p role="alert">{error}</p>}
      {currentTab === 'roles' && roles && (
        <>
          <h3>Role hiện hành</h3>
          <ul>
            {roles.roles.items.map(role => (
              <li key={role.id}>
                <strong>{role.name}</strong> ·{' '}
                {role.archived ? 'Đã lưu trữ' : 'Active'}
                <p className="breakable">
                  {role.permissions.join(' · ') || 'Không có quyền'}
                </p>
                {role.editable && (
                  <button
                    disabled={busy}
                    onClick={() => edit(role)}
                  >
                    Sửa {role.name}
                  </button>
                )}
              </li>
            ))}
          </ul>
          <form
            onSubmit={e => {
              e.preventDefault();
              void mutate(
                selected ? '/roles/' + selected.id + '/update' : '/roles',
                {
                  name,
                  permissions: codes,
                  revision: selected?.revision,
                }
              );
            }}
          >
            <h3>{selected ? 'Cập nhật role' : 'Tạo role'}</h3>
            <label>
              Tên role
              <input
                value={name}
                onChange={e => setName(e.target.value)}
                maxLength={256}
                required
              />
            </label>
            <fieldset>
              <legend>Quyền được phép cấp</legend>
              {roles.grantable.map(code => (
                <label key={code}>
                  <input
                    type="checkbox"
                    checked={codes.includes(code)}
                    onChange={e =>
                      setCodes(old =>
                        e.target.checked
                          ? [...old, code]
                          : old.filter(x => x !== code)
                      )
                    }
                  />
                  {code}
                </label>
              ))}
            </fieldset>
            <button disabled={busy}>
              {selected ? 'Lưu role' : 'Tạo role'}
            </button>
            {selected && (
              <>
                <button
                  type="button"
                  className="secondary"
                  onClick={() => {
                    setSelected(null);
                    setName('');
                    setCodes([]);
                  }}
                >
                  Hủy sửa
                </button>
                <button
                  type="button"
                  disabled={busy}
                  onClick={() =>
                    void mutate('/roles/' + selected.id + '/archive', {
                      revision: selected.revision,
                    })
                  }
                >
                  Lưu trữ role
                </button>
              </>
            )}
          </form>
        </>
      )}
      {currentTab === 'accounts' && accounts && (
        <>
          <h3>Tài khoản trong scope</h3>
          <form onSubmit={lookup}>
            <label>
              ID tài khoản
              <input
                name="account"
                required
              />
            </label>
            <button disabled={busy}>Tìm tài khoản</button>
          </form>
          <ul>
            {accounts.items.map(account => (
              <li key={account.id}>
                <span className="breakable">{account.id}</span> · {account.kind}
                <button
                  disabled={busy}
                  onClick={() => {
                    setTarget(account);
                    setRoleId('');
                  }}
                >
                  Chọn {account.id.slice(0, 8)}
                </button>
              </li>
            ))}
          </ul>
          {target && (
            <section>
              <h3>Chi tiết tài khoản</h3>
              <p className="breakable">
                {target.id} · {target.kind} · {target.activation} ·{' '}
                {target.suspended ? 'Suspended' : 'Active'} · Epoch{' '}
                {target.epoch}
              </p>
              {target.kind === 'Teacher' &&
                target.activation === 'PendingActivation' &&
                can('teachers.activation.reissue') && (
                  <form
                    onSubmit={e => {
                      e.preventDefault();
                      const reason = String(
                        new FormData(e.currentTarget).get('reason') ?? ''
                      );
                      void mutate(
                        '/accounts/' +
                          target.id +
                          '/teacher-activation/reissue',
                        {
                          expectedRevision: target.revision,
                          requestId: crypto.randomUUID(),
                          reason,
                        }
                      );
                    }}
                  >
                    <label>
                      Lý do cấp lại kích hoạt
                      <textarea
                        name="reason"
                        required
                        maxLength={1000}
                      />
                    </label>
                    <button disabled={busy}>Cấp lại kích hoạt</button>
                  </form>
                )}
              {can('roles.assign') && target.id !== actor.id && (
                <form
                  onSubmit={e => {
                    e.preventDefault();
                    const role = roleChoices.find(x => x.id === roleId);
                    if (role)
                      void mutate('/accounts/' + target.id + '/membership', {
                        roleId: role.id,
                        roleRevision: role.revision,
                        expectedEpoch: target.epoch,
                        assign: !target.roleIds.includes(role.id),
                      });
                  }}
                >
                  <label>
                    Role
                    <select
                      aria-label="Role"
                      value={roleId}
                      onChange={e => setRoleId(e.target.value)}
                      required
                    >
                      <option value="">Chọn role</option>
                      {roleChoices.map(role => (
                        <option
                          value={role.id}
                          key={role.id}
                        >
                          {role.name}
                        </option>
                      ))}
                    </select>
                  </label>
                  <button disabled={busy || !roleId}>
                    {target.roleIds.includes(roleId)
                      ? 'Thu hồi role'
                      : 'Gán role'}
                  </button>
                </form>
              )}
              {target.id !== actor.id &&
                can(target.suspended ? 'users.reinstate' : 'users.suspend') && (
                  <form
                    onSubmit={e => {
                      e.preventDefault();
                      const reason = String(
                        new FormData(e.currentTarget).get('reason') ?? ''
                      );
                      void mutate('/accounts/' + target.id + '/suspension', {
                        revision: target.revision,
                        suspend: !target.suspended,
                        reason,
                      });
                    }}
                  >
                    <label>
                      Lý do
                      <textarea
                        name="reason"
                        maxLength={1000}
                        required
                      />
                    </label>
                    <button disabled={busy}>
                      {target.suspended
                        ? 'Khôi phục tài khoản'
                        : 'Đình chỉ tài khoản'}
                    </button>
                  </form>
                )}
            </section>
          )}
        </>
      )}
      {currentTab === 'audit' && audit && (
        <>
          <h3>Audit trong scope</h3>
          <ul>
            {audit.items.map(item => (
              <li key={item.id}>
                <strong>{item.action}</strong> · {item.outcome}
                <p className="breakable">
                  {item.targetType} · {item.targetId} · {item.occurredAt}
                </p>
              </li>
            ))}
          </ul>
        </>
      )}
      <div className="actions">
        <button
          disabled={page <= 1 || busy}
          onClick={() => setPage(p => p - 1)}
        >
          Trang trước
        </button>
        <button
          disabled={!more || busy}
          onClick={() => setPage(p => p + 1)}
        >
          Trang sau
        </button>
      </div>
    </section>
  );
}
