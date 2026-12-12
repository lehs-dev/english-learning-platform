import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { Partnership } from './types/TeacherPartnership/Partnership';
import type { Workspace } from './types/TeacherPartnership/Workspace';

const msg = (e: unknown) =>
  e instanceof ApiError && e.status === 409
    ? 'Trạng thái đã thay đổi. Hãy tải lại.'
    : e instanceof Error
      ? e.message
      : 'Yêu cầu thất bại.';
const noticeLabels: Record<string, string> = {
  Approved: 'Hồ sơ đã duyệt',
  Rejected: 'Hồ sơ bị từ chối',
  ActivationReissued: 'Quyền kích hoạt đã được cấp lại',
  Activated: 'Teacher đã kích hoạt',
};
export function TeacherPartnershipSettings({
  accountId,
}: {
  accountId: string;
}) {
  const [view, setView] = useState<Partnership | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [reload, setReload] = useState(0);
  const request = useRef<{ grant: string; id: string } | null>(null);
  useEffect(() => {
    let active = true;
    setView(null);
    setError('');
    api<Partnership>('/teacher/partnership')
      .then(v => {
        if (active && v.accountId === accountId) setView(v);
      })
      .catch(e => {
        if (active) setError(msg(e));
      });
    return () => {
      active = false;
    };
  }, [accountId, reload]);
  async function activate(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (!view?.grant || busy) return;
    const form = e.currentTarget;
    const data = new FormData(form);
    const grantId = view.grant.grantId;
    const requestId =
      request.current?.grant === grantId
        ? request.current.id
        : crypto.randomUUID();
    request.current = { grant: grantId, id: requestId };
    const payload = {
      expectedAccountId: accountId,
      grantId,
      requestId,
      learnerPassword: data.get('learnerPassword'),
      newPassword: data.get('newPassword'),
      confirmPassword: data.get('confirmPassword'),
    };
    form.reset();
    setBusy(true);
    setError('');
    try {
      await api('/teacher/activate', payload);
      request.current = null;
      setReload(n => n + 1);
    } catch (e) {
      setError(msg(e));
    } finally {
      setBusy(false);
    }
  }
  return (
    <article className="panel">
      <h3>Tài khoản Teacher riêng</h3>
      <button
        className="secondary"
        disabled={busy}
        onClick={() => setReload(n => n + 1)}
      >
        Tải lại trạng thái Teacher
      </button>
      {error && <p role="alert">{error}</p>}
      {view?.notices.length ? (
        <ul>
          {view.notices.map(n => (
            <li key={n.id}>
              {noticeLabels[n.kind] ?? n.kind} ·{' '}
              {new Date(n.occurredAt).toLocaleString('vi-VN')}
            </li>
          ))}
        </ul>
      ) : null}
      {view?.teacher && (
        <>
          <p>
            Tên đăng nhập Teacher:{' '}
            <strong className="breakable">{view.teacher.username}</strong>
          </p>
          <p>Trạng thái: {view.teacher.activationState}</p>
          {view.teacher.activationState === 'Active' ? (
            <p>
              Đăng xuất Learner, sau đó dùng Đăng nhập Teacher. Mật khẩu và
              phiên đăng nhập riêng biệt.
            </p>
          ) : view.grant ? (
            <form onSubmit={activate}>
              <p>
                Quyền kích hoạt hết hạn:{' '}
                {new Date(view.grant.expiresAt).toLocaleString('vi-VN')}
              </p>
              <label>
                Mật khẩu Learner hiện tại
                <input
                  name="learnerPassword"
                  type="password"
                  autoComplete="current-password"
                  required
                  minLength={8}
                  maxLength={128}
                />
              </label>
              <label>
                Mật khẩu Teacher mới
                <input
                  name="newPassword"
                  type="password"
                  autoComplete="new-password"
                  required
                  minLength={8}
                  maxLength={128}
                />
              </label>
              <label>
                Xác nhận mật khẩu Teacher
                <input
                  name="confirmPassword"
                  type="password"
                  autoComplete="new-password"
                  required
                  minLength={8}
                  maxLength={128}
                />
              </label>
              <button disabled={busy}>Kích hoạt Teacher</button>
            </form>
          ) : (
            <p>Quyền kích hoạt không còn hiệu lực. Liên hệ Admin để cấp lại.</p>
          )}
        </>
      )}
    </article>
  );
}
export function TeacherWorkspacePage({ accountId }: { accountId: string }) {
  const [view, setView] = useState<Workspace | null>(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true;
    api<Workspace>('/teacher/workspace')
      .then(v => {
        if (active && v.accountId === accountId) setView(v);
      })
      .catch(e => {
        if (active) setError(msg(e));
      });
    return () => {
      active = false;
    };
  }, [accountId]);
  async function recovery(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const form = e.currentTarget;
    const d = new FormData(form);
    form.reset();
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await api('/teacher/recovery-email/start', {
        expectedAccountId: accountId,
        email: d.get('email'),
        password: d.get('password'),
      });
      setNotice(
        'Nếu địa chỉ độc lập đủ điều kiện, liên kết xác thực sẽ được gửi đến email đó.'
      );
    } catch (e) {
      setError(msg(e));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section className="panel">
      <h2>Workspace Teacher</h2>
      {error && <p role="alert">{error}</p>}
      {notice && <p role="status">{notice}</p>}
      {view && (
        <>
          <p className="breakable">Tên đăng nhập: {view.username}</p>
          <p>Quyền hiện hành: {view.permissions.join(', ')}</p>
          <p>
            Tài khoản Teacher không sử dụng dữ liệu học tập hoặc email khôi phục
            của Learner.
          </p>
          <h3>Email khôi phục độc lập</h3>
          {view.recoveryEmailVerified ? (
            <p>Email khôi phục đã xác thực.</p>
          ) : (
            <form onSubmit={recovery}>
              <label>
                Email khôi phục Teacher
                <input
                  name="email"
                  type="email"
                  required
                  maxLength={254}
                />
              </label>
              <label>
                Mật khẩu Teacher hiện tại
                <input
                  name="password"
                  type="password"
                  autoComplete="current-password"
                  required
                  minLength={8}
                  maxLength={128}
                />
              </label>
              <button disabled={busy}>Gửi xác thực email khôi phục</button>
            </form>
          )}
        </>
      )}
    </section>
  );
}
export function TeacherRecoveryConfirmPage() {
  const [link] = useState(() => {
    const p = new URLSearchParams(window.location.hash.slice(1));
    return {
      expectedAccountId: p.get('userId') ?? '',
      email: p.get('email') ?? '',
      token: p.get('token') ?? '',
    };
  });
  const [error, setError] = useState('');
  const [done, setDone] = useState(false);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    window.history.replaceState(null, '', window.location.pathname);
  }, []);
  async function confirm() {
    setBusy(true);
    setError('');
    try {
      await api('/teacher/recovery-email/confirm', link);
      setDone(true);
    } catch (e) {
      setError(msg(e));
    } finally {
      setBusy(false);
    }
  }
  return (
    <main className="auth-page">
      <section className="auth-card">
        <h1>Xác thực email khôi phục Teacher</h1>
        <p>Hãy mở liên kết khi đang đăng nhập đúng tài khoản Teacher.</p>
        {error && <p role="alert">{error}</p>}
        {done ? (
          <p role="status">Đã xác thực. Hãy đăng nhập Teacher lại.</p>
        ) : (
          <button
            disabled={
              busy || !link.token || !link.email || !link.expectedAccountId
            }
            onClick={confirm}
          >
            Xác thực email Teacher
          </button>
        )}
        <p>
          <a href="/teacher-login">Đăng nhập Teacher</a>
        </p>
      </section>
    </main>
  );
}
