import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api } from '../shared/api';
import type { Actor } from '../shared/api';
import type { Detail } from './types/ReportModeration/Detail';
import type { Page } from './types/ReportModeration/Page';

const root = '/admin/reports';
const states = ['Open', 'Assigned', 'Resolved', 'Dismissed'];
const actions = ['Assign', 'Investigate', 'Resolve', 'Dismiss'];
const label: Record<string, string> = {
  Open: 'Mới tiếp nhận',
  Assigned: 'Đang xử lý',
  Resolved: 'Đã giải quyết',
  Dismissed: 'Đã bác bỏ',
  Assign: 'Phân công',
  Investigate: 'Điều tra',
  Resolve: 'Giải quyết',
  Dismiss: 'Bác bỏ',
};
const err = (e: unknown) =>
  e instanceof Error ? e.message : 'Yêu cầu thất bại.';

export function ReportModerationPage({ actor }: { actor: Actor }) {
  const [page, setPage] = useState(1),
    [stage, setStage] = useState('');
  const [queue, setQueue] = useState<Page | null>(null),
    [detail, setDetail] = useState<Detail | null>(null);
  const [reload, setReload] = useState(0),
    [selected, setSelected] = useState('');
  const [error, setError] = useState(''),
    [busy, setBusy] = useState(false);
  const [action, setAction] = useState(''),
    [remediation, setRemediation] = useState('');
  const request = useRef<{ fingerprint: string; key: string } | null>(null);
  const lock = useRef(false),
    alive = useRef(false);
  const permissions = actor.permissions.join('|');
  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);
  useEffect(() => {
    const clear = () => {
      setQueue(null);
      setDetail(null);
      setSelected('');
      setReload(x => x + 1);
    };
    window.addEventListener('focus', clear);
    return () => window.removeEventListener('focus', clear);
  }, []);
  useEffect(() => {
    const abort = new AbortController();
    setQueue(null);
    setDetail(null);
    setSelected('');
    setError('');
    async function load() {
      try {
        const value = await api<Page>(
          root + '?page=' + page + (stage ? '&stage=' + stage : ''),
          undefined,
          abort.signal
        );
        const current = await api<Actor>('/auth/me', undefined, abort.signal);
        if (
          !abort.signal.aborted &&
          current.id === actor.id &&
          current.permissions.includes('admin.access') &&
          current.permissions.slice().sort().join('|') ===
            actor.permissions.slice().sort().join('|')
        )
          setQueue(value);
      } catch (e) {
        if (!abort.signal.aborted) setError(err(e));
      }
    }
    void load();
    return () => abort.abort();
  }, [page, stage, actor.id, permissions, reload]);
  useEffect(() => {
    setDetail(null);
    setAction('');
    setRemediation('');
    if (!selected) return;
    const abort = new AbortController();
    async function load() {
      try {
        const value = await api<Detail>(
          root + '/' + selected,
          undefined,
          abort.signal
        );
        const current = await api<Actor>('/auth/me', undefined, abort.signal);
        if (
          !abort.signal.aborted &&
          current.id === actor.id &&
          current.permissions.includes('admin.access') &&
          current.permissions.slice().sort().join('|') ===
            actor.permissions.slice().sort().join('|') &&
          value.item.id === selected
        )
          setDetail(value);
      } catch (e) {
        if (!abort.signal.aborted) setError(err(e));
      }
    }
    void load();
    return () => abort.abort();
  }, [selected, actor.id, permissions]);
  const allowed = detail
    ? actions.filter(
        a =>
          ({
            Assign: detail.canAssign,
            Investigate: detail.canInvestigate,
            Resolve: detail.canResolve,
            Dismiss: detail.canDismiss,
          })[a]
      )
    : [];
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!detail || !allowed.includes(action) || lock.current) return;
    const form = new FormData(e.currentTarget);
    const input = {
      expectedAccountId: actor.id,
      expectedRevision: detail.item.revision,
      action,
      reason: String(form.get('reason') ?? '').trim(),
      outcome:
        action === 'Resolve' || action === 'Dismiss'
          ? String(form.get('outcome') ?? '').trim()
          : null,
      assigneeId:
        action === 'Assign' ? String(form.get('assignee') ?? '') : null,
      remediation: action === 'Resolve' && remediation ? remediation : null,
      expectedTargetRevision:
        action === 'Resolve' && remediation
          ? (detail.remediations.find(x => x.action === remediation)
              ?.targetRevision ?? null)
          : null,
    };
    const fingerprint = JSON.stringify({ id: detail.item.id, ...input });
    if (request.current?.fingerprint !== fingerprint)
      request.current = { fingerprint, key: crypto.randomUUID() };
    lock.current = true;
    setBusy(true);
    setError('');
    try {
      await api(root + '/' + detail.item.id + '/decision', {
        ...input,
        requestKey: request.current.key,
      });
      if (alive.current) {
        request.current = null;
        setDetail(null);
        setSelected('');
        setReload(x => x + 1);
      }
    } catch (e) {
      if (alive.current) {
        setDetail(null);
        setSelected('');
        setQueue(null);
        setError(err(e));
      }
    } finally {
      lock.current = false;
      if (alive.current) setBusy(false);
    }
  }
  return (
    <section
      className="panel"
      aria-label="Kiểm duyệt báo cáo"
    >
      <h2>Kiểm duyệt báo cáo và tranh chấp</h2>
      <p>
        Chỉ hồ sơ trong phạm vi được cấp. Thao tác quyết định yêu cầu MFA và xác
        minh gần đây.
      </p>
      <label>
        Trạng thái báo cáo
        <select
          value={stage}
          onChange={e => {
            setStage(e.target.value);
            setPage(1);
          }}
        >
          <option value="">Tất cả</option>
          {states.map(s => (
            <option
              key={s}
              value={s}
            >
              {label[s]}
            </option>
          ))}
        </select>
      </label>
      <button
        className="secondary"
        disabled={busy}
        onClick={() => {
          setQueue(null);
          setDetail(null);
          setSelected('');
          setReload(x => x + 1);
        }}
      >
        Tải lại hàng đợi
      </button>
      {error && <p role="alert">{error}</p>}
      {queue && (
        <>
          <p>{queue.total} hồ sơ</p>
          <ul>
            {queue.items.map(x => (
              <li
                key={x.id}
                className="breakable"
              >
                {x.kind} · {label[x.stage]} · {x.id}
                <button
                  disabled={busy}
                  onClick={() => setSelected(x.id)}
                >
                  Mở hồ sơ {x.id.slice(0, 8)}
                </button>
              </li>
            ))}
          </ul>
          <button
            disabled={busy || page <= 1}
            onClick={() => setPage(x => x - 1)}
          >
            Trang trước
          </button>
          <button
            disabled={busy || page * queue.pageSize >= queue.total}
            onClick={() => setPage(x => x + 1)}
          >
            Trang sau
          </button>
        </>
      )}
      {detail && (
        <article className="panel">
          <h3>Hồ sơ {detail.item.id.slice(0, 8)}</h3>
          <p>{label[detail.item.stage]}</p>
          {detail.reason && (
            <p className="breakable">Nội dung riêng tư: {detail.reason}</p>
          )}
          {detail.decisionReason && (
            <p className="breakable">
              Lý do quyết định: {detail.decisionReason}
            </p>
          )}
          {detail.outcome && (
            <p className="breakable">Kết quả: {detail.outcome}</p>
          )}
          {allowed.length > 0 && (
            <form
              onSubmit={e => void submit(e)}
              key={detail.item.revision}
            >
              <label>
                Thao tác kiểm duyệt
                <select
                  required
                  value={action}
                  onChange={e => {
                    setAction(e.target.value);
                    setRemediation('');
                  }}
                >
                  <option value="">Chọn thao tác</option>
                  {allowed.map(a => (
                    <option
                      key={a}
                      value={a}
                    >
                      {label[a]}
                    </option>
                  ))}
                </select>
              </label>
              {action === 'Assign' && (
                <label>
                  Người xử lý
                  <select
                    required
                    name="assignee"
                  >
                    <option value="">Chọn người xử lý</option>
                    {detail.candidates.map(c => (
                      <option
                        key={c.id}
                        value={c.id}
                      >
                        {c.label}
                      </option>
                    ))}
                  </select>
                </label>
              )}
              {action === 'Resolve' && detail.remediations.length > 0 && (
                <label>
                  Biện pháp xử lý tranh chấp
                  <select
                    value={remediation}
                    onChange={e => setRemediation(e.target.value)}
                  >
                    <option value="">Không thay đổi tài nguyên</option>
                    {detail.remediations.map(x => (
                      <option
                        key={x.action}
                        value={x.action}
                      >
                        {(
                          {
                            EndRelationship: 'Kết thúc quan hệ hướng dẫn',
                            CloseOffering: 'Đóng offering',
                            HideProfile: 'Ẩn hồ sơ Teacher',
                            SuspendTeacher: 'Đình chỉ Teacher',
                          } as Record<string, string>
                        )[x.action] ?? x.action}
                      </option>
                    ))}
                  </select>
                </label>
              )}
              <label>
                Lý do quyết định
                <textarea
                  required
                  name="reason"
                  maxLength={2000}
                />
              </label>
              {(action === 'Resolve' || action === 'Dismiss') && (
                <label>
                  Kết quả xử lý
                  <textarea
                    required
                    name="outcome"
                    maxLength={2000}
                  />
                </label>
              )}
              <button disabled={busy || !action}>Xác nhận quyết định</button>
            </form>
          )}
        </article>
      )}
    </section>
  );
}
