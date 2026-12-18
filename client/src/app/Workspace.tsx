import {
  Typing,
  Grammar,
  Vocabulary,
  Reading,
  Videos,
} from '../features/learner/Skills';
import { PlanPanels } from '../features/learner/Today';
import { PageTitle } from '../features/learner/Notebook';
import { Notebook } from '../features/learner/Notebook';
import { useState, useEffect, useCallback } from 'react';
import { Rail, staffIcons } from '../shared/ui/WorkspaceUI';
import { Brand } from '../shared/ui/Brand';
import { useHashRoute, go } from '../shared/navigation/useHashRoute';
import { Session, useAccount } from '../shared/api/session';
import {
  csrf,
  request,
  clearSession,
  HttpError,
  sessionEvents,
  type Schema,
} from '../shared/api/v2';
import { useCommand } from '../shared/api/useQuery';
import { Status } from '../shared/ui/Remote';
import { Welcome, Directory, Comments } from '../features/courses/Classroom';
import { Access, accessMode, consumeLink } from '../features/auth/Access';
import { SwitchWorkspace } from '../features/auth/SwitchWorkspace';
import { AccessDialog } from '../features/auth/AccessDialog';
import { Goals } from '../features/onboarding/Goals';
import { Today } from '../features/learner/Today';
import { Schedule, Xp } from '../features/learner/Plan';
import { Knowledge } from '../features/learner/Knowledge';
import { Study } from '../features/self-study/Study';
import { Library, Ranking, Profile } from '../features/learner/Library';
import { Dictionary, Decks } from '../features/self-study/Dictionary';
import { Apply, Teaching } from '../features/teachers/Management';
import { adminPages, Administration } from '../features/staff/Administration';
import { Social, useEvents } from '../features/social/Social';
const entryPath = location.pathname;
const channel =
  typeof BroadcastChannel !== 'undefined'
    ? new BroadcastChannel('estudy-session')
    : null;
