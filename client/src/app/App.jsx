import { lazy, Suspense, useState } from 'react';
import LandingPage from '../features/landing/LandingPage.jsx';
import { Brand } from '../shared/ui/Brand.jsx';
import { useRemote } from '../shared/api/useRemote.js';
import '../styles/guidedTour.css';
import { CourseHub } from '../features/courses/index.js';
import '../styles/studyMaterialEditor.css';
import '../styles/teacherWorkspace.css';
import { useHashRoute } from '../shared/navigation/useHashRoute.js';
import { useSession } from '../features/auth/useSession.js';
import { Auth } from '../features/auth/Auth.jsx';
import { Learner } from '../features/learner/Learner.jsx';

import '../styles/base.css';
import '../styles/components.css';
import '../styles/workspaceLayout.css';
import '../styles/workspaceControls.css';
import '../styles/learnerWorkspace.css';
import '../styles/selfStudy.css';
import '../styles/application.css';
import '../styles/selfStudyWorkspace.css';
import '../styles/learnerSettings.css';
import '../styles/staffWorkspace.css';
import '../styles/learningStudio.css';

const StaffPortal =
  import.meta.env.VITE_API_VERSION === '1'
    ? lazy(() =>
        import('../features/staff/StaffPortal.jsx').then(({ StaffPortal }) => ({
          default: StaffPortal,
        }))
      )
    : null;

function GuestPages({ parts, query, setAuth, catalog, site }) {
  if (parts[0] === 'khoa-hoc' || parts[0] === 'giao-vien')
    return (
      <div className="v6-guest">
        <header className="v6-guest-head">
          <a href="#/landing">
            <Brand />
          </a>
          <div className="v6-actions">
            <button
              className="btn"
              onClick={() => setAuth('login')}
            >
              Đăng nhập
            </button>
            <button
              className="btn dark"
              onClick={() => setAuth('register')}
            >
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
      </div>
    );

  return (
    <LandingPage
      open={setAuth}
      catalog={catalog.value?.items}
      catalogCount={catalog.value?.total}
      catalogLoading={catalog.loading}
      catalogError={catalog.error || site.error}
      retryCatalog={() => Promise.allSettled([catalog.reload(), site.reload()])}
      announcement={site.value?.announcement}
    />
  );
}

function Demo() {
  const { route, parts, query, resetLink } = useHashRoute();
  const [toast, setToast] = useState('');
  const adminPage = /^\/admin(?:\/|$)/.test(location.pathname);

  const {
    active,
    booting,
    error,
    auth,
    setAuth,
    login,
    logout,
    rename,
    loadAccount,
  } = useSession({
    adminPage,
    page: parts[0],
    resetLink,
    notify,
  });
  const showCatalog = !active || active.kind === 'Learner';
  const catalog = useRemote(showCatalog ? '/catalog' : null);
  const site = useRemote(showCatalog ? '/catalog/demo-site' : null);

  function notify(message) {
    setToast(message);
    window.setTimeout(
      () => setToast(previous => (previous === message ? '' : previous)),
      3200
    );
  }

  if (booting)
    return (
      <div
        className="academic-loading"
        role="status"
      >
        <Brand />
        Đang kiểm tra phiên…
      </div>
    );

  let content;

  if (adminPage && !active) {
    content = (
      <Auth
        mode="login"
        setMode={setAuth}
        submit={login}
        admin
      />
    );
  } else if (adminPage || active?.kind === 'Teacher') {
    const legacyTab =
      !adminPage && parts.length === 1 && parts[0] === 'teacher' && query;
    content = (
      <Suspense
        fallback={
          <div
            className="academic-loading"
            role="status"
          >
            Đang tải không gian làm việc…
          </div>
        }
      >
        <StaffPortal
          key={active.id}
          account={active}
          parts={
            legacyTab
              ? ['teacher', new URLSearchParams(query).get('tab')]
              : parts
          }
          logout={logout}
          onRename={rename}
        />
      </Suspense>
    );
  } else if (active) {
    content = (
      <Learner
        key={active.id}
        account={active}
        {...{ route, parts, catalog, site, notify, logout }}
      />
    );
  } else {
    content = <GuestPages {...{ parts, query, setAuth, catalog, site }} />;
  }

  return (
    <>
      {error && (
        <p
          className="academic-error"
          role="alert"
        >
          {error}{' '}
          <button
            className="btn"
            onClick={loadAccount}
          >
            Thử lại
          </button>
        </p>
      )}
      {content}
      {auth && !adminPage && (
        <Auth
          mode={auth}
          setMode={setAuth}
          submit={login}
          close={() => setAuth('')}
          resetLink={resetLink}
          onPasswordReset={loadAccount}
        />
      )}
      {toast && (
        <div
          role="status"
          className="toast"
        >
          {toast}
        </div>
      )}
    </>
  );
}
import { Workspace } from './Workspace';
import '../styles/workspace.css';
import '../styles/notebook.css';
import '../styles/skillPages.css';
import '../styles/workspacesV2.css';
import '../styles/access.css';
import '../styles/wordLookup.css';
import '../styles/lessonNotebook.css';
import '../styles/guestStudy.css';
import '../styles/feedback.css';
import '../styles/inkInput.css';
import '../styles/typingLesson.css';
import '../styles/flipCard.css';
export function App() {
  return import.meta.env.VITE_API_VERSION === '1' ? <Demo /> : <Workspace />;
}
