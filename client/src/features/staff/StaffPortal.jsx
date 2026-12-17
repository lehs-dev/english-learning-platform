import { useEffect } from 'react';
import { Brand } from '../../shared/ui/Brand.jsx';
import { SkillArt } from '../../shared/ui/SkillArt.jsx';
import { useRemote } from '../../shared/api/useRemote.js';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import { AccountFooter } from '../../shared/ui/AccountFooter.jsx';
import { Card } from '../../shared/ui/Card.jsx';
import { NavIcon } from '../../shared/ui/NavIcon.jsx';
import { useStaffAction } from './useStaffAction.js';
import { adminPages } from './admin/adminPages.jsx';
import { teacherPages } from './teacher/teacherPages.jsx';

function UnknownPage({ link }) {
  return (
    <Card title="Không tìm thấy mục">
      <a href={link('overview')}>Về tổng quan</a>
    </Card>
  );
}

export function StaffPortal({ account, parts, logout, onRename }) {
  const admin = account.kind === 'Admin';
  const nav = admin ? adminPages : teacherPages;
  const requestedTab = admin ? parts[0] : parts[1];
  const legacyCms = admin && requestedTab === 'cms';
  const legacyAssignments = !admin && requestedTab === 'assignments';
  const tab =
    legacyCms || legacyAssignments ? 'overview' : requestedTab || 'overview';
  const teacherOverview = !admin && tab === 'overview';
  const link = key => '#/' + (admin ? '' : 'teacher/') + key;
  const dashboard = useRemote(
    admin ? '/admin/demo' : '/teacher/demo',
    account.id
  );
  const data = dashboard.value;

  const action = useStaffAction(account.id, tab);
  const { error, notice } = action;
  const { Page = UnknownPage, title = 'EStudy' } =
    nav.find(item => item.key === tab) ?? {};
  useEffect(() => {
    if (legacyCms) location.replace('#/overview');
    if (legacyAssignments) location.replace('#/teacher/overview');
  }, [legacyCms, legacyAssignments]);

  return (
    <div className="workspace v6-workspace staff-workspace">
      <aside className="ws-nav v6-nav">
        <Brand />
        <small>{admin ? 'QUẢN TRỊ · V6.2' : 'GIẢNG VIÊN · V6.2'}</small>
        <div className="v6-nav-items">
          {nav.map(({ key, title }) => (
            <a
              key={key}
              href={link(key)}
              aria-current={key === tab ? 'page' : undefined}
              className={key === tab ? 'active' : ''}
            >
              <NavIcon id={key} />
              <span>{title}</span>
            </a>
          ))}
        </div>
        <AccountFooter
          user={account}
          role={admin ? 'Quản trị viên' : 'Giảng viên'}
          logout={logout}
        >
          {admin && <a href="/">← Website EStudy</a>}
        </AccountFooter>
      </aside>
      <main
        className={`ws-main v6-main${teacherOverview ? ' teacher-overview' : ''}`}
      >
        {teacherOverview ? (
          <header className="teacher-overview-heading">
            <div>
              <p>Chào {account.name}</p>
              <h1>Tổng quan giảng dạy</h1>
            </div>
            <SkillArt kind="Teacher" />
          </header>
        ) : (
          <header className="v6-top">
            <div>
              <small>
                {admin ? 'QUẢN TRỊ NỀN TẢNG' : 'KHÔNG GIAN GIẢNG VIÊN'}
              </small>
              <h1>{title}</h1>
            </div>
            <div className="staff-heading-meta">
              <span>Demo · UTC+7</span>
              <SkillArt kind={admin ? 'Settings' : 'Teacher'} />
            </div>
          </header>
        )}
        <LoadState remote={dashboard} />
        {error && (
          <p
            role="alert"
            className="v6-error"
          >
            {error}
          </p>
        )}
        {notice && (
          <p
            role="status"
            className="v6-notice"
          >
            {notice}
          </p>
        )}
        <Page
          {...{ tab, account, parts, data, link, action, onRename }}
          reload={dashboard.reload}
        />
      </main>
    </div>
  );
}
