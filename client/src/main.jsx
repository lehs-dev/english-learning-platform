import React, { useEffect, useId, useRef, useState } from 'react';
import { createRoot } from 'react-dom/client';
import Landing51, { Brand } from './Landing51';
import Onboarding61 from './Onboarding61';
import OwlAssistant from './OwlAssistant';
import GuidedTour, { learnerSteps, useGuidedTour } from './GuidedTour';
import { academic, useRemote } from './academic';
import { passwordError, registrationErrors } from './academic-auth.mjs';
import { dateTime, duration, moduleName, WeekActivity } from './academic-activity';
import { CourseHub, CurriculumPanel, CurriculumVocabularyPage, LoadState } from './academic-courses';
import { StaffPortal } from './academic-staff';
import { contentDefault } from './authored';
import { typingPath } from './study/managed-materials';
import {
  GrammarPage,
  PronunciationPage,
  ReadingPage,
  RoadmapStudy,
  TypingPage,
  VideoPage
} from './study/StudyPages';
import { isVocabularyFocus, VocabularyPage } from './study/VocabularyPage';
import { HistoryPager, StudyHistoryDetail } from './study/StudyHistory';
import { CompletionResult } from './app/CompletionResult';
import { ACCENTS, GOALS, LEVELS, MINUTES, savedVideoLinks } from './preferences';
import { skillByRoute, StudyGlyph, StudyHero } from './study/StudyUI';
import './style.css';
import './upgrade.css';
import './workspace-v4.css';
import './v6/v6.css';
import './v61.css';
import './study/study.css';
import './academic.css';
import './study/study-workspace.css';
import './learner-settings.css';
import './staff-workspace.css';

const pages = {
  'go-cau': TypingPage,
  'tu-vung': VocabularyPage,
  'ngu-phap': GrammarPage,
  'phat-am': PronunciationPage,
  'luyen-dich-thuat': ReadingPage,
  video: VideoPage,
};
const locationRoute = () => location.hash.slice(1) || '/';
const go = path => {
  location.hash = path;
  window.scrollTo(0, 0);
};

function App() {
  const [resetLink] = useState(() =>
    location.pathname === '/reset-password' ? new URLSearchParams(location.hash.slice(1)) : null
  );
  const [route, setRoute] = useState(() => resetLink ? '/landing' : locationRoute());
  const [auth, setAuth] = useState(resetLink ? 'reset' : '');
  const [account, setAccount] = useState(null);
  const [booting, setBooting] = useState(true);
  const [error, setError] = useState('');
  const [toast, setToast] = useState('');
  const logoutPending = useRef(false);
  const adminPage = /^\/admin(?:\/|$)/.test(location.pathname);
  const [pathname, query = ''] = route.split('?');
  const parts = pathname.split('/').filter(Boolean);
  const active = account && (adminPage === (account.kind === 'Admin')) ? account : null;
  const catalog = useRemote(!active || active.kind === 'Learner' ? '/catalog' : null);
  const site = useRemote(!active || active.kind === 'Learner' ? '/catalog/demo-site' : null);

  function notify(message) {
    setToast(message);
    window.setTimeout(() => setToast(previous => previous === message ? '' : previous), 3200);
  }

  async function loadAccount() {
    try {
      setAccount(await academic('/auth/demo-account') || null);
    } catch (error) {
      setAccount(null);
      if (error.status !== 401) setError(error.message);
    } finally {
      setBooting(false);
    }
  }

  useEffect(() => {
    if (resetLink) history.replaceState(null, '', '/#/landing');
    const changeRoute = () => {
      setRoute(locationRoute());
      window.scrollTo(0, 0);
    };
    window.addEventListener('hashchange', changeRoute);
    loadAccount();
    return () => window.removeEventListener('hashchange', changeRoute);
  }, []);

  async function login(email, password, rememberMe) {
    await academic('/auth/demo-login', {
      email,
      password,
      rememberMe,
      portal: adminPage ? 'admin' : 'web'
    });
    await enterWorkspace();
  }

  async function enterWorkspace() {
    const user = await academic('/auth/demo-account');
    if (!user)
      throw new Error('Không mở được phiên đăng nhập. Hãy kiểm tra cookie của trình duyệt và thử lại.');
    setAccount(user);
    setError('');
    setAuth('');
    if (user.kind === 'Admin') go('/overview');
    else if (user.kind === 'Teacher') go('/teacher/overview');
    else if (parts[0] !== 'khoa-hoc') go('/');
  }

  async function logout() {
    if (logoutPending.current) return;
    logoutPending.current = true;
    try {
      await academic('/auth/logout', {});
    } catch (error) {
      if (error.status !== 401) {
        notify(error.message);
        return;
      }
    } finally {
      logoutPending.current = false;
    }
    setAccount(null);
    setAuth('');
    go(adminPage ? '/' : '/landing');
  }

  if (booting)
    return <div className="academic-loading" role="status">
      <Brand />
      Đang kiểm tra phiên…
    </div>;

  let content;
  if (adminPage)
    content = active ?
      <StaffPortal
        key={active.id}
        account={active}
        parts={parts}
        logout={logout}
        onRename={name => setAccount(previous => ({ ...previous, name }))}
      />
     :
      <Auth mode="login" setMode={setAuth} submit={login} admin />;
  else if (active?.kind === 'Teacher')
    content =
      <StaffPortal
        key={active.id}
        account={active}
        parts={
          parts.length === 1 && parts[0] === 'teacher' && query
            ? ['teacher', new URLSearchParams(query).get('tab')]
            : parts
        }
        logout={logout}
        onRename={name => setAccount(previous => ({ ...previous, name }))}
      />;
  else if (active)
    content =
      <Learner key={active.id} account={active} {...{ route, parts, catalog, site, notify, logout }} />;
  else if (parts[0] === 'khoa-hoc' || parts[0] === 'giao-vien') {
    content =
      <div className="v6-guest">
        <header className="v6-guest-head">
          <a href="#/landing">
            <Brand />
          </a>
          <div className="v6-actions">
            <button className="btn" onClick={() => setAuth('login')}>
              Đăng nhập
            </button>
            <button className="btn dark" onClick={() => setAuth('register')}>
              Đăng ký
            </button>
          </div>
        </header>
        <main className="guest-course-main">
          <CourseHub
            parts={parts}
            params={new URLSearchParams(query)}
            catalog={catalog}
            onLogin={() => setAuth('login')}
          />
        </main>
      </div>;
  } else {
    content =
      <Landing51
        open={setAuth}
        catalog={catalog.value?.items}
        catalogCount={catalog.value?.total}
        catalogLoading={catalog.loading}
        catalogError={catalog.error || site.error}
        retryCatalog={() => Promise.allSettled([catalog.reload(), site.reload()])}
        announcement={site.value?.announcement}
      />;
  }

  return <>
    {error &&
      <p className="academic-error" role="alert">
        {error} <button className="btn" onClick={loadAccount}>
          Thử lại
        </button>
      </p>
    }
    {content}
    {auth && !adminPage &&
      <Auth
        mode={auth}
        setMode={setAuth}
        submit={login}
        close={() => setAuth('')}
        resetLink={resetLink}
        onPasswordReset={loadAccount}
      />
    }
    {toast &&
      <div role="status" className="toast">
        {toast}
      </div>
    }
  </>;
}

