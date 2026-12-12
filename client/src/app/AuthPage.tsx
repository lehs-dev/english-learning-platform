import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { AuthMode } from './types/Auth/AuthMode';
import type { LoginState } from './types/Auth/LoginState';
import type { ModalMode } from './types/Auth/ModalMode';

export type { LoginInput } from './types/Auth/LoginInput';
export type { ModalMode } from './types/Auth/ModalMode';

const titles: Record<AuthMode, string> = {
  register: 'Tạo tài khoản',
  login: 'Đăng nhập',
  'teacher-login': 'Đăng nhập Teacher',
  'forgot-password': 'Quên mật khẩu?',
  'resend-confirmation': 'Gửi lại email xác thực',
  'confirm-email': 'Xác thực email',
  'reset-password': 'Đặt lại mật khẩu',
};
const subtitles: Record<AuthMode, string> = {
  register: 'Đăng ký miễn phí để bắt đầu học.',
  login: 'Đăng nhập để học và lưu tiến độ.',
  'teacher-login': 'Sử dụng tên đăng nhập và mật khẩu Teacher riêng.',
  'forgot-password': 'Nhập email đã đăng ký để nhận liên kết khôi phục.',
  'resend-confirmation': 'Nhập email để nhận lại liên kết xác thực.',
  'confirm-email': 'Chỉ xác thực nếu chính bạn đã đăng ký tài khoản này.',
  'reset-password': 'Chọn mật khẩu mới cho tài khoản của bạn.',
};
export const authErrorMessage = (error: unknown) => {
  if (error instanceof ApiError) {
    if (error.status === 401)
      return 'Không thể đăng nhập. Kiểm tra thông tin hoặc xác thực email rồi thử lại.';
    if (error.status === 429)
      return 'Bạn đã gửi quá nhiều yêu cầu. Vui lòng thử lại sau.';
    if (error.status === 400) return error.message;
    return 'Yêu cầu chưa thành công. Vui lòng thử lại.';
  }
  return 'Không kết nối được hệ thống. Vui lòng thử lại.';
};