export function Workspace() {
  const [token] = useState(consumeLink);
  const [state, set] = useState<{ user?: Schema['Session']; error?: Error }>();
  const reload = useCallback(async (broadcast = false) => {
    clearSession();
    set(undefined);
    if (broadcast) channel?.postMessage('refresh');
    try {
      await csrf();
      set({ user: await request('getSession', {}) });
    } catch (e) {
      if (e instanceof HttpError && e.status === 401) set({});
      else if (e instanceof Error && e.name !== 'AbortError') set({ error: e });
    }
  }, []);
  useEffect(() => {
    reload(
      [
        '/auth/complete',
        '/auth/google/register',
        '/auth/google/verify-account',
      ].includes(entryPath)
    );
    const change = () => {
      go('/');
      reload();
    };
    const lost = () => {
      go('/');
      reload(true);
    };
    const restored = (e: PageTransitionEvent) => {
      if (e.persisted) change();
    };
    window.addEventListener('pageshow', restored);
    channel?.addEventListener('message', change);
    sessionEvents.addEventListener('invalidate', lost);
    return () => {
      window.removeEventListener('pageshow', restored);
      channel?.removeEventListener('message', change);
      sessionEvents.removeEventListener('invalidate', lost);
      clearSession();
    };
  }, [reload]);
  if (!state)
    return (
      <p
        className="academic-loading"
        role="status"
      >
        Đang kiểm tra phiên…
      </p>
    );
  if (state.error)
    return (
      <div className="desk">
        <p role="alert">
          {state.error.message}{' '}
          <button onClick={() => reload()}>Thử lại</button>
        </p>
      </div>
    );
  return (
    <Session.Provider value={{ user: state.user, refresh: () => reload(true) }}>
      <Shell token={token} />
    </Session.Provider>
  );
}
function Shell({ token }: { token: string }) {
  const { user, can, refresh } = useAccount(),
    job = useCommand();
  const unread = useEvents();
  const { parts, query, route, overlay, dismiss } = useHashRoute(
      user ? undefined : accessMode
    ),
    [page = '', id, sub] = parts;
  const params = new URLSearchParams(query);
  const learn = user?.nextStep === 'Learn',
    teach = user?.nextStep === 'Teach',
    admin = user?.nextStep === 'Admin' && can('admin.access');
  const nav: Record<string, string> = {};
  if (!user) nav.dictionary = 'Từ điển';
  if (!user) nav['khoa-hoc'] = 'Học với giáo viên';
  if (admin) Object.assign(nav, adminPages(can));
  if (teach) {
    nav[''] = 'Tổng quan';
    nav.manage = 'Quản lý lớp';
    if (can('class.manage.own')) nav.students = 'Học viên';
    nav.questions = 'Hỏi đáp';
  }

  if (teach && can('social.use'))
    Object.assign(nav, { friends: 'Bạn bè', chat: 'Tin nhắn' });
  if (user && !user.onboardingRequired && user.emailVerified)
    nav.notifications = 'Thông báo';
  const popup = overlay && (
    <AccessDialog
      mode={overlay}
      token={token}
      dismiss={dismiss}
    />
  );
  if (!user && !page)
    return (
      <>
        <Welcome />
        {popup}
      </>
    );
  function screen() {
    if (page === 'reset' || page === 'confirm')
      return (
        <Access
          mode={page}
          token={token}
        />
      );
    if (user?.nextStep === 'VerifyEmail')
      return (
        <Access
          mode="verify"
          token={token}
        />
      );
    if (user?.nextStep === 'Onboarding')
      return (
        <>
          <Goals />
          <SwitchWorkspace />
        </>
      );
    if (['dictionary', 'sounds', 'affixes', 'verbs'].includes(page))
      return (
        <Dictionary
          page={page}
          id={id}
        />
      );
    if (
      (!user || learn) &&
      ['khoa-hoc', 'giao-vien', 'enrolled'].includes(page)
    )
      return (
        <Directory
          page={page}
          id={id}
        />
      );
    if (
      user &&
      page === 'comments' &&
      id &&
      sub &&
      (learn || teach || can('comment.moderate.all'))
    )
      return (
        <Comments
          classId={id}
          lessonId={sub}
        />
      );
    if (learn && page === 'friends' && can('social.use'))
      return (
        <>
          <PageTitle page="friends">
            <a href="#/progress">Lịch sử</a>
            <a href="#/ranking">Xếp hạng</a>
            <a href="#/xp">Điểm XP</a>
            <a href="#/notifications">Bảng tin</a>
          </PageTitle>
          <PlanPanels />
          <div className="split">
            <Xp />
            <Social page={page} />
          </div>
        </>
      );
    if (
      user &&
      (page === 'notifications' ||
        ((page === 'friends' || page === 'chat') &&
          can('social.use') &&
          (learn || teach)))
    )
      return (
        <Social
          page={page}
          id={id}
        />
      );
    if (user && page === 'profile') return <Profile />;
    if (admin)
      return (
        <Administration
          page={page}
          id={id}
        />
      );
    if (teach)
      return (
        <Teaching
          page={page}
          id={id}
          tab={sub}
        />
      );
    if (learn && can('teacher.apply') && page === 'apply') return <Apply />;
    if (learn) {
      if (page === 'knowledge' && import.meta.env.MODE !== 'mock')
        return <Knowledge />;
      if (page === 'typing') return <Typing />;
      if (page === 'vocabulary') return <Vocabulary />;
      if (page === 'grammar') return <Grammar />;
      if (page === 'reading') return <Reading />;
      if (page === 'videos') return <Videos />;
      if (['lessons', 'paths', 'progress', 'oxford'].includes(page))
        return (
          <Library
            params={params}
            page={page}
            id={id}
          />
        );
      if (page === 'ranking') return <Ranking />;
      if (page === 'decks' || (page === 'review' && can('study.learn')))
        return (
          <Decks
            id={id}
            review={page === 'review'}
          />
        );
      if (page === 'goals') return <Goals />;
      if (page === 'schedule') return <Schedule />;
      if (page === 'xp') return <Xp />;
      if (can('study.learn') && (page === 'study' || page === 'attempt') && id)
        return (
          <Study
            key={page + '/' + id + '?' + params.toString()}
            id={id}
            resume={page === 'attempt'}
            params={params}
          />
        );
      return <Today />;
    }
    if (!user)
      return (
        <AccessDialog
          token={token}
          mode="login"
          dismiss={() => location.replace('#/')}
        />
      );
    return <p role="alert">Không có quyền truy cập.</p>;
  }
  const exit = (
    <>
      <button
        disabled={job.busy}
        onClick={() =>
          job.run('logout', { body: {} }, () => {
            go('/');
            refresh();
          })
        }
      >
        Đăng xuất
      </button>
      <Status job={job} />
    </>
  );
  if (learn)
    return (
      <Notebook
        key={route}
        page={
          page === 'paths' &&
          ['grammar', 'typing', 'vocabulary'].includes(params.get('from') ?? '')
            ? params.get('from')!
            : page
        }
        exit={exit}
        unread={unread}
      >
        {screen()}
      </Notebook>
    );
  if (teach || admin) {
    const role = teach ? 'Giảng viên' : 'Quản trị viên';
    const active =
      page === 'comments' ? (teach ? 'questions' : 'moderate') : page;
    return (
      <div
        className={
          'desk notebook staff-desk ' + (teach ? 'teaching' : 'administer')
        }
      >
        <Rail
          active={active}
          role={role}
          exit={exit}
          unread={unread}
          subtitle={'@' + user.handle}
          links={Object.fromEntries(
            Object.entries(nav).map(([k, title]) => [
              k,
              [title, ...staffIcons[k]],
            ])
          )}
        />
        <main key={route}>{screen()}</main>
      </div>
    );
  }
  return (
    <div className="desk">
      <header className="bar">
        <a
          href="#/"
          aria-label="EStudy"
        >
          <Brand />
        </a>
        {user ? (
          <div className="bar">
            <b>{user.displayName}</b>
            {exit}{' '}
          </div>
        ) : (
          <div className="bar">
            <a href="#/login">Đăng nhập</a>
            <a
              className="primary action"
              href="#/register"
            >
              Đăng ký
            </a>
          </div>
        )}
      </header>
      <div className={Object.keys(nav).length ? 'layout' : ''}>
        {Object.keys(nav).length > 0 && (
          <nav aria-label="Điều hướng chính">
            <select
              aria-label="Chuyển màn hình"
              value={Object.hasOwn(nav, page) ? page : 'more'}
              onChange={e => go('/' + e.target.value)}
            >
              {!Object.hasOwn(nav, page) && (
                <option
                  value="more"
                  disabled
                >
                  Điều hướng
                </option>
              )}
              {Object.entries(nav).map(([k, t]) => (
                <option
                  key={k}
                  value={k}
                >
                  {t}
                </option>
              ))}
            </select>
            {Object.entries(nav).map(([key, title]) => (
              <a
                key={key}
                href={'#/' + key}
                aria-current={page === key ? 'page' : undefined}
              >
                {title}
              </a>
            ))}
          </nav>
        )}
        <main key={route}>{screen()}</main>
      </div>
      {popup}
    </div>
  );
}