function Auth({ mode, setMode, close, submit, resetLink, onPasswordReset, admin = false }) {
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [visible, setVisible] = useState({});
  const [touched, setTouched] = useState({});
  const [serverFields, setServerFields] = useState({});
  const [rememberMe, setRememberMe] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const title = useId();
  const form = useRef(null);
  const register = mode === 'register';
  const forgot = mode === 'forgot';
  const reset = mode === 'reset';
  const login = !register && !forgot && !reset;
  const userId = resetLink?.get('userId') ?? '';
  const token = resetLink?.get('token') ?? '';
  const validReset =
    /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i.test(userId) && token.length > 0 && token.length <= 4096;
  const invalidPassword = reset ? passwordError(password) : '';
  const values = { name, email, password, confirmation };
  const errors = register
    ? registrationErrors(values)
    : forgot
      ? {
          ...(!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim()) && { email: 'Nhập địa chỉ email hợp lệ.' }),
  }
      : reset
        ? {
            ...(invalidPassword && { password: invalidPassword }),
            ...(!confirmation || confirmation !== password
              ? { confirmation: 'Mật khẩu xác nhận chưa khớp.' }
              : {}),
  }
        : {
            ...(!email.trim() && { email: 'Nhập email hoặc tên đăng nhập.' }),
            ...(!password && { password: 'Nhập mật khẩu.' }),
  };

  useEffect(() => {
    if (admin) return;
    const opener = document.activeElement;
    form.current?.focus();
    return () => opener?.focus();
  }, [admin]);

  async function enter(event) {
    event.preventDefault();
    if (busy || (reset && !validReset)) return;
    setTouched({ name: true, email: true, password: true, confirmation: true });
    setServerFields({});
    if (Object.keys(errors).length) {
      event.currentTarget.elements[Object.keys(errors)[0]]?.focus();
      return;
    }
    setBusy(true);
    setError('');
    setNotice('');
    try {
      if (register) {
        await academic('/auth/demo-register', { name, email, password, confirmPassword: confirmation });
        switchMode('login');
        setNotice(
          'Yêu cầu đăng ký đã được tiếp nhận. Nếu bạn đã có tài khoản, hãy đăng nhập hoặc khôi phục mật khẩu.'
        );
      } else if (forgot) {
        await academic('/auth/forgot-password', { email: email.trim() });
        setNotice('Nếu email đủ điều kiện, liên kết sẽ có trong hộp thư demo Mailpit.');
      } else if (reset) {
        await academic('/auth/reset-password', {
          userId,
          token,
          newPassword: password,
          confirmPassword: confirmation
        });
        await onPasswordReset();
        switchMode('login');
        setNotice('Đã đổi mật khẩu. Hãy đăng nhập bằng mật khẩu mới.');
      } else await submit(email, password, rememberMe);
    } catch (error) {
      const field = {
        'academic.invalid_display_name': 'name',
        'academic.invalid_email': 'email',
        'academic.invalid_password': 'password',
        'academic.password_mismatch': 'confirmation'
      }[error.code];
      if (register && field) setServerFields({ [field]: error.message });
      else if (reset && error.code === 'identity.invalid_reset')
        setError('Liên kết đã hết hạn, đã dùng hoặc không hợp lệ. Hãy yêu cầu liên kết mới.');
      else if (error.status === 401)
        setError('Thông tin đăng nhập chưa đúng hoặc tài khoản chưa thể đăng nhập.');
      else if (error.status === 429)
        setError('Bạn đã gửi quá nhiều yêu cầu. Hãy đợi một phút rồi thử lại.');
      else setError('Không thể xử lý yêu cầu. Hãy tải lại trang hoặc thử lại sau.');
    } finally {
      setBusy(false);
    }
  }

  function switchMode(next) {
    setMode(next);
    setTouched({});
    setVisible({});
    setServerFields({});
    setError('');
    setNotice('');
    setPassword('');
    setConfirmation('');
  }

  function field(key, label, setter, attrs = {}) {
    const secret = key === 'password' || key === 'confirmation';
    const message = touched[key] && (errors[key] || serverFields[key]);
    const errorId = `${title}-${key}-error`;
    const inputId = `${title}-${key}`;
    return <div className="academic-auth-field">
      <label htmlFor={inputId}>{label}</label>
      <div className={'academic-auth-input' + (secret ? ' academic-password-input' : '')}>
        <input
          {...attrs}
          id={inputId}
          name={key}
          value={values[key]}
          required
          disabled={busy}
          type={secret ? (visible[key] ? 'text' : 'password') : attrs.type}
          aria-invalid={message ? true : undefined}
          aria-describedby={message ? errorId : undefined}
          onBlur={() => setTouched(previous => ({ ...previous, [key]: true }))}
          onChange={event => {
            setter(event.target.value);
            setServerFields({});
            setError('');
          }}
        />
        {secret &&
          <button
            type="button"
            className="academic-password-toggle"
            aria-controls={inputId}
            aria-label={`${visible[key] ? 'Ẩn' : 'Hiện'} ${label.toLowerCase()}`}
            disabled={busy}
            onClick={() => setVisible(previous => ({ ...previous, [key]: !previous[key] }))}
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
              {visible[key] ?
                <>
                  <path d="m3 3 18 18M10.7 10.7a1.8 1.8 0 0 0 2.6 2.6M9.2 5.4a10 10 0 0 1 2.8-.4c5.1 0 8.3 5 9 7a13 13 0 0 1-2 3.3M6.2 6.8A15 15 0 0 0 3 12c.7 2 3.9 7 9 7a9 9 0 0 0 4.1-1" />
                </>
               :
                <>
                  <path d="M3 12s3.2-7 9-7 9 7 9 7-3.2 7-9 7-9-7-9-7Z" />
                  <circle cx="12" cy="12" r="2.5" />
                </>
              }
            </svg>
          </button>
        }
      </div>
      {message &&
        <small className="academic-error" id={errorId} role="alert">
          {message}
        </small>
      }
    </div>;
  }

  return <div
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
      {close &&
        <button className="close" type="button" aria-label="Đóng" onClick={close} disabled={busy}>
          ×
        </button>
      }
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
      {register && field('name', 'Tên hiển thị', setName, { autoComplete: 'name', maxLength: 40 })}
      {!reset &&
        field(
          'email',
          register || admin || forgot ? 'Email' : 'Email hoặc tên đăng nhập giảng viên',
          setEmail,
          {
            type: register || admin || forgot ? 'email' : 'text',
            autoComplete: 'username',
            maxLength: 254
          }
        )}
      {!forgot &&
        field('password', reset ? 'Mật khẩu mới' : 'Mật khẩu', setPassword, {
          autoComplete: register || reset ? 'new-password' : 'current-password',
          maxLength: 128
        })}
      {(register || reset) &&
        <>
          <small>Ít nhất 8 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt.</small>
          {field('confirmation', 'Xác nhận mật khẩu', setConfirmation, {
            autoComplete: 'new-password',
            maxLength: 128
          })}
        </>
      }
      {login &&
        <label className="academic-auth-remember">
          <input
            type="checkbox"
            checked={rememberMe}
            disabled={busy}
            onChange={event => setRememberMe(event.target.checked)}
          /> Duy trì đăng nhập</label>
      }
      {reset && !validReset &&
        <p className="ws-error" role="alert">
          Liên kết đặt lại mật khẩu không hợp lệ.
        </p>
      }
      {error &&
        <p className="ws-error" role="alert">
          {error}
        </p>
      }
      {notice && <p role="status">{notice}</p>}
      <button className="btn dark" type="submit" disabled={busy || (reset && !validReset)}>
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
      {admin ?
        <a href="/">Về trang chủ EStudy</a>
       :
        <>
          {(login || reset) &&
            <button
              type="button"
              className="text-link"
              disabled={busy}
              onClick={() => switchMode('forgot')}
            >
              {reset ? 'Yêu cầu liên kết mới' : 'Quên mật khẩu?'}
            </button>
          }
          <p>
            {register ? 'Đã có tài khoản? ' : login ? 'Chưa có tài khoản? ' : ''}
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
      }
    </form>
  </div>;
}

