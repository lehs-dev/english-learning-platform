import { useState } from 'react';
import { useCommand } from '../../shared/api/useQuery';
import { request, urlFor } from '../../shared/api/v2';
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
  function finish() {
    go('/');
    refresh();
  }
  return (
    <section className="sheet narrow">
      <SkillArt kind="Reading" />
      <h1>{labels[mode]}</h1>
      {mode === 'link' && (
        <p>Đăng nhập bằng email và mật khẩu cũ để liên kết Google.</p>
      )}
      {(mail || sent) && (
        <p role="status">
          Kiểm tra hộp thư và mở liên kết EStudy. Nếu chưa thấy thư, hãy kiểm
          tra thư rác hoặc yêu cầu gửi lại.
        </p>
      )}
      {import.meta.env.DEV &&
        import.meta.env.MODE === 'mock' &&
        (mail || sent) && <a href="/__mail">Mở hộp thư thử nghiệm →</a>}
      <form
        onSubmit={e => {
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
                const { clearSession } = await import('../../shared/api/v2');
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
                required
                autoComplete="name"
              />
            </label>
            <label>
              Tên tìm bạn cố định
              <input
                name="handle"
                required
                minLength={3}
                maxLength={40}
                pattern="@?[^@\s]{3,40}"
                placeholder="@linh"
              />
            </label>
          </>
        )}
        {(signin || mail || mode === 'register') && (
          <label>
            Email
            <input
              type="email"
              value={email}
              required
              onChange={e => set(e.target.value.trim())}
              autoComplete="email"
            />
          </label>
        )}
        {(mode === 'register' || signin || mode === 'reset') && (
          <label>
            Mật khẩu
            <input
              name="password"
              type="password"
              required
              autoComplete={signin ? 'current-password' : 'new-password'}
            />
          </label>
        )}
        <Status job={job} />
        <button
          className="primary"
          disabled={job.busy}
        >
          {mail ? 'Gửi liên kết' : labels[mode]}
        </button>
      </form>
      {(mode === 'register' || mode === 'login') && (
        <a
          className="action"
          href={urlFor('startGoogleSignIn')}
        >
          Tiếp tục với Google
        </a>
      )}
      <div className="bar">
        {mode !== 'login' && <a href="#/login">Đăng nhập</a>}
        {signin && <a href="#/forgot">Quên mật khẩu?</a>}
        {mode === 'login' && <a href="#/register">Đăng ký</a>}
      </div>
    </section>
  );
}
