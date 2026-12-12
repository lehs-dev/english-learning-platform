import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { api } from '../shared/api';
import type { Challenge } from './types/AdminMfa/Challenge';
import type { Status } from './types/AdminMfa/Status';
import type { Verified } from './types/AdminMfa/Verified';

export function AdminMfaPage({ accountId }: { accountId: string }) {
  const [status, setStatus] = useState<Status | null>(null);
  const [challenge, setChallenge] = useState<Challenge | null>(null);
  const [operation, setOperation] = useState('Enroll');
  const [method, setMethod] = useState('totp');
  const [oldMethod, setOldMethod] = useState('totp');
  const [recovery, setRecovery] = useState<string[] | null>(null);
  const [workspace, setWorkspace] = useState(false);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    // Ignore superseded renders without cancelling an in-flight SQL security
    // transaction during React StrictMode's effect cleanup.
    let active = true;
    api<Status>('/admin/mfa')
      .then(value => {
        if (!active) return;
        setStatus(value);
        setOperation(value.enrolled ? 'Verify' : 'Enroll');
      })
      .catch(e => {
        if (active)
          setError(
            e instanceof Error ? e.message : 'Không tải được trạng thái MFA.'
          );
      });
    return () => {
      active = false;
    };
  }, [accountId]);
  async function start(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const password = new FormData(form).get('password');
    form.reset();
    setBusy(true);
    setError('');
    setRecovery(null);
    setWorkspace(false);
    setChallenge(null);
    try {
      setChallenge(
        await api<Challenge>('/admin/mfa/challenge', {
          expectedAccountId: accountId,
          operation,
          password,
        })
      );
      setMethod('totp');
      setOldMethod('totp');
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Không tạo được challenge.');
    } finally {
      setBusy(false);
    }
  }
  async function verify(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!challenge) return;
    const form = event.currentTarget;
    const data = new FormData(form);
    form.reset();
    setBusy(true);
    setError('');
    setWorkspace(false);
    try {
      const result = await api<Verified>('/admin/mfa/verify', {
        expectedAccountId: accountId,
        challengeId: challenge.challengeId,
        code: String(data.get('code') ?? ''),
        method,
        oldCode: data.get('oldCode'),
        oldMethod,
      });
      setStatus(result.status);
      setRecovery(result.recoveryCodes);
      setChallenge(null);
      setOperation('Verify');
      await api<Status>('/admin/mfa/workspace');
      setWorkspace(true);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Xác thực thất bại.');
    } finally {
      setBusy(false);
    }
  }
  async function enter() {
    setBusy(true);
    setError('');
    setWorkspace(false);
    try {
      setStatus(await api<Status>('/admin/mfa/workspace'));
      setWorkspace(true);
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Cần xác thực lại.');
    } finally {
      setBusy(false);
    }
  }
  return (
    <section className="panel">
      <h2>Bảo mật Admin · MFA</h2>
      <p>
        Ứng dụng xác thực TOTP, mã 6 chữ số, 30 giây. Không lưu khóa hoặc mã
        khôi phục trên trình duyệt.
      </p>
      {error && <p role="alert">{error}</p>}
      {status && (
        <p role="status">
          {status.verified
            ? 'Phiên đã xác thực MFA.'
            : 'Phiên chưa xác thực MFA.'}
        </p>
      )}
      {recovery && (
        <section>
          <h3>Mã khôi phục — chỉ hiển thị một lần</h3>
          <p>Cất giữ riêng tư. Mỗi mã chỉ dùng được một lần.</p>
          <ul>
            {recovery.map(code => (
              <li key={code}>
                <code>{code}</code>
              </li>
            ))}
          </ul>
          <button
            type="button"
            onClick={() => setRecovery(null)}
          >
            Đã lưu mã an toàn
          </button>
        </section>
      )}
      {status && !challenge && (
        <form onSubmit={start}>
          <label>
            Thao tác
            <select
              value={operation}
              onChange={e => setOperation(e.target.value)}
            >
              {status.enrolled ? (
                <>
                  <option value="Verify">Xác thực / step-up</option>
                  <option value="Rotate">Đổi ứng dụng xác thực</option>
                </>
              ) : (
                <option value="Enroll">Thiết lập MFA</option>
              )}
            </select>
          </label>
          {operation !== 'Verify' && (
            <label>
              Mật khẩu hiện tại
              <input
                name="password"
                type="password"
                autoComplete="current-password"
                required
                maxLength={1024}
              />
            </label>
          )}
          <button disabled={busy}>Tạo challenge</button>
          {status.verified && (
            <button
              type="button"
              disabled={busy}
              onClick={enter}
            >
              Vào workspace Admin
            </button>
          )}
        </form>
      )}
      {challenge && (
        <form onSubmit={verify}>
          {challenge.setupKey && (
            <p>
              Thêm khóa thiết lập vào ứng dụng xác thực:{' '}
              <code className="breakable">{challenge.setupKey}</code>
            </p>
          )}
          {operation === 'Verify' && (
            <label>
              Phương thức
              <select
                aria-label="Phương thức"
                value={method}
                onChange={e => setMethod(e.target.value)}
              >
                <option value="totp">TOTP</option>
                <option value="recovery">Mã khôi phục</option>
              </select>
            </label>
          )}
          <label>
            {operation === 'Rotate' ? 'Mã TOTP mới' : 'Mã xác thực'}
            <input
              name="code"
              required
              autoComplete="one-time-code"
              type="password"
              maxLength={method === 'recovery' ? 32 : 6}
            />
          </label>
          {operation === 'Rotate' && (
            <>
              <label>
                Phương thức cũ
                <select
                  value={oldMethod}
                  onChange={e => setOldMethod(e.target.value)}
                >
                  <option value="totp">TOTP cũ</option>
                  <option value="recovery">Mã khôi phục</option>
                </select>
              </label>
              <label>
                Mã xác thực cũ
                <input
                  name="oldCode"
                  required
                  type="password"
                  autoComplete="off"
                  maxLength={oldMethod === 'recovery' ? 32 : 6}
                />
              </label>
            </>
          )}
          <button disabled={busy}>Xác thực MFA</button>
          <button
            type="button"
            disabled={busy}
            onClick={() => setChallenge(null)}
          >
            Hủy
          </button>
        </form>
      )}
      {workspace && (
        <section>
          <h3>Workspace Admin đã xác thực</h3>
          <p>
            Phiên được kiểm tra bằng proof đã lưu, current grants, stamp và
            epoch.
          </p>
        </section>
      )}
    </section>
  );
}