function Learner({ account, route, parts, catalog, site, notify, logout }) {
  const base = parts[0] || '';
  const params = new URLSearchParams(route.split('?')[1]);
  const home = useRemote('/demo/home', account.id);
  const typingOverview = ['', 'landing', 'tu-dien', 'lo-trinh'].includes(base);
  const materialModule = typingOverview
    ? 'Typing'
    : base !== 'tu-vung' && pages[base]
      ? skillByRoute[base]
      : null;
  const materials = useRemote(
    materialModule ? '/demo/study-materials?module=' + materialModule : null,
    account.id
  );
  const [menu, setMenu] = useState(false);
  const [gear, setGear] = useState(false);
  const [lookup, setLookup] = useState(null);
  const [busy, setBusy] = useState(false);
  const [dark, setDark] = useState(() => localStorage.getItem('estudy:dark') === 'yes');
  const draftKey = 'estudy:onboarding-draft:' + account.id;
  const [draft, setDraft] = useState(() => {
    try {
      return JSON.parse(localStorage.getItem(draftKey));
    } catch {
      return null;
    }
  });
  const current = useRef(null);
  const queue = useRef(Promise.resolve());
  const data = {
    ...home.value,
    ...home.value?.preferences,
    id: account.id,
    email: account.email,
    dark,
    joinedAt: account.joinedAt,
    accountStatus: account.isSuspended
      ? 'Tạm khóa'
      : account.activationState === 'Active'
        ? 'Đang hoạt động'
        : 'Chờ kích hoạt',
    onboardingDraft: draft,
    materials: materials.value,
    saved: home.value?.saved || []
  };
  current.current = data;
  const setup = home.value && (!data.onboarded || base === 'chao-mung');
  const tour = useGuidedTour('learner', account.id, Boolean(home.value && !setup && !base));

  useEffect(() => {
    setMenu(false);
    setGear(false);
  }, [route]);
  useEffect(() => {
    document.documentElement.dataset.dark = dark ? 'yes' : 'no';
    return () => {
      delete document.documentElement.dataset.dark;
    };
  }, [dark]);
  useEffect(() => {
    function open(event) {
      setLookup({ query: event.detail || '', key: Date.now() });
    }
    window.addEventListener('estudy-lookup', open);
    return () => window.removeEventListener('estudy-lookup', open);
  }, []);
  useEffect(() => {
    if (home.value && !data.onboarded && base !== 'chao-mung') go('/chao-mung');
    if (
      home.value &&
      data.onboarded &&
      (base === 'bai-duoc-giao' ||
        ['khoa-hoc', 'giao-vien'].includes(base) && params.get('tab') === 'tasks'))
     {
      location.replace('#/khoa-hoc');
    }
    if (home.value && data.onboarded && base === 'tu-dien') {
      setLookup({ query: params.get('q') || '', key: Date.now() });
      go('/');
    }
  }, [home.value, route]);

  function patch(update) {
    if (typeof update !== 'function' && 'onboardingDraft' in update) {
      localStorage.setItem(draftKey, JSON.stringify(update.onboardingDraft));
      setDraft(update.onboardingDraft);
      return Promise.resolve();
    }
    const task = queue.current
      .catch(() => {})
      .then(async () => {
        const changes = typeof update === 'function' ? update(current.current) : update;
        if ('videos' in changes) {
          const key = 'estudy:local-video:' + account.id;
          localStorage.setItem(key, JSON.stringify(changes.videos));
          await home.reload();
        }
        if ('accent' in changes && current.current.accent !== changes.accent) {
          await academic(
            '/demo/profile',
            { ...current.current.preferences, accent: changes.accent },
            account.id
          );
          const updated = await home.reload();
          current.current = {
            ...current.current,
            ...updated.preferences,
            preferences: updated.preferences
          };
        }
        const bank = Object.fromEntries(
          ['saved', 'customSets', 'dictionaryHistory']
            .filter(key => key in changes)
            .map(key => [key, changes[key]])
        );
        if (!Object.keys(bank).length) return;
        await academic('/demo/bank', bank, account.id);
        current.current = { ...current.current, ...bank };
        await home.reload();
      });
    queue.current = task;
    task.catch(error => notify(error.message));
    return task;
  }

  async function finishOnboarding(values) {
    await academic(
      '/demo/profile',
      { ...values, name: data.name, revision: data.preferences.revision },
      account.id
    );
    localStorage.removeItem(draftKey);
    setDraft(null);
    await home.reload();
    go('/');
  }

  async function check() {
    if (busy) return;
    setBusy(true);
    try {
      await academic('/demo/check-in', {}, account.id);
      await home.reload();
      notify('Điểm danh thành công!');
    } catch (error) {
      notify(error.message);
    } finally {
      setBusy(false);
    }
  }

  function openDictionary(query = '') {
    setLookup({ query, key: Date.now() });
  }

  if (!home.value)
    return <div className="academic-loading" role={home.error ? 'alert' : 'status'}>
      <Brand />
      {home.error || 'Đang tải hồ sơ…'}
      {home.error &&
        <button className="btn" onClick={() => home.reload().catch(() => {})}>
          Thử lại
        </button>
      }
      <button className="btn" onClick={logout}>
        Đăng xuất
      </button>
    </div>;
  if (setup)
    return <Onboarding61
      data={data}
      userId={account.id}
      required={!data.onboarded}
      patch={patch}
      onFinish={finishOnboarding}
      onLogout={logout}
    />;

  try {
    data.videos = savedVideoLinks(localStorage.getItem('estudy:local-video:' + account.id));
  } catch {
    data.videos = [];
  }

  const context = { data, parts, params, route, patch, notify, refresh: home.reload, openDictionary };
  const Study = pages[base];
  const teacherArea = ['giao-vien', 'khoa-hoc', 'bai-duoc-giao'].includes(base);
  const nav = [
    { id: '', name: 'Trang chủ', icon: '🏠', color: 'yellow' },
    ...contentDefault.modules.filter(
      module => !module.hidden && module.id !== 'tu-dien' && module.id !== 'giao-vien'
    ),
    { id: 'hoat-dong', name: 'Tiến độ & xếp hạng', icon: '🏆', color: 'peach' },
    { id: 'giao-vien', name: 'Học cùng giáo viên', icon: '👩🏻‍🏫', color: 'pink' }
  ];
  let page;
  const vocabularyGroup = parts[1]?.match(/^giao-trinh-([0-9a-f-]{36})$/i)?.[1];
  const skill = vocabularyGroup ? undefined : skillByRoute[base];
  if (!base || base === 'landing' || base === 'tu-dien')
    page = <Home {...{ data, catalog, site, check, busy, openDictionary, materials }} />;
  else if (base === 'tu-vung' && vocabularyGroup)
    page = <CurriculumVocabularyPage key={vocabularyGroup} groupId={vocabularyGroup} context={context} />;
  else if (Study)
    page =
      materialModule && !materials.value ?
        <LoadState remote={materials} loading="Đang tải học liệu…" />
       :
        <Study key={parts.join('/')} {...context} />;
  else if (teacherArea) page = <CourseHub {...{ parts, params, catalog, account }} refresh={home.reload} />;
  else if (base === 'lo-trinh')
    page =
      <>
        {!parts[1] && <LoadState remote={materials} loading="Đang tải lộ trình tự học…" />}
        {!parts[1] && materials.value && <RoadmapStudy {...context} />}
        <CurriculumPanel account={account} parts={parts} notify={notify} refresh={home.reload} />
        {parts[1] && <LoadState remote={materials} loading="Đang tải lộ trình tự học…" />}
        {parts[1] && materials.value && <RoadmapStudy {...context} />}
      </>;
  else if (base === 'ban-be' || base === 'hoat-dong')
    page =
      <>
        <StudyHero
          title="Tiến độ & xếp hạng"
          kind="Progress"
          sub="Xem nhịp học 7 ngày, kết quả các buổi luyện và thứ hạng XP."
          action={{ to: '/lo-trinh', label: 'Mở lộ trình' }}
        />
        <LearningActivity data={data} />
        <div className="study-progress-layout">
          <Ranking account={account} />
          <History data={data} />
        </div>
      </>;
  else if (base === 'cai-dat' && params.get('tab') === 'activity') page = <History data={data} />;
  else if (base === 'cai-dat')
    page = <Profile data={data} refresh={home.reload} notify={notify} setDark={setDark} />;
  else if (base === 'phap-ly')
    page =
      <Panel title="Thông tin bản demo">
        <p>{contentDefault.site.legal}</p>
      </Panel>;
  else
    page =
      <Panel title="Không tìm thấy trang">
        <a href="#/">Về trang chủ →</a>
      </Panel>;

  return <div
    className={isVocabularyFocus(parts) ? 'app vocabulary-focus' : 'app'}
    onKeyDown={event => {
      if (event.key === 'Escape') {
        setMenu(false);
        setGear(false);
      }
    }}
  >
    {menu &&
      <button
        type="button"
        className="academic-menu-shade"
        aria-label="Đóng điều hướng"
        onClick={() => setMenu(false)}
      />
    }
    <aside className={menu ? 'sidebar open' : 'sidebar'}>
      <a href="#/" className="brand">
        <Brand />
      </a>
      <nav data-tour="learner-nav">
        {nav.map(item =>
          <a
            data-tour={item.id === 'giao-vien' ? 'learner-teacher-courses' : undefined}
            key={item.id}
            href={'#/' + item.id}
            aria-current={
              item.id === base || (item.id === 'giao-vien' && teacherArea) ? 'page' : undefined
            }
            className={
              'nav ' + (item.id === base || (item.id === 'giao-vien' && teacherArea) ? 'active' : '')
            }
          >
            <span className={'nav-icon ' + item.color} aria-hidden="true">
              {skillByRoute[item.id] ? <StudyGlyph kind={skillByRoute[item.id]} /> : item.icon}
            </span>
            {item.name}
          </a>
        )}
      </nav>
      <div className="profile">
        <div className="profile-top">
          <span className="avatar">
            {data.avatarRevision ?
              <img
                className="academic-avatar"
                src={'/api/v1/demo/profile/avatar?v=' + data.avatarRevision}
                alt=""
              />
             :
              '🌱'
            }
          </span>
          <div>
            <b>{data.name}</b>
            <small>Trình độ {data.level} · Học viên</small>
          </div>
          <button
            type="button"
            className="profile-gear"
            data-tour="learner-settings"
            aria-label="Mở cài đặt"
            aria-expanded={gear}
            aria-controls={gear ? 'profile-menu' : undefined}
            onClick={() => setGear(!gear)}
          >
            ⚙
          </button>
        </div>
        {gear &&
          <div id="profile-menu" className="profile-menu">
            <a href="#/cai-dat">⚙ Cài đặt & hồ sơ</a>
            <a href="#/hoat-dong">📅 Lịch hoạt động</a>
            <button
              onClick={() => {
                setGear(false);
                tour.start();
                go('/');
              }}
            >
              ✦ Hướng dẫn giao diện
            </button>
            <button onClick={logout}>↪ Đăng xuất</button>
          </div>
        }
        <div className="profile-stats">
          <span>
            🔥 {data.streak}
            <small>Ngày liên tiếp</small>
          </span>
          <span>
            ⭐ {data.xp}
            <small>Tổng XP</small>
          </span>
        </div>
      </div>
    </aside>
    <main>
      <div className="mobile-head">
        <button
          data-tour="learner-mobile"
          aria-label="Mở điều hướng"
          aria-expanded={menu}
          onClick={() => setMenu(!menu)}
        >
          ☰
        </button>
        <Brand />
      </div>
      {home.error &&
        <p role="alert" className="academic-error">
          {home.error}
        </p>
      }
      {skill ?
        <div key={base} className="study-workspace" data-skill={skill}>
          {page}
        </div>
       :
        page
      }
      <footer>
        {contentDefault.site.footer} · <a href="#/phap-ly">Thông tin bản demo</a>
      </footer>
    </main>
    <OwlAssistant
      data={data}
      patch={patch}
      notify={notify}
      lookup={lookup}
      onLookup={openDictionary}
      closeLookup={() => setLookup(null)}
      onTasks={() => {
        go('/');
        setTimeout(() => document.querySelector('[data-tour=learner-plan]')?.scrollIntoView(), 100);
      }}
      onReport={() => notify('Báo lỗi: gửi mô tả cho nhóm EStudy trong buổi demo.')}
      onTour={() => {
        tour.start();
        go('/');
      }}
    />
    {tour.active && <GuidedTour scope="learner" steps={learnerSteps} onClose={tour.finish} />}
  </div>;
}

