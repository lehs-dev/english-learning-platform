import { useEffect, useId, useRef, useState } from 'react';
import { Brand } from '../../shared/ui/Brand.jsx';
import { useAuthForm } from './useAuthForm.js';

export function Auth({
  mode,
  setMode,
  close,
  submit,
  resetLink,
  onPasswordReset,
  admin = false,
}) {
  const title = useId();
  const form = useRef(null);
  const register = mode === 'register';
  const forgot = mode === 'forgot';
  const reset = mode === 'reset';
  const login = !register && !forgot && !reset;
  const emailOnly = register || admin || forgot;
  const {
    field,
    enter,
    switchMode,
    busy,
    notice,
    error,
    validReset,
    rememberMe,
    setRememberMe,
  } = useAuthForm({
    mode,
    setMode,
    submit,
    resetLink,
    onPasswordReset,
  });

  useEffect(() => {
    if (admin) return;
    const opener = document.activeElement;
    form.current?.focus();
    return () => opener?.focus();
  }, [admin]);

  return (
    <div
      className={admin ? 'academic-admin-login' : 'overlay'}
      onClick={() => {
        if (!busy) close?.();
      }}
    >
      <form
        ref={form}
        noValidate
        tabIndex={admin ? undefined : -1}
        role={admin ? undefined : 'dialog'}
        aria-modal={admin ? undefined : 'true'}
        aria-labelledby={title}
        className="modal auth-upgrade"
        onClick={e => e.stopPropagation()}
        onSubmit={enter}
        onKeyDown={event => {
          if (event.key === 'Escape' && !busy) close?.();
        }}
      >
        {close && (
          <button
            className="close"
            type="button"
            aria-label="Đóng"
            onClick={close}
            disabled={busy}
          >
            ×
          </button>
        )}
        <Brand />
        <h1 id={title}>
          {admin
            ? 'Quản trị EStudy'
            : register
              ? 'Tạo tài khoản'
              : forgot
                ? 'Quên mật khẩu?'
                : reset
                  ? 'Đặt lại mật khẩu'
                  : 'Chào mừng trở lại!'}
        </h1>
        <p className="muted">
          {register
            ? 'Bản demo mô phỏng xác nhận email.'
            : forgot
              ? 'Nhập email đã đăng ký. Trên máy chạy demo, thư được giữ trong Mailpit.'
              : reset
                ? 'Nhập mật khẩu mới cho tài khoản EStudy.'
                : admin
                  ? 'Cổng quản trị cho bản demo cục bộ.'
                  : 'Học viên và giáo viên đăng nhập tại đây.'}
        </p>
        {register && (
          <AuthField
            title={title}
            {...field('name')}
            label="Tên hiển thị"
            autoComplete="name"
            maxLength={40}
          />
        )}
        {!reset && (
          <AuthField
            title={title}
            {...field('email')}
            label={emailOnly ? 'Email' : 'Email hoặc tên đăng nhập giảng viên'}
            type={emailOnly ? 'email' : 'text'}
            autoComplete="username"
            maxLength={254}
          />
        )}
        {!forgot && (
          <AuthField
            key={mode}
            title={title}
            {...field('password')}
            label={reset ? 'Mật khẩu mới' : 'Mật khẩu'}
            autoComplete={
              register || reset ? 'new-password' : 'current-password'
            }
            maxLength={128}
          />
        )}
        {(register || reset) && (
          <>
            <small>
              Ít nhất 8 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt.
            </small>
            <AuthField
              title={title}
              {...field('confirmation')}
              label="Xác nhận mật khẩu"
              autoComplete="new-password"
              maxLength={128}
            />
          </>
        )}
        {login && (
          <label className="academic-auth-remember">
            <input
              type="checkbox"
              checked={rememberMe}
              disabled={busy}
              onChange={event => setRememberMe(event.target.checked)}
            />{' '}
            Duy trì đăng nhập
          </label>
        )}
        {reset && !validReset && (
          <p
            className="ws-error"
            role="alert"
          >
            Liên kết đặt lại mật khẩu không hợp lệ.
          </p>
        )}
        {error && (
          <p
            className="ws-error"
            role="alert"
          >
            {error}
          </p>
        )}
        {notice && <p role="status">{notice}</p>}
        <button
          className="btn dark"
          type="submit"
          disabled={busy || (reset && !validReset)}
        >
          {busy
            ? 'Đang xử lý…'
            : register
              ? 'Đăng ký →'
              : forgot
                ? 'Gửi liên kết khôi phục'
                : reset
                  ? 'Lưu mật khẩu mới'
                  : 'Đăng nhập →'}
        </button>
        {admin ? (
          <a href="/">Về trang chủ EStudy</a>
        ) : (
          <>
            {(login || reset) && (
              <button
                type="button"
                className="text-link"
                disabled={busy}
                onClick={() => switchMode('forgot')}
              >
                {reset ? 'Yêu cầu liên kết mới' : 'Quên mật khẩu?'}
              </button>
            )}
            <p>
              {register
                ? 'Đã có tài khoản? '
                : login
                  ? 'Chưa có tài khoản? '
                  : ''}
              <button
                type="button"
                className="text-link"
                disabled={busy}
                onClick={() => switchMode(login ? 'register' : 'login')}
              >
                {login ? 'Đăng ký' : 'Đăng nhập'}
              </button>
            </p>
          </>
        )}
      </form>
    </div>
  );
}

function AuthField({
  title,
  name,
  label,
  value,
  busy,
  message,
  onBlur,
  onChange,
  ...attrs
}) {
  const [visible, setVisible] = useState(false);
  const secret = name === 'password' || name === 'confirmation';
  const errorId = `${title}-${name}-error`;
  const inputId = `${title}-${name}`;
  return (
    <div className="academic-auth-field">
      <label htmlFor={inputId}>{label}</label>
      <div
        className={
          'academic-auth-input' + (secret ? ' academic-password-input' : '')
        }
      >
        <input
          {...attrs}
          id={inputId}
          name={name}
          value={value}
          required
          disabled={busy}
          type={secret ? (visible ? 'text' : 'password') : attrs.type}
          aria-invalid={message ? true : undefined}
          aria-describedby={message ? errorId : undefined}
          onBlur={onBlur}
          onChange={onChange}
        />
        {secret && (
          <button
            type="button"
            className="academic-password-toggle"
            aria-controls={inputId}
            aria-label={`${visible ? 'Ẩn' : 'Hiện'} ${label.toLowerCase()}`}
            disabled={busy}
            onClick={() => setVisible(previous => !previous)}
          >
            <svg
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.7"
              strokeLinecap="round"
              strokeLinejoin="round"
              aria-hidden="true"
            >
              {visible ? (
                <>
                  <path d="m3 3 18 18M10.7 10.7a1.8 1.8 0 0 0 2.6 2.6M9.2 5.4a10 10 0 0 1 2.8-.4c5.1 0 8.3 5 9 7a13 13 0 0 1-2 3.3M6.2 6.8A15 15 0 0 0 3 12c.7 2 3.9 7 9 7a9 9 0 0 0 4.1-1" />
                </>
              ) : (
                <>
                  <path d="M3 12s3.2-7 9-7 9 7 9 7-3.2 7-9 7-9-7-9-7Z" />
                  <circle
                    cx="12"
                    cy="12"
                    r="2.5"
                  />
                </>
              )}
            </svg>
          </button>
        )}
      </div>
      {message && (
        <small
          className="academic-error"
          id={errorId}
          role="alert"
        >
          {message}
        </small>
      )}
    </div>
  );
}
