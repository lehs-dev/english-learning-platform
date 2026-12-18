import { useState } from 'react';
import { useCommand } from '../../shared/api/useQuery';
import { clearSession, request, urlFor } from '../../shared/api/v2';
import { useAccount } from '../../shared/api/session';
import { go } from '../../shared/navigation/useHashRoute';
import { Status, fields } from '../../shared/ui/Remote';
import { Brand } from '../../shared/ui/Brand';
import { AccessOwl, AccessIcon } from './AccessArt';

export function consumeLink() {
  const mode: Record<string, string> = {
    '/confirm-email': 'confirm',
    '/reset-password': 'reset',
    '/auth/google/register': 'google',
    '/auth/google/verify-account': 'link',
    '/auth/error': 'login?google=error',
    '/auth/complete': '',
    '/admin': 'login',
  };
  const page = mode[location.pathname];
  if (page === undefined) return '';
  const token =
    new URLSearchParams(location.hash.slice(1)).get('token') ??
    new URLSearchParams(location.search).get('token') ??
    '';
  history.replaceState(null, '', '/#/' + page);
  return token;
}
const labels: Record<string, string> = {
  login: 'Đăng nhập',
  register: 'Tạo tài khoản',
  forgot: 'Quên mật khẩu',
  reset: 'Đặt lại mật khẩu',
  verify: 'Xác thực email',
  confirm: 'Xác nhận email',
  link: 'Xác minh tài khoản cũ',
  google: 'Đăng ký với Google',
};
export function accessMode(route: string) {
  const page = route.split('?')[0].slice(1);
  return Object.hasOwn(labels, page) ? page : '';
}
const googleEnabled = import.meta.env.VITE_GOOGLE_SIGN_IN === 'true';
type Props = {
  mode: string;
  token: string;
  initialEmail?: string;
  rememberEmail?: (value: string) => void;
  onDismiss?: () => void;
};
export function Access({
  mode,
  token,
  onDismiss,
  initialEmail = '',
  rememberEmail,
}: Props) {
  const [email, set] = useState(initialEmail),
    [sent, mark] = useState(false);
  const { refresh } = useAccount();
  const job = useCommand();
  const created = mode === 'register' || mode === 'google';
  const signin = mode === 'login' || mode === 'link';
  const mail = mode === 'verify' || mode === 'forgot';
  const entry = mode === 'login' || mode === 'register';
  const [visible, toggle] = useState(false);
  const [issue, warn] = useState<{ name: string; message: string }>();
  function finish() {
    go('/');
    refresh();
  }
  function switchTo(path: string) {
    if (onDismiss) location.replace('#/' + path);
    else go('/' + path);
  }
  function changeView(e: React.MouseEvent<HTMLAnchorElement>) {
    if (!onDismiss || e.ctrlKey || e.metaKey || e.altKey || e.shiftKey) return;
    e.preventDefault();
    if (!job.busy) switchTo(e.currentTarget.hash.slice(2));
  }
  function errorFor(name: string) {
    return (
      issue?.name === name && (
        <p
          id="entry-error"
          role="alert"
        >
          {issue.message}
        </p>
      )
    );
  }
  return (
    <section
      className={'paper access-card ' + (created ? 'lilac' : 'aqua')}
      aria-busy={job.busy}
    >
      <div className="access-title">
        <Brand />
        <h1 id="access-heading">{labels[mode]}</h1>
        <AccessOwl />
        {onDismiss && (
          <button
            className="access-close"
            type="button"
            aria-label="Đóng"
            disabled={job.busy}
            onClick={onDismiss}
          >
            <AccessIcon kind="close" />
          </button>
        )}
      </div>
      <div className="access-fields">
        {mode === 'login' &&
          location.hash === '#/login?google=error' &&
          !job.error && (
            <p role="alert">
              Đăng nhập Google chưa hoàn tất. Hãy thử lại hoặc đăng nhập bằng
              email.
            </p>
          )}
        {mode === 'link' && (
          <p>Đăng nhập bằng email và mật khẩu cũ để liên kết Google.</p>
        )}
        {mode === 'forgot' && !sent && (
          <p>Nhập email đăng ký để nhận liên kết đặt lại mật khẩu.</p>
        )}
        {(mode === 'verify' || sent) && (
          <p role="status">
            Kiểm tra hộp thư và mở liên kết EStudy. Nếu chưa thấy thư, hãy kiểm
            tra thư rác hoặc yêu cầu gửi lại.
          </p>
        )}
        {import.meta.env.DEV &&
          import.meta.env.MODE === 'mock' &&
          (mode === 'verify' || sent) && (
            <a href="/__mail">Mở hộp thư thử nghiệm →</a>
          )}
        <form
          noValidate
          onInput={e => {
            if (issue?.name === (e.target as HTMLInputElement).name)
              warn(undefined);
          }}
          onSubmit={e => {
            e.preventDefault();
            const invalid =
              e.currentTarget.querySelector<HTMLInputElement>('input:invalid');
            if (invalid) {
              const message = invalid.validity.valueMissing
                ? 'Bạn hãy điền đủ thông tin.'
                : invalid.name === 'email'
                  ? 'Kiểm tra địa chỉ email, ví dụ ban@example.com.'
                  : invalid.name === 'handle'
                    ? 'Tên tìm bạn cần 3–40 ký tự, không có khoảng trắng hoặc @ ở giữa.'
                    : 'Nhập tên hiển thị của bạn.';
              warn({ name: invalid.name, message });
              invalid.focus();
              return;
            }
            const password = String(
              new FormData(e.currentTarget).get('password') ?? ''
            );
            const get = fields(e),
              name = {
                displayName: get('name'),
                handle: get('handle').replace(/^@/, ''),
              };
            if (mode === 'register')
              job.run('register', { body: { ...name, email, password } }, () =>
                switchTo('verify')
              );
            if (signin)
              job.run('login', { body: { email, password } }, async () => {
                if (mode === 'link') {
                  clearSession();
                  await request('linkGoogle', { body: {} });
                }
                finish();
              });
            if (mail)
              job.run(
                mode === 'verify' ? 'resendConfirmation' : 'forgotPassword',
                { body: { email } },
                () => {
                  mark(true);
                  job.notify('Đã nhận yêu cầu gửi thư.');
                }
              );
            if (mode === 'confirm')
              job.run('confirmEmail', { body: { token } }, () => {
                switchTo('login');
                refresh();
              });
            if (mode === 'reset')
              job.run(
                token.startsWith('invite-')
                  ? 'acceptAdminInvite'
                  : 'resetPassword',
                { body: { token, password } },
                () => {
                  switchTo('login');
                  refresh();
                }
              );
            if (mode === 'google')
              job.run('registerGoogle', { body: name }, r => {
                if (r.nextStep === 'VerifyEmail') switchTo('verify');
                else finish();
              });
          }}
        >
          {created && (
            <>
              <div>
                <label htmlFor="entry-name">Tên hiển thị</label>
                <div className="access-input">
                  <AccessIcon kind="name" />
                  <input
                    id="entry-name"
                    name="name"
                    aria-invalid={issue?.name === 'name'}
                    aria-describedby={
                      issue?.name === 'name' ? 'entry-error' : undefined
                    }
                    maxLength={100}
                    pattern=".*\S.*"
                    placeholder="Tên của bạn"
                    required
                    autoComplete="name"
                  />
                </div>
                {errorFor('name')}
              </div>
              <div>
                <label htmlFor="entry-handle">Tên tìm bạn cố định</label>
                <div className="access-input">
                  <AccessIcon kind="handle" />
                  <input
                    id="entry-handle"
                    name="handle"
                    aria-invalid={issue?.name === 'handle'}
                    aria-describedby={
                      issue?.name === 'handle'
                        ? 'handle-note entry-error'
                        : 'handle-note'
                    }
                    autoCapitalize="none"
                    autoComplete="off"
                    required
                    minLength={3}
                    maxLength={41}
                    pattern="@?[^@\s]{3,40}"
                    placeholder="linh"
                  />
                </div>
                {errorFor('handle')}
                <small id="handle-note">
                  Dùng 3–40 ký tự liền nhau. Tên này không thể đổi.
                </small>
              </div>
            </>
          )}
          {(signin || mail || mode === 'register') && (
            <div>
              <label htmlFor="entry-email">Email</label>
              <div className="access-input">
                <AccessIcon kind="email" />
                <input
                  id="entry-email"
                  type="email"
                  maxLength={256}
                  name="email"
                  aria-invalid={issue?.name === 'email'}
                  aria-describedby={
                    issue?.name === 'email' ? 'entry-error' : undefined
                  }
                  placeholder="ban@example.com"
                  value={email}
                  required
                  onChange={e => {
                    const next = e.target.value.trim();
                    set(next);
                    rememberEmail?.(next);
                  }}
                  autoComplete="email"
                />
              </div>
              {errorFor('email')}
            </div>
          )}
          {(mode === 'register' || signin || mode === 'reset') && (
            <div className="access-password">
              <div className="bar">
                <label htmlFor="entry-password">Mật khẩu</label>
              </div>
              <div className="access-input">
                <AccessIcon kind="password" />
                <input
                  id="entry-password"
                  name="password"
                  type={visible ? 'text' : 'password'}
                  required
                  aria-invalid={issue?.name === 'password'}
                  aria-describedby={
                    issue?.name === 'password' ? 'entry-error' : undefined
                  }
                  placeholder={signin ? 'Nhập mật khẩu' : 'Tạo mật khẩu'}
                  autoComplete={signin ? 'current-password' : 'new-password'}
                />
                <button
                  type="button"
                  aria-label={visible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu'}
                  onClick={() => toggle(!visible)}
                >
                  <AccessIcon kind={visible ? 'hide' : 'eye'} />
                </button>
              </div>
              {signin && (
                <a
                  href="#/forgot"
                  onClick={changeView}
                >
                  Quên mật khẩu?
                </a>
              )}
              {errorFor('password')}
            </div>
          )}
          <Status job={job} />
          <button
            className="primary"
            disabled={job.busy}
          >
            {mail ? 'Gửi liên kết' : labels[mode]}
            {job.busy ? (
              <i
                className="access-loader"
                aria-hidden="true"
              />
            ) : (
              <AccessIcon kind="next" />
            )}
          </button>
        </form>
        {entry && (
          <>
            <div className="or-line">hoặc</div>
            {googleEnabled ? (
              <a
                className="action oauth"
                href={urlFor('startGoogleSignIn')}
              >
                <span aria-hidden="true">G</span> Tiếp tục với Google
              </a>
            ) : (
              <button
                type="button"
                className="oauth"
                disabled
              >
                <span aria-hidden="true">G</span> Tiếp tục với Google{' '}
                <small>Sắp có</small>
              </button>
            )}
          </>
        )}
        {mode === 'login' ? (
          <p className="access-switch">
            Chưa có tài khoản?{' '}
            <a
              href="#/register"
              onClick={changeView}
            >
              Đăng ký
            </a>
          </p>
        ) : (
          <p className="access-switch">
            {created ? 'Đã có tài khoản? ' : ''}
            <a
              href="#/login"
              onClick={changeView}
            >
              Đăng nhập
            </a>
          </p>
        )}
      </div>
    </section>
  );
}