function Panel({ title, children, color = 'cream', extra, tour }) {
  return <section data-tour={tour} className={'panel ' + color}>
    <div className="section-head">
      <h2>{title}</h2>
      {extra}
    </div>
    {children}
  </section>;
}

function Home({ data, catalog, site, check, busy, openDictionary, materials }) {
  const done = data.dailyPlan.filter(item => data.todayDone.includes(item.completionKey));
  const next = data.dailyPlan.find(item => !data.todayDone.includes(item.completionKey));
  const cards = contentDefault.modules.filter(module => !module.hidden && module.id !== 'tu-dien');
  const pack = typingPath(data.materials ?? [], data.level);
  const lessons = pack?.lessons.filter(lesson => !lesson.isArchived) ?? [];
  const count = lessons.filter(lesson => data.done.includes(lesson.id)).length;
  const today = data.weeklyActivity.at(-1).date;
  return <>
    {site.value?.announcement && <div className="site-announcement">{site.value.announcement}</div>}
    <section className="greeting panel cream home61-hero">
      <div className="home61-intro">
        <div>
          <span className="home61-kicker">HÀNH TRÌNH TIẾNG ANH CỦA BẠN</span>
          <h1>
            Chào {data.name}! <span>✦</span>
          </h1>
          <p>Học mỗi ngày một chút, tiến gần hơn đến mục tiêu {data.targetLevel}.</p>
          <div className="actions">
            <a className="btn dark" href={next ? '#/' + next.id : '#/lo-trinh'}>
              {next ? 'Tiếp tục học →' : 'Xem lộ trình →'}
            </a>
            <button className="btn" onClick={() => openDictionary()}>
              📖 Tra từ nhanh
            </button>
          </div>
        </div>
        <img className="home61-owl" src="/owl-estudy.svg" alt="" />
      </div>
      <div className="streak" data-tour="learner-streak">
        <span className="date">
          <small>Hôm nay</small>
          <b>
            {Number(today.slice(8))} Th {Number(today.slice(5, 7))}
          </b>
        </span>
        <div className="streak-label">
          🔥 <b>{data.streak} ngày</b>
          <small>Chuỗi học tập</small>
        </div>
        <div>
          <small>Mục tiêu mỗi ngày</small>
          <b>{data.minutes} phút</b>
        </div>
        <ol className="academic-streak-week" aria-label="Ngày có hoạt động trong 7 ngày qua">
          {data.weeklyActivity.map(day =>
            <li key={day.date} className={day.sessions || day.checkedIn ? 'active' : ''}>
              <time
                dateTime={day.date}
                aria-label={`${day.date} · ${day.sessions || day.checkedIn ? 'Có hoạt động' : 'Chưa có hoạt động'}`}
              >
                {day.date.slice(8)}
              </time>
            </li>
          )}
        </ol>
        <button className="btn red" onClick={check} disabled={busy || Boolean(data.day)}>
          {data.day ? '✓ Đã điểm danh' : '🔥 Điểm danh'}
        </button>
      </div>
    </section>
    <div className="home-title">
      <h2>{contentDefault.site.homeTitle}</h2>
      <span>— Học mỗi ngày một chút, đều đặn là được.</span>
    </div>
    <div className="feature-grid" data-tour="learner-modules">
      {cards.map(module =>
        <a key={module.id} href={'#/' + module.id} className={'feature ' + module.color}>
          <small className="pill">{module.count.toUpperCase()}</small>
          <b>{module.short || module.name}</b>
          <small>{module.desc}</small>
          <span className="feature-art">{module.icon}</span>
        </a>
      )}
    </div>
    <Panel title="Khóa học đã xuất bản" color="blue" extra={<a href="#/khoa-hoc">Xem tất cả →</a>}>
      <LoadState remote={catalog} loading="Đang tải khóa học…" />
      {catalog.value?.items.length === 0 && <p>Chưa có khóa học xuất bản.</p>}
      <div className="study-grid">
        {catalog.value?.items.slice(0, 3).map(course =>
          <a key={course.id} className="study-tile" href={'#/khoa-hoc/' + course.id}>
            <span className="study-tile-icon">📘</span>
            <div>
              <b>{course.title}</b>
              <small>
                {course.level}
                {course.teacherName && ` · ${course.teacherName}`}
              </small>
            </div>
            <span>›</span>
          </a>
        )}
      </div>
    </Panel>
    <div className="split">
      <Panel
        title="🗒️ Kế hoạch hôm nay"
        tour="learner-plan"
        color="yellow"
        extra={
          data.dailyPlan.length > 0 &&
            <span className="ring">
              {done.length}/{data.dailyPlan.length}
              <small>bài</small>
            </span>
        }
      >
        <div className="rows">
          {data.dailyPlan.map(item =>
            <a
              className={'line ' + (item.completionKey === next?.completionKey ? 'highlight' : '')}
              key={item.completionKey}
              href={'#/' + item.id}
            >
              <span className="line-icon">{done.includes(item) ? '✅' : '◯'}</span>
              <div>
                <small>{item.type}</small>
                <b>{item.title}</b>
              </div>
              <span>
                {done.includes(item)
                  ? 'Đã học'
                  : item.remainingMinutes < item.minutes
                    ? `Còn ${item.remainingMinutes} phút`
                    : `${item.minutes} phút`} ›</span>
            </a>
          )}
        </div>
        {data.dailyPlan.length === 0 &&
          <p>
            Chưa có bài gợi ý phù hợp với trình độ và thời lượng hiện tại. Bạn có thể mở lộ trình để học
            thêm.
          </p>
        }
        {data.dailyPlan.length > 0 && !next && <p>Đã hoàn thành các bài gợi ý hôm nay.</p>}
        <div className="plan-foot">
          <b>
            Bài đã làm · {done.reduce((sum, item) => sum + item.minutes, 0)}/{data.minutes} phút ước tính
          </b>
        </div>
      </Panel>
      <Panel title="🗺️ Lộ trình & giáo trình" tour="learner-road" extra={<a href="#/lo-trinh">Mở →</a>}>
        <LoadState remote={materials} loading="Đang tải lộ trình tự học…" />
        {pack &&
          <div className="road-stat">
            <strong>{Math.round(count * 100 / lessons.length)}%</strong>
            <p>
              {count}/{lessons.length} bài gõ trong lộ trình {pack.level}
            </p>
          </div>
        }
        {data.curriculum ?
          <>
            <p>
              <b>{data.curriculum.title}</b> · {data.curriculum.completed}/{data.curriculum.total} mục đã
              học
            </p>
            <a className="btn" href={'#/lo-trinh/' + data.curriculum.id}>
              Tiếp tục giáo trình →
            </a>
          </>
         :
          <a className="btn" href="#/lo-trinh">
            Chọn giáo trình →
          </a>
        }
      </Panel>
    </div>
    <LearningActivity data={data} />
    <div className="split">
      <Ranking account={data} />
      <History data={data} short />
    </div>
  </>;
}