function AuthForm({
  mode,
  loginState,
  onNavigate,
}: {
  mode: AuthMode;
  loginState?: LoginState;
  onNavigate?: (mode: ModalMode) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [password, setPassword] = useState('');
  const [rememberMe, setRememberMe] = useState(false);
  const [link] = useState(() => {
    const params = new URLSearchParams(window.location.hash.slice(1));
    return {
      userId: params.get('userId') ?? '',
      token: params.get('token') ?? '',
    };
  });
  const register = mode === 'register';
  const teacherLogin = mode === 'teacher-login';
  const login = mode === 'login' || teacherLogin;
  const reset = mode === 'reset-password';
  const linkMode = mode === 'confirm-email' || reset;
  const newPassword = register || reset;
  const hasPassword = newPassword || login;
  const complete = linkMode && !!notice;
  useEffect(() => {
    if (linkMode && window.location.hash)
      window.history.replaceState(null, '', window.location.pathname);
  }, [linkMode]);

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (busy || complete || loginState?.pending) return;
    const formElement = event.currentTarget;
    const form = new FormData(formElement);
    if (login) {
      // Workspace owns the entire request, including reconciliation of the cookie.
      // Closing or switching this form must not release its single-flight lock.
      await loginState?.submit(
        teacherLogin
          ? {
              username: String(form.get('username') ?? ''),
              password: String(form.get('password') ?? ''),
              rememberMe: false,
            }
          : {
              email: String(form.get('email') ?? ''),
              password: String(form.get('password') ?? ''),
              rememberMe,
            }
      );
      setPassword('');
      return;
    }
    setError('');
    setNotice('');
    setBusy(true);
    try {
      if (newPassword && form.get('password') !== form.get('confirmPassword')) {
        setError('Mật khẩu xác nhận không khớp.');
        return;
      }
      if (register) {
        await api('/auth/register', {
          email: form.get('email'),
          password: form.get('password'),
          confirmPassword: form.get('confirmPassword'),
          displayName: form.get('displayName'),
        });
        setNotice(
          'Nếu email có thể đăng ký, bạn sẽ nhận được liên kết xác thực. Hãy kiểm tra hộp thư và thư rác.'
        );
        setPassword('');
        formElement.reset();
      } else if (mode === 'confirm-email') {
        await api('/auth/confirm-email', link);
        setNotice('Email đã được xác thực. Bạn có thể đăng nhập.');
      } else if (reset) {
        await api('/auth/reset-password', {
          ...link,
          newPassword: form.get('password'),
          confirmPassword: form.get('confirmPassword'),
        });
        setPassword('');
        formElement.reset();
        setNotice(
          'Đã đặt lại mật khẩu. Các phiên đăng nhập cũ đã bị thu hồi. Hãy đăng nhập lại.'
        );
      } else if (mode === 'forgot-password') {
        await api('/auth/forgot-password', { email: form.get('email') });
        setNotice(
          'Nếu tài khoản đủ điều kiện, bạn sẽ nhận được liên kết đặt lại mật khẩu. Hãy kiểm tra hộp thư và thư rác.'
        );
      } else {
        await api('/auth/resend-confirmation', { email: form.get('email') });
        setNotice(
          'Nếu tài khoản phù hợp, một liên kết xác thực sẽ được gửi. Vui lòng kiểm tra hộp thư.'
        );
      }
    } catch (e) {
      setError(authErrorMessage(e));
    } finally {
      setBusy(false);
    }
  };
  const passwordRules = [
    ['8–128 ký tự', password.length >= 8 && password.length <= 128],
    ['Chữ hoa và chữ thường', /[A-Z]/.test(password) && /[a-z]/.test(password)],
    [
      'Chữ số và ký tự đặc biệt',
      /[0-9]/.test(password) && /[^A-Za-z0-9]/.test(password),
    ],
  ] as const;
  const navigate = (target: ModalMode, label: string) =>
    onNavigate ? (
      <button
        type="button"
        className="auth-text-button"
        onClick={() => onNavigate(target)}
      >
        {label}
      </button>
    ) : (
      <a href={'/' + target}>{label}</a>
    );
  return (
    <>
      <h1
        id="auth-title"
        tabIndex={-1}
      >
        {titles[mode]}
      </h1>
      <p className="auth-subtitle">{subtitles[mode]}</p>
      {error && (
        <p
          role="alert"
          className="error"
        >
          {error}
        </p>
      )}
      {login && loginState?.error && (
        <p
          role="alert"
          className="error"
        >
          {loginState.error}
        </p>
      )}
      {loginState?.pending && (
        <p
          role="status"
          className="notice"
        >
          Đang đăng nhập. Bạn có thể đóng cửa sổ; yêu cầu vẫn đang được xử lý.
        </p>
      )}
      {notice && (
        <p
          role="status"
          className="notice"
        >
          {notice}
        </p>
      )}
      {!complete && (
        <form onSubmit={submit}>
          {teacherLogin && (
            <label>
              Tên đăng nhập Teacher
              <input
                name="username"
                required
                pattern="t_[0-9a-f]{32}"
                maxLength={34}
                autoComplete="username"
              />
            </label>
          )}
          {!linkMode && !teacherLogin && (
            <label>
              Email
              <input
                name="email"
                type="email"
                required
                maxLength={254}
                autoComplete="email"
                placeholder="you@example.com"
              />
            </label>
          )}
          {register && (
            <label>
              Tên hiển thị <span className="auth-optional">(tùy chọn)</span>
              <input
                name="displayName"
                maxLength={40}
                autoComplete="nickname"
                placeholder="Tên bạn muốn hiển thị"
              />
            </label>
          )}
          {hasPassword && (
            <>
              <label htmlFor="auth-password">
                {reset ? 'Mật khẩu mới' : 'Mật khẩu'}
              </label>
              <div className="auth-password">
                <input
                  id="auth-password"
                  name="password"
                  type={showPassword ? 'text' : 'password'}
                  required
                  minLength={8}
                  maxLength={128}
                  autoComplete={
                    newPassword ? 'new-password' : 'current-password'
                  }
                  value={password}
                  onChange={e => setPassword(e.target.value)}
                  aria-describedby={newPassword ? 'password-rules' : undefined}
                />
                <button
                  type="button"
                  className="secondary"
                  aria-label={showPassword ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  aria-pressed={showPassword}
                  onClick={() => setShowPassword(v => !v)}
                >
                  {showPassword ? 'Ẩn' : 'Hiện'}
                </button>
              </div>
              {newPassword && (
                <>
                  <ul
                    id="password-rules"
                    className="auth-rules"
                  >
                    {passwordRules.map(([rule, ok]) => (
                      <li
                        key={rule}
                        className={ok ? 'satisfied' : ''}
                      >
                        {ok ? '✓' : '○'} {rule}
                      </li>
                    ))}
                  </ul>
                  <label>
                    Xác nhận mật khẩu
                    <input
                      name="confirmPassword"
                      type={showPassword ? 'text' : 'password'}
                      required
                      minLength={8}
                      maxLength={128}
                      autoComplete="new-password"
                    />
                  </label>
                </>
              )}
            </>
          )}
          {login && !teacherLogin && (
            <label className="auth-remember">
              <input
                type="checkbox"
                name="rememberMe"
                checked={rememberMe}
                onChange={e => setRememberMe(e.target.checked)}
              />{' '}
              Ghi nhớ đăng nhập
            </label>
          )}
          {linkMode && (!link.token || !link.userId) && (
            <p role="alert">
              Liên kết không hợp lệ. Hãy yêu cầu gửi lại email.
            </p>
          )}
          <button
            className="auth-submit"
            disabled={
              busy ||
              loginState?.pending ||
              (linkMode && (!link.token || !link.userId))
            }
          >
            {busy || loginState?.pending
              ? 'Đang xử lý…'
              : mode === 'forgot-password'
                ? 'Gửi liên kết khôi phục'
                : titles[mode]}
          </button>
        </form>
      )}
      <div className="auth-links">
        {login && navigate('forgot-password', 'Quên mật khẩu?')}
        {!teacherLogin &&
          mode !== 'resend-confirmation' &&
          mode !== 'reset-password' &&
          navigate('resend-confirmation', 'Gửi lại email xác thực')}
        {reset &&
          !complete &&
          navigate('forgot-password', 'Yêu cầu liên kết mới')}
        {!login && navigate('login', 'Về đăng nhập')}
        {login && !onNavigate && navigate('register', 'Tạo tài khoản Learner')}
      </div>
    </>
  );
}

export function AuthModal({
  mode,
  onNavigate,
  onClose,
  loginState,
}: {
  mode: ModalMode;
  onNavigate: (mode: ModalMode) => void;
  onClose: () => void;
  loginState: LoginState;
}) {
  const dialog = useRef<HTMLDialogElement>(null);
  const initialFocus = useRef<HTMLElement | null>(null);
  useEffect(() => {
    const element = dialog.current;
    initialFocus.current =
      document.activeElement instanceof HTMLElement
        ? document.activeElement
        : null;
    element?.showModal();
    return () => {
      element?.close();
      initialFocus.current?.focus();
    };
  }, []);
  useEffect(() => {
    dialog.current?.querySelector<HTMLElement>('#auth-title')?.focus();
  }, [mode]);
  return (
    <dialog
      ref={dialog}
      className="auth-dialog auth-card"
      aria-labelledby="auth-title"
      onCancel={event => {
        event.preventDefault();
        onClose();
      }}
    >
      <div className="auth-modal-header">
        <div className="auth-brand">
          <span className="logo">E</span>
          <span>EStudy</span>
        </div>
        <button
          type="button"
          className="secondary auth-close"
          onClick={onClose}
          aria-label="Đóng cửa sổ xác thực"
        >
          ×
        </button>
      </div>
      <div
        className="auth-tabs"
        role="group"
        aria-label="Chọn đăng nhập hoặc đăng ký"
      >
        <button
          type="button"
          className={mode === 'login' ? 'active' : ''}
          aria-pressed={mode === 'login'}
          onClick={() => onNavigate('login')}
        >
          Đăng nhập
        </button>
        <button
          type="button"
          className={mode === 'register' ? 'active' : ''}
          aria-pressed={mode === 'register'}
          onClick={() => onNavigate('register')}
        >
          Đăng ký
        </button>
      </div>
      <AuthForm
        key={mode}
        mode={mode}
        onNavigate={onNavigate}
        loginState={loginState}
      />
    </dialog>
  );
}

// Email links must remain directly navigable; tokens never go into the URL path or persistent storage.
export function AuthPage({
  mode,
}: {
  mode: 'confirm-email' | 'reset-password';
}) {
  return (
    <main className="auth-page">
      <section
        className="auth-card"
        aria-labelledby="auth-title"
      >
        <a
          className="auth-brand"
          href="/"
        >
          <span className="logo">E</span>
          <span>EStudy</span>
        </a>
        <AuthForm mode={mode} />
        <div className="auth-links">
          <a href="/">Khám phá học liệu</a>
        </div>
      </section>
    </main>
  );
}
