import { useState } from 'react';
import { useCommand } from '../../shared/api/useQuery';
import { clearSession, request, urlFor } from '../../shared/api/v2';
import { useAccount } from '../../shared/api/session';
import { go } from '../../shared/navigation/useHashRoute';
import { Status, fields } from '../../shared/ui/Remote';
import { SkillArt } from '../../shared/ui/SkillArt';

export function consumeLink() {
  const mode: Record<string, string> = {
    '/confirm-email': 'confirm',
    '/reset-password': 'reset',
    '/auth/google/register': 'google',
    '/auth/google/verify-account': 'link',
    '/auth/error': 'login',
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
export function Access({ mode, token }: { mode: string; token: string }) {
  const [email, set] = useState(''),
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
  return (
    <section
      className={'paper taped access-card ' + (created ? 'lilac' : 'sky')}
    >
      <div className="bar access-title">
        <div>
          <small>
            {created
              ? 'Bắt đầu cùng EStudy'
              : signin
                ? 'Chào mừng bạn trở lại'
                : 'Tài khoản EStudy'}
          </small>
          <h1>{labels[mode]}</h1>
        </div>
        <SkillArt kind={created ? 'Roadmap' : mail ? 'Messages' : 'Reading'} />
      </div>
      <div className="access-fields">
        {entry && (
          <>
            <a
              className="action oauth"
              href={urlFor('startGoogleSignIn')}
            >
              <span aria-hidden="true">G</span> Tiếp tục với Google
            </a>
            <div className="or-line">hoặc dùng email</div>
          </>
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
          onInput={() => {
            if (issue) warn(undefined);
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
                go('/verify')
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
                go('/login');
                refresh();
              });
            if (mode === 'reset')
              job.run('resetPassword', { body: { token, password } }, () => {
                go('/login');
                refresh();
              });
            if (mode === 'google')
              job.run('registerGoogle', { body: name }, r => {
                if (r.nextStep === 'VerifyEmail') go('/verify');
                else finish();
              });
          }}
        >
          {created && (
            <>
              <label>
                Tên hiển thị
                <input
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
              </label>
              <label>
                Tên tìm bạn cố định
                <input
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
                  placeholder="@linh"
                />
              </label>
              <small id="handle-note">
                Bạn bè tìm bạn bằng tên này. Chọn 3–40 ký tự, không có khoảng
                trắng.
              </small>
            </>
          )}
          {(signin || mail || mode === 'register') && (
            <label>
              Email
              <input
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
                onChange={e => set(e.target.value.trim())}
                autoComplete="email"
              />
            </label>
          )}
          {(mode === 'register' || signin || mode === 'reset') && (
            <div className="access-password">
              <div className="bar">
                <label htmlFor="entry-password">Mật khẩu</label>
                {signin && <a href="#/forgot">Quên mật khẩu?</a>}
              </div>
              <div>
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
                  {visible ? 'Ẩn' : 'Hiện'}
                </button>
              </div>
            </div>
          )}
          {issue && (
            <p
              id="entry-error"
              role="alert"
            >
              {issue.message}
            </p>
          )}
          <Status job={job} />
          <button
            className="primary"
            disabled={job.busy}
          >
            {mail ? 'Gửi liên kết' : labels[mode]}
          </button>
        </form>
        {mode === 'login' ? (
          <p className="access-switch">
            Chưa có tài khoản? <a href="#/register">Đăng ký</a>
          </p>
        ) : (
          <p className="access-switch">
            {created ? 'Đã có tài khoản? ' : ''}
            <a href="#/login">Đăng nhập</a>
          </p>
        )}
      </div>
    </section>
  );
}