function LearningActivity({ data }) {
  return <div className="split academic-analytics">
    <Panel title="Hoạt động 7 ngày" color="blue">
      <div className="academic-learner-metrics">
        <div>
          <small>Tổng XP</small>
          <b>{data.xp} XP</b>
        </div>
        <div>
          <small>Thời lượng phiên học</small>
          <b>{duration(data.durationSeconds)}</b>
        </div>
        <a href="#/tu-vung/review">
          <small>Từ cần ôn</small>
          <b>{data.dueWords} từ →</b>
        </a>
      </div>
      <WeekActivity days={data.weeklyActivity} />
      {!data.weeklyActivity.some(day => day.sessions) &&
        <p className="muted">Chưa có phiên hoàn thành trong 7 ngày qua.</p>
      }
    </Panel>
    <Panel title="Tiến độ tự học">
      <ul className="academic-count-bars">
        {data.moduleProgress.map(row =>
          <li key={row.module}>
            <div>
              <span>{moduleName(row.module)}</span>
              <b>{row.total === null ? `${row.completed} bộ đã học` : `${row.completed}/${row.total}`}</b>
            </div>
            {row.total !== null &&
              <progress aria-label={moduleName(row.module)} value={row.completed} max={row.total} />
            }
          </li>
        )}
      </ul>
    </Panel>
  </div>;
}

function Ranking({ account }) {
  const ranking = useRemote('/leaderboard?period=all-time', account.id);
  return <Panel title="🏆 Bảng xếp hạng XP" color="peach">
    <LoadState remote={ranking} loading="Đang tải bảng xếp hạng…" />
    <ol className="rows study-ranking">
      {ranking.value?.items?.slice(0, 8).map((item, index) =>
        <li className={'line study-rank-row' + (item.isYou ? ' is-you' : '')} key={index}>
          <span className="study-rank-number" aria-label={'Hạng ' + item.rank}>
            {item.rank}
          </span>
          <b>
            {item.displayName}
            {item.isYou ? ' · Bạn' : ''}
          </b>
          <span>{item.xp} XP</span>
        </li>
      )}
    </ol>
    {ranking.value?.items?.length === 0 && <p>Chưa có học viên đạt XP.</p>}
  </Panel>;
}

function History({ data, short }) {
  const [page, setPage] = useState(1);
  const history = useRemote(short ? null : `/demo/history?page=${page}&pageSize=20`, data.id);
  const completed = short ? data.history.slice(0, 4) : history.value?.items;
  return <Panel title="📅 Lịch sử học tập" color="pink" extra={short && <a href="#/hoat-dong">Xem tất cả →</a>}>
    {!short && <a href="#/tu-vung/review">Ôn từ đến hạn →</a>}
    {!short && <LoadState remote={history} loading="Đang tải lịch sử…" />}
    {completed?.length === 0 && <p>Chưa có phiên học hoàn thành.</p>}
    <div className="rows">
      {completed?.map(row =>
        <HistoryRow key={row.id} row={row} accountId={data.id} />
      )}
    </div>
    {!short && history.value &&
      <HistoryPager page={page} hasMore={history.value.hasMore} onChange={setPage} />
    }
  </Panel>;
}

function HistoryRow({ row, accountId }) {
  const [open, setOpen] = useState(false);
  const course = row.module === 'Course';
  const detail = useRemote(
    open ? course ? `/sessions/${row.id}/result` : `/demo/history/${row.id}` : null,
    accountId
  );
  const category = row.isRetry
    ? 'Ôn lại'
    : row.mode === 'review'
      ? 'Ôn từ đến hạn'
      : row.courseTitle || moduleName(row.module);
  return <details onToggle={event => setOpen(event.currentTarget.open)}>
    <summary className="breakable">
      <b>{row.title}</b>
      {(row.isRetry || row.mode === 'review') && row.title !== category && ` · ${category}`} ·{' '}
      {row.percent === null ? 'Không tính điểm' : Number(row.percent.toFixed(1)) + '%'}
    </summary>
    <small>
      {category} · {dateTime.format(new Date(row.completedAt))} · {duration(row.durationSeconds)}
    </small>
    {open &&
      <>
        <LoadState remote={detail} loading="Đang tải chi tiết phiên…" />
        {detail.value &&
          (course ?
            <CompletionResult result={detail.value} />
           :
            <StudyHistoryDetail detail={detail.value} />
          )}
      </>
    }
  </details>;
}

function Profile({ data, refresh, notify, setDark }) {
  const [values, setValues] = useState(() => ({ ...data.preferences }));
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const joined = data.joinedAt
    ? new Date(data.joinedAt).toLocaleDateString('vi-VN', {
        dateStyle: 'medium',
        timeZone: 'Asia/Ho_Chi_Minh'
      })
    : null;

  function change(key, value) {
    setValues(current => ({
      ...current,
      [key]: value,
      ...(key === 'level' && LEVELS.indexOf(value) > LEVELS.indexOf(current.targetLevel)
        ? { targetLevel: value }
        : {})
    }));
  }
  async function save(e) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    setError('');
    try {
      await academic('/demo/profile', values, data.id);
      const updated = await refresh();
      setValues({ ...updated.preferences });
      notify('Đã cập nhật hồ sơ');
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }

  function changeTheme(event) {
    const checked = event.target.checked;
    localStorage.setItem('estudy:dark', checked ? 'yes' : 'no');
    setDark(checked);
  }

  return <div className="study-workspace learner-settings">
    <StudyHero
      kind="Settings"
      title="Cài đặt & hồ sơ"
      sub="Quản lý thông tin cá nhân và tùy chọn học tập."
    />
    <div className="settings-layout">
      <section className="study-card settings-card" aria-labelledby="settings-profile">
        <h2 id="settings-profile">Hồ sơ học viên</h2>
        <LearnerAvatar data={data} refresh={refresh} />
        <form id="learner-profile" className="settings-profile-form" onSubmit={save}>
          <div className="settings-fields">
            <label>
              Tên hiển thị
              <input
                required
                minLength={2}
                maxLength={40}
                autoComplete="nickname"
                disabled={busy}
                value={values.name}
                onChange={event => change('name', event.target.value)}
              />
            </label>
            <label>
              Email
              <input type="email" value={data.email} readOnly />
            </label>
          </div>
          <dl className="settings-facts">
            <div>
              <dt>Trạng thái tài khoản</dt>
              <dd>
                <span className="settings-account-status">{data.accountStatus}</span>
              </dd>
            </div>
            {joined &&
              <div>
                <dt>Ngày tham gia</dt>
                <dd>
                  <time dateTime={data.joinedAt}>{joined}</time>
                </dd>
              </div>
            }
          </dl>
          {error &&
            <p className="study-error" role="alert">
              {error} <button
                type="button"
                className="btn study-button"
                disabled={busy}
                onClick={async () => {
                  try {
                    const current = await refresh();
                    setValues({ ...current.preferences });
                    setError('');
                  } catch (failure) {
                    setError(failure.message);
                  }
                }}
              >
                Tải hồ sơ mới nhất
              </button>
            </p>
          }
          <button className="btn study-button study-primary" type="submit" disabled={busy}>
            {busy ? 'Đang lưu…' : 'Lưu hồ sơ'}
          </button>
        </form>
      </section>
      <div className="settings-side">
        <section className="study-card settings-card" aria-labelledby="settings-learning">
          <h2 id="settings-learning">Tùy chọn học tập</h2>
          <div className="settings-fields settings-preferences">
            <label>
              Trình độ hiện tại
              <select
                form="learner-profile"
                disabled={busy}
                value={values.level}
                onChange={e => change('level', e.target.value)}
              >
                {LEVELS.map(level =>
                  <option key={level}>{level}</option>
                )}
              </select>
            </label>
            <label>
              Trình độ mục tiêu
              <select
                form="learner-profile"
                disabled={busy}
                value={values.targetLevel}
                onChange={e => change('targetLevel', e.target.value)}
              >
                {LEVELS.slice(LEVELS.indexOf(values.level)).map(level =>
                  <option key={level}>{level}</option>
                )}
              </select>
            </label>
            <label>
              Mục đích học
              <select
                form="learner-profile"
                disabled={busy}
                value={values.goal}
                onChange={e => change('goal', e.target.value)}
              >
                {GOALS.map(goal =>
                  <option key={goal}>{goal}</option>
                )}
              </select>
            </label>
            <label>
              Giọng đọc mặc định
              <select
                form="learner-profile"
                disabled={busy}
                value={values.accent}
                onChange={e => change('accent', e.target.value)}
              >
                {ACCENTS.map(accent =>
                  <option key={accent}>{accent}</option>
                )}
              </select>
            </label>
            <label>
              Thời lượng mỗi ngày
              <select
                form="learner-profile"
                disabled={busy}
                value={values.minutes}
                onChange={e => change('minutes', Number(e.target.value))}
              >
                {MINUTES.map(minutes =>
                  <option key={minutes} value={minutes}>
                    {minutes} phút
                  </option>
                )}
              </select>
            </label>
          </div>
          <label className="settings-theme settings-privacy">
            <span>Cho phép chia sẻ hoạt động</span>
            <input
              form="learner-profile"
              type="checkbox"
              role="switch"
              disabled={busy}
              checked={values.privacy}
              onChange={e => change('privacy', e.target.checked)}
            />
            <span className="settings-toggle" aria-hidden="true" />
          </label>
          <a className="btn study-button settings-setup" href="#/chao-mung">
            Thiết lập lại hành trình học
          </a>
        </section>
        <section className="study-card settings-card" aria-labelledby="settings-appearance">
          <h2 id="settings-appearance">Giao diện</h2>
          <label className="settings-theme">
            <span>Giao diện tối</span>
            <input type="checkbox" role="switch" checked={data.dark} onChange={changeTheme} />
            <span className="settings-toggle" aria-hidden="true" />
          </label>
        </section>
      </div>
    </div>
    <div className="settings-teacher">
      <TeacherApplication data={data} />
    </div>
  </div>;
}

function LearnerAvatar({ data, refresh }) {
  const [busy, setBusy] = useState(false);
  const [file, setFile] = useState(null);
  const [preview, setPreview] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const input = useRef(null);
  const hintId = useId();
  const path = '/demo/profile/avatar';
  const initials = data.name
    .trim()
    .split(/\s+/)
    .slice(-2)
    .map(part => part[0])
    .join('')
    .toLocaleUpperCase('vi-VN');
  const image = preview || (data.avatarRevision ? '/api/v1' + path + '?v=' + data.avatarRevision : '');

  useEffect(() => {
    if (!file) {
      setPreview('');
      return;
    }
    const url = URL.createObjectURL(file);
    setPreview(url);
    return () => URL.revokeObjectURL(url);
  }, [file]);

  function selectPhoto(event) {
    const selected = event.target.files?.[0] || null;
    setMessage('');
    if (selected && selected.size > 2 * 1024 * 1024) {
      event.target.value = '';
      setFile(null);
      setError('Ảnh đại diện phải từ 2 MB trở xuống.');
      return;
    }
    setFile(selected);
    setError('');
  }

  function clearPhoto() {
    if (input.current) input.current.value = '';
    setFile(null);
  }

  async function change(event) {
    event.preventDefault();
    if (busy) return;
    const removing = event.nativeEvent.submitter?.value === 'remove';
    if (!removing && !file) return;
    setBusy(true);
    setMessage('');
    setError('');
    const command = { expectedAccountId: data.id, expectedRevision: data.avatarRevision };
    try {
      if (!removing) {
        const { token } = await academic('/auth/csrf');
        const query = new URLSearchParams({ expectedAccountId: data.id });
        if (data.avatarRevision) query.set('expectedRevision', data.avatarRevision);
        const response = await fetch('/api/v1' + path + '?' + query, {
          method: 'POST',
          credentials: 'same-origin',
          headers: { 'Content-Type': file.type, 'X-CSRF-TOKEN': token },
          body: file
        });
        if (!response.ok) {
          const problem = await response.json().catch(() => ({}));
          throw new Error(problem.title || 'Không lưu được ảnh đại diện.');
        }
      } else await academic(path + '/remove', command, data.id);
      clearPhoto();
      await refresh();
      setMessage(removing ? 'Đã gỡ ảnh đại diện.' : 'Đã lưu ảnh đại diện.');
    } catch (failure) {
      setError(failure.message);
    } finally {
      setBusy(false);
    }
  }

  return <form className="settings-avatar-form" onSubmit={change} aria-label="Quản lý ảnh đại diện">
    <div className="settings-avatar">
      {image ?
        <img
          className="academic-avatar-preview"
          src={image}
          alt={preview ? 'Ảnh đã chọn' : 'Ảnh đại diện hiện tại'}
        />
       :
        <span aria-hidden="true">{initials}</span>
      }
    </div>
    <div className="settings-avatar-content">
      <b>Ảnh đại diện</b>
      <small id={hintId}>JPG, PNG hoặc WebP tĩnh, tối đa 2 MB.</small>
      <div className="settings-avatar-actions">
        <label className="btn study-button settings-file" aria-disabled={busy || undefined}>
          Chọn ảnh
          <input
            className="study-sr-only"
            ref={input}
            type="file"
            accept="image/jpeg,image/png,image/webp"
            disabled={busy}
            aria-label="Ảnh đại diện"
            aria-describedby={hintId}
            onChange={selectPhoto}
          />
        </label>
        {file &&
          <button className="btn study-button study-primary" type="submit" value="upload" disabled={busy}>
            {busy ? 'Đang tải ảnh…' : 'Tải ảnh lên'}
          </button>
        }
        {file &&
          <button
            className="btn study-button"
            type="button"
            disabled={busy}
            onClick={() => {
              clearPhoto();
              setError('');
            }}
          >
            Bỏ chọn
          </button>
        }
        {data.avatarRevision && !file &&
          <button className="btn study-button" type="submit" value="remove" disabled={busy}>
            {busy ? 'Đang gỡ ảnh…' : 'Gỡ ảnh'}
          </button>
        }
      </div>
      {file && <small role="status">{file.name}</small>}
      {message &&
        <p className="settings-avatar-message" role="status">
          {message}
        </p>
      }
      {error &&
        <p className="study-error" role="alert">
          {error}
        </p>
      }
    </div>
  </form>;
}

function TeacherApplication({ data }) {
  const current = useRemote('/teacher-applications/me', data.id);
  const partnership = useRemote(
    current.value?.application?.status === 'Approved' ? '/teacher/partnership' : null,
    data.id
  );
  const [editing, setEditing] = useState(false);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const application = current.value?.application;
  const status = { Pending: 'Chờ xét duyệt', Approved: 'Đã duyệt', Rejected: 'Từ chối' };
  async function submit(event) {
    event.preventDefault();
    if (busy) return;
    const form = Object.fromEntries(new FormData(event.currentTarget));
    setBusy(true);
    setError('');
    try {
      await academic('/teacher-applications/me', {
        ...form,
        expectedAccountId: data.id,
        requestId: crypto.randomUUID(),
        previousApplicationId: application?.id || null,
        previousRevision: application?.revision || null
      });
      await current.reload();
      setEditing(false);
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }
  return <Panel title="Ứng tuyển giảng viên">
    <LoadState remote={current} />
    {application &&
      <p>
        {status[application.status]}
        {application.decisionReason && ' · ' + application.decisionReason}
      </p>
    }
    {application?.status === 'Approved' &&
      <>
        <LoadState remote={partnership} />
        {partnership.value && <TeacherActivation partnership={partnership} accountId={data.id} />}
      </>
    }
    {current.value &&
      (!application || application.status === 'Rejected') &&
      (editing ?
        <form className="academic-form" onSubmit={submit}>
          <p>
            Giới thiệu, bằng cấp và kinh nghiệm xuất hiện trong danh bạ khi giảng viên có khóa công khai.
          </p>
          <label>
            Họ tên
            <input
              name="fullName"
              required
              maxLength={160}
              defaultValue={application?.fullName || data.name}
            />
          </label>
          {[
            ['bio', 'Giới thiệu'],
            ['teachingExperience', 'Kinh nghiệm giảng dạy'],
            ['motivation', 'Lý do ứng tuyển'],
            ['qualificationSummary', 'Bằng cấp hoặc chứng chỉ']
          ].map(([field, label]) =>
            <label key={field}>
              {label}
              <textarea name={field} required maxLength={2000} defaultValue={application?.[field]} />
            </label>
          )}
          {error &&
            <p className="academic-error" role="alert">
              {error}
            </p>
          }
          <button className="btn dark" type="submit" disabled={busy}>
            Gửi hồ sơ
          </button>
          <button className="btn" type="button" onClick={() => setEditing(false)}>
            Hủy
          </button>
        </form>
       :
        <button className="btn" onClick={() => setEditing(true)}>
          {application ? 'Gửi lại hồ sơ' : 'Tạo hồ sơ ứng tuyển'}
        </button>
      )}
  </Panel>;
}

function TeacherActivation({ partnership, accountId }) {
  const { teacher, grant } = partnership.value;
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const requestId = useRef(null);

  async function activate(event) {
    event.preventDefault();
    if (busy) return;
    const input = Object.fromEntries(new FormData(event.currentTarget));
    const invalidPassword = passwordError(input.newPassword);
    if (invalidPassword || input.newPassword !== input.confirmPassword) {
      setError(invalidPassword || 'Mật khẩu xác nhận chưa khớp.');
      return;
    }
    setBusy(true);
    setError('');
    requestId.current ??= crypto.randomUUID();
    try {
      await academic(
        '/teacher/activate',
        { ...input, expectedAccountId: accountId, grantId: grant.grantId, requestId: requestId.current },
        accountId
      );
      await partnership.reload();
    } catch (error) {
      setError(
        error.code === 'identity.reauthentication_failed'
          ? 'Mật khẩu học viên chưa đúng.'
          : error.status === 429
            ? 'Bạn đã thử quá nhiều lần. Hãy đợi một phút rồi thử lại.'
            : 'Không thể kích hoạt tài khoản giảng viên. Hãy kiểm tra thông tin hoặc tải lại trang.'
      );
    } finally {
      setBusy(false);
    }
  }

  if (!teacher) return <p>Hồ sơ đã duyệt và đang chờ quản trị viên cấp tài khoản.</p>;
  if (teacher.activationState === 'Active')
    return <p>Tài khoản giảng viên đã kích hoạt. Đăng nhập ở cổng Teacher với tên <strong>{teacher.username}</strong>.
    </p>;
  if (!grant) return <p>Yêu cầu kích hoạt đã hết hạn hoặc tạm dừng. Liên hệ quản trị viên.</p>;
  return <form className="academic-form" onSubmit={activate}>
    {partnership.value.notices?.[0]?.kind === 'Reissued' &&
      <p role="status">Quản trị viên đã cấp lại yêu cầu kích hoạt.</p>
    }
    <p>
      Tên đăng nhập giảng viên <strong>{teacher.username}</strong> · Hạn kích hoạt{' '}
      <time dateTime={grant.expiresAt}>{dateTime.format(new Date(grant.expiresAt))}</time>
    </p>
    <label>
      Mật khẩu học viên hiện tại
      <input
        name="learnerPassword"
        type="password"
        autoComplete="current-password"
        minLength={8}
        maxLength={128}
        required
      />
    </label>
    <label>
      Mật khẩu mới cho giảng viên
      <input
        name="newPassword"
        type="password"
        autoComplete="new-password"
        minLength={8}
        maxLength={128}
        required
      />
    </label>
    <label>
      Xác nhận mật khẩu mới
      <input
        name="confirmPassword"
        type="password"
        autoComplete="new-password"
        minLength={8}
        maxLength={128}
        required
      />
    </label>
    {error &&
      <p className="academic-error" role="alert">
        {error}
      </p>
    }
    <button className="btn dark" type="submit" disabled={busy}>
      {busy ? 'Đang kích hoạt…' : 'Kích hoạt tài khoản giảng viên'}
    </button>
  </form>;
}

createRoot(document.getElementById('root')).render(<App />);
