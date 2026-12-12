import React, { useEffect, useRef, useState } from 'react';
import { Brand } from './Landing51';
import { academic, useRemote } from './academic';
import { courseLevels, courseSkills, courseTopics } from './course-metadata';
import { DiscussionReportQueue, TeacherDiscussionInbox } from './CourseDiscussion';
import { QuizComposer, TeacherQuestionBank } from './TeacherQuestions';
import { DraftPreview } from './app/DraftPreview';
import { QuestionAudio } from './shared/ActivityRenderer';
import { AcademicAnalytics, AcademicAudit } from './AcademicAdminReportsPanel';
import { AcademicStudyMaterials } from './AcademicStudyMaterials';
import { StudioMediaForm } from './app/StudioMediaForm';
import { TeacherProfileEditor, TeacherProfileReview } from './app/TeacherProfilesPage';
import { CountBars, dateTime, moduleName } from './academic-activity';
import { LoadState } from './academic-courses';
import {
  AccountFooter,
  Button,
  Card,
  ConfirmAction,
  FilterSelect,
  Form,
  Metrics,
  Modal,
  NavIcon,
  SearchField,
  Table,
  f
} from './v6/ui';
import './teacher-workspace.css';

const teacherNav = [
  ['overview', 'Tổng quan'],
  ['courses', 'Khóa học'],
  ['bank', 'Ngân hàng câu hỏi'],
  ['students', 'Học viên'],
  ['discussion', 'Thảo luận'],
  ['reports', 'Báo cáo'],
  ['profile', 'Hồ sơ'],
];
const adminNav = [
  ['overview', 'Tổng quan'],
  ['users', 'Người dùng'],
  ['roles', 'Vai trò & quyền'],
  ['accounts', 'Hồ sơ ứng tuyển'],
  ['review', 'Kiểm duyệt khóa'],
  ['courses', 'Khóa học'],
  ['resources', 'Học liệu tự học'],
  ['enrollments', 'Ghi danh'],
  ['results', 'Kết quả học tập'],
  ['discussion-reports', 'Báo cáo bình luận'],
  ['reports', 'Thống kê'],
  ['audit', 'Nhật ký'],
  ['profile', 'Hồ sơ'],
];
const status = value =>
  ({
    InReview: 'Chờ duyệt',
    Approved: 'Đã duyệt',
    Published: 'Đã xuất bản',
    Draft: 'Bản nháp',
    ChangesRequested: 'Yêu cầu sửa',
    Active: 'Hoạt động',
    Completed: 'Hoàn thành',
    InProgress: 'Đang học',
    Paused: 'Tạm dừng',
    Abandoned: 'Đã dừng',
    Withdrawn: 'Đã rút',
    Archived: 'Lưu trữ',
    Unlisted: 'Đã gỡ công bố',
    Hidden: 'Đã ẩn',
    Superseded: 'Đã thay thế',
    Pending: 'Chờ xét duyệt',
    Rejected: 'Từ chối',
    Learner: 'Học viên',
    Teacher: 'Giảng viên',
    Admin: 'Quản trị viên',
})[value] || value;

export function StaffPortal({ account, parts, logout, onRename }) {
  const admin = account.kind === 'Admin';
  const nav = admin ? adminNav : teacherNav;
  const requestedTab = admin ? parts[0] : parts[1];
  const legacyCms = admin && requestedTab === 'cms';
  const legacyAssignments = !admin && requestedTab === 'assignments';
  const tab = legacyCms || legacyAssignments ? 'overview' : requestedTab || 'overview';
  const teacherOverview = !admin && tab === 'overview';
  const link = key => '#/' + (admin ? '' : 'teacher/') + key;
  const dashboard = useRemote(admin ? '/admin/demo' : '/teacher/demo', account.id);
  const data = dashboard.value;
  const studio = useRemote(
    !admin && tab === 'courses' && data?.canCreateCourses ? '/studio/courses' : null,
    account.id
  );
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const pending = useRef(false);

  useEffect(() => {
    if (legacyCms) location.replace('#/overview');
    if (legacyAssignments) location.replace('#/teacher/overview');
  }, [legacyCms, legacyAssignments]);

  useEffect(() => {
    setNotice('');
    setError('');
  }, [tab]);

  async function run(path, body, after, message = 'Đã lưu thay đổi.') {
    if (pending.current) return;
    pending.current = true;
    setBusy(true);
    setError('');
    setNotice('');
    try {
      const value = await academic(path, body, account.id);
      await after?.(value);
      setNotice(message);
      return value;
    } catch (error) {
      setError(error.message);
    } finally {
      pending.current = false;
      setBusy(false);
    }
  }

  const go = key => {
    location.hash = link(key);
  };
  let panel;
  if (admin && tab === 'reports') {
    panel = <AcademicAnalytics accountId={account.id} />;
  } else if (admin && tab === 'audit') {
    panel = <AcademicAudit accountId={account.id} />;
  } else if (!admin && tab === 'reports') {
    panel = <TeacherReports accountId={account.id} />;
  } else if (teacherOverview) {
    panel = data && <TeacherOverview data={data} link={link} />;
  } else if (tab === 'overview') {
    const metrics = [
      ['Tài khoản', data?.accounts.length, () => go('users')],
      ['Phiên bản khóa', data?.courses, () => go('courses')],
      ['Đã xuất bản', data?.published],
      ['Chờ duyệt', data?.pending, () => go('review')],
      ['Lượt ghi danh', data?.enrollments, () => go('enrollments')],
      ['Phiên học', data && data.studySessions + data.courseSessions, () => go('reports')],
    ];
    panel = data &&
      <>
        <Card title="Công việc quản trị">
          <p>
            Kiểm duyệt khóa do giảng viên gửi. Mở Học liệu tự học để biên soạn nội dung học viên dùng trực
            tiếp.
          </p>
          <div className="v6-actions">
            <a className="btn dark" href={link('review')}>
              Mở hàng chờ duyệt
            </a>
            <a className="btn" href={link('resources')}>
              Soạn học liệu tự học
            </a>
            <a className="btn" href={link('users')}>
              Mở danh sách tài khoản
            </a>
          </div>
        </Card>
        <Card title="Tình hình nền tảng">
          <Metrics items={metrics} />
        </Card>
        <StaffActivity data={data} admin={admin} />
      </>;
  } else if (!admin && tab === 'courses') {
    panel =
      data &&
      (data.canCreateCourses ?
        <CourseStudio
          accountId={account.id}
          remote={studio}
          run={run}
          busy={busy}
          error={error}
          courseId={parts[2]}
          reloadDashboard={dashboard.reload}
        />
       :
        <Card title="Quyền soạn khóa">
          <p>Tài khoản hiện chưa có quyền soạn khóa học. Quản trị viên có thể cấp lại quyền.</p>
          <a className="btn" href={link('students')}>
            Xem học viên →
          </a>
        </Card>
      );
  } else if (!admin && tab === 'students') {
    panel = data && <Roster rows={data.roster} />;
  } else if (!admin && tab === 'discussion') {
    panel = <TeacherDiscussionInbox accountId={account.id} versionId={parts[2]} lessonId={parts[3]} />;
  } else if (admin && tab === 'discussion-reports') {
    panel = <DiscussionReportQueue accountId={account.id} />;
  } else if (!admin && tab === 'bank') {
    panel = <TeacherQuestionBank accountId={account.id} />;
  } else if (tab === 'profile') {
    panel = admin ?
      <Card title="Hồ sơ quản trị viên">
        <p>{account.email}</p>
        <Form
          busy={busy}
          key={account.name}
          initial={{ name: account.name }}
          fields={[{ ...f('Tên hiển thị', 'name', 'text', null, true), maxLength: 40 }]}
          onSave={values => run('/admin/demo/profile', values, () => onRename?.(values.name.trim()))}
        />
      </Card>
     :
      <>
        <Card title="Hồ sơ giảng viên">
          <p>{account.email}</p>
          <Form
            busy={busy}
            key={account.name}
            initial={{ name: account.name }}
            fields={[{ ...f('Tên hiển thị', 'name', 'text', null, true), maxLength: 40 }]}
            onSave={values => run('/teacher/demo/profile', values, () => onRename?.(values.name.trim()))}
          />
        </Card>
        <TeacherProfileEditor accountId={account.id} displayName={account.name} academic />
      </>;
  } else if (admin && (tab === 'users' || tab === 'roles')) {
    panel = data &&
      <Users
        accountId={account.id}
        canManage={data.canManageAccounts}
        canManageAdminStatus={data.canManageDemoAdminStatus}
        rows={data.accounts}
        roles={tab === 'roles'}
        reload={dashboard.reload}
        run={run}
        busy={busy}
      />;
  } else if (admin && tab === 'accounts') {
    panel = data &&
      <>
        <Applications
          rows={data.applications}
          reload={dashboard.reload}
          run={run}
          busy={busy}
          error={error}
        />
        <TeacherProfileReview accountId={account.id} academic />
      </>;
  } else if (admin && tab === 'review') {
    panel = <ReviewCourses account={account} reloadDashboard={dashboard.reload} />;
  } else if (admin && ['courses', 'enrollments'].includes(tab)) {
    panel = <AdminRecords key={tab} tab={tab} accountId={account.id} />;
  } else if (admin && tab === 'results') {
    panel = data && <AdminResults data={data} />;
  } else if (admin && tab === 'resources') {
    panel = <AcademicStudyMaterials accountId={account.id} />;
  } else
    panel =
      <Card title="Không tìm thấy mục">
        <a href={link('overview')}>Về tổng quan</a>
      </Card>;

  return <div className="workspace v6-workspace staff-workspace">
    <aside className="ws-nav v6-nav">
      <Brand />
      <small>{admin ? 'QUẢN TRỊ · V6.2' : 'GIẢNG VIÊN · V6.2'}</small>
      <div className="v6-nav-items">
        {nav.map(([key, label]) =>
          <a
            key={key}
            href={link(key)}
            aria-current={key === tab ? 'page' : undefined}
            className={key === tab ? 'active' : ''}
          >
            <NavIcon id={key} />
            <span>{label}</span>
          </a>
        )}
      </div>
      <AccountFooter user={account} role={admin ? 'Quản trị viên' : 'Giảng viên'} logout={logout}>
        {admin && <a href="/">← Website EStudy</a>}
      </AccountFooter>
    </aside>
    <main className={`ws-main v6-main${teacherOverview ? ' teacher-overview' : ''}`}>
      {teacherOverview ?
        <header className="teacher-overview-heading">
          <p>Chào {account.name}</p>
          <h1>Tổng quan giảng dạy</h1>
        </header>
       :
        <header className="v6-top">
          <div>
            <small>{admin ? 'QUẢN TRỊ NỀN TẢNG' : 'KHÔNG GIAN GIẢNG VIÊN'}</small>
            <h1>{nav.find(([key]) => key === tab)?.[1] || 'EStudy'}</h1>
          </div>
          <span>Demo · UTC+7</span>
        </header>
      }
      <LoadState remote={dashboard} />
      {error &&
        <p role="alert" className="v6-error">
          {error}
        </p>
      }
      {notice &&
        <p role="status" className="v6-notice">
          {notice}
        </p>
      }
      {panel}
    </main>
  </div>;
}

function TeacherOverview({ data, link }) {
  const average = data.averageScore != null ? Number(data.averageScore.toFixed(1)) + '%' : '—';
  const metrics = [
    {
      title: 'Khóa đang công bố',
      value: data.publishedCourseCount,
      detail: `${data.courseCount} phiên bản khóa`,
      path: data.canCreateCourses ? link('courses') : undefined
    },
    {
      title: 'Học viên ghi danh',
      value: data.learnerCount,
      detail: `${data.enrollmentCount} lượt ghi danh · ${data.completedCourseEnrollments} lượt hoàn thành`,
      path: link('students')
    },
    {
      title: 'Lượt hoàn thành khóa',
      value: data.completedCourseEnrollments,
      detail: 'Học viên đã hoàn thành tất cả bài',
      path: link('reports')
    },
    {
      title: 'Điểm trung bình',
      value: average,
      detail: `${data.scoredSessions} lượt học có điểm trong 30 ngày`,
      path: link('reports')
    },
  ];
  return <>
    <div className="teacher-overview-actions">
      <section className="teacher-course-flow">
        <h2>Soạn khóa học và gửi duyệt</h2>
        {data.canCreateCourses ?
          <>
            <ol>
              <li>
                <strong>Tạo bản nháp</strong>
                <span>Đặt tên và chọn trình độ.</span>
              </li>
              <li>
                <strong>Thêm bài học</strong>
                <span>Tải video, audio và tạo bài tập.</span>
              </li>
              <li>
                <strong>Gửi duyệt</strong>
                <span>Admin duyệt và xuất bản.</span>
              </li>
            </ol>
            <a href={link('courses')} className="btn dark">
              Mở trình soạn khóa <span aria-hidden="true">→</span>
            </a>
          </>
         :
          <p>Quản trị viên có thể cấp quyền soạn khóa cho tài khoản này.</p>
        }
      </section>
      <nav className="teacher-overview-shortcuts" aria-label="Công việc giảng viên">
        <a href={link('bank')}>
          <NavIcon id="bank" />
          <div>
            <strong>Ngân hàng câu hỏi</strong>
            <span>Soạn câu hỏi dùng lại trong trắc nghiệm.</span>
          </div>
          <span aria-hidden="true">→</span>
        </a>
        <a href={link('students')}>
          <NavIcon id="students" />
          <div>
            <strong>Theo dõi học viên</strong>
            <span>Xem tiến độ và điểm trắc nghiệm theo khóa.</span>
          </div>
          <span aria-hidden="true">→</span>
        </a>
      </nav>
    </div>
    <section className="teacher-overview-summary">
      <h2>Hoạt động giảng dạy</h2>
      <div className="teacher-overview-metrics">
        {metrics.map(({ title, value, detail, path }) => {
          const contents =
            <>
              <span>{title}</span>
              <strong>{value}</strong>
              <small>{detail}</small>
            </>;
          return path ?
            <a href={path} key={title}>
              {contents}
            </a>
           :
            <div key={title}>{contents}</div>;
        })}
      </div>
    </section>
    <StaffActivity data={data} admin={false} />
  </>;
}

const enrollmentSources = {
  SelfEnrollment: 'Tự ghi danh',
  DemoSeed: 'Dữ liệu mẫu',
  Unknown: 'Chưa ghi nhận nguồn'
};
const courseDateKinds = {
  Created: 'Tạo bản nháp',
  Submitted: 'Gửi duyệt lần đầu',
  Published: 'Xuất bản',
  Unknown: ''
};

function AdminRecords({ tab, accountId }) {
  const courseMode = tab === 'courses';
  const [draft, setDraft] = useState({ q: '', status: '', source: '', start: '', end: '', sort: 'latest' });
  const [filter, setFilter] = useState(draft);
  const [page, setPage] = useState(1);
  const query = new URLSearchParams({
    page: String(page),
    ...Object.fromEntries(Object.entries(filter).filter(([, value]) => value))
  });
  const remote = useRemote('/admin/demo/' + tab + '?' + query, accountId);
  const results = remote.value;
  const change = (field, value) => setDraft(current => ({ ...current, [field]: value }));
  const options = values => values.map(value => ({ value, title: status(value) }));
  const date = value => value ? dateTime.format(new Date(value)) : '—';
  return <Card
    title={courseMode ? 'Tất cả phiên bản khóa' : 'Lượt ghi danh'}
    extra={courseMode && <a href="#/review">Mở hàng chờ duyệt →</a>}
  >
    <form
      className="v6-toolbar"
      onSubmit={event => {
        event.preventDefault();
        setPage(1);
        setFilter(draft);
      }}
    >
      <label>
        Tìm theo tên hoặc mã
        <input
          type="search"
          maxLength={160}
          value={draft.q}
          onChange={event => change('q', event.target.value)}
        />
      </label>
      <FilterSelect
        title="Trạng thái"
        value={draft.status}
        onChange={value => change('status', value)}
        items={options(
          courseMode
            ? [
                'Draft',
                'InReview',
                'ChangesRequested',
                'Approved',
                'Published',
                'Hidden',
                'Archived',
                'Superseded'
              ]
            : ['Active', 'Completed', 'Withdrawn']
        )}
      />
      {!courseMode &&
        <FilterSelect
          title="Nguồn ghi danh"
          value={draft.source}
          onChange={value => change('source', value)}
          items={Object.entries(enrollmentSources).map(([value, title]) => ({ value, title }))}
        />
      }
      <label>
        Từ ngày (UTC+7)
        <input type="date" value={draft.start} onChange={event => change('start', event.target.value)} />
      </label>
      <label>
        Đến ngày (UTC+7)
        <input type="date" value={draft.end} onChange={event => change('end', event.target.value)} />
      </label>
      <label>
        Sắp xếp
        <select value={draft.sort} onChange={event => change('sort', event.target.value)}>
          <option value="latest">Mới nhất</option>
          <option value="earliest">Cũ nhất</option>
          <option value="title">Tên khóa</option>
        </select>
      </label>
      <Button primary type="submit" disabled={remote.loading}>
        Áp dụng
      </Button>
    </form>
    <LoadState remote={remote} />
    {results?.total === 0 && <p>Không tìm thấy kết quả.</p>}
    {results?.total > 0 &&
      <>
        <div className="ws-table-wrap">
          <table className="ws-table">
            <thead>
              <tr>
                {(courseMode
                  ? ['Khóa học', 'Giảng viên', 'Trình độ', 'Phiên bản', 'Trạng thái', 'Ngày hồ sơ']
                  : [
                      'Học viên',
                      'Khóa học',
                      'Giảng viên',
                      'Trạng thái',
                      'Nguồn ghi danh',
                      'Ngày ghi danh'
                    ]
                ).map(label =>
                  <th key={label} scope="col">
                    {label}
                  </th>
                )}
              </tr>
            </thead>
            <tbody>
              {results.items.map(row =>
                courseMode ?
                  <tr key={row.id}>
                    <td>
                      {row.status === 'Published' ?
                        <a href={'/#/khoa-hoc/' + row.id}>{row.title}</a>
                       :
                        row.title
                      }
                    </td>
                    <td>{row.author || '—'}</td>
                    <td>{row.level}</td>
                    <td>
                      <details>
                        <summary>v{row.number}</summary>
                        <small>{row.id}</small>
                      </details>
                    </td>
                    <td>{status(row.status)}</td>
                    <td>
                      {date(row.recordedAt)}
                      {row.recordedAt && <small>{courseDateKinds[row.dateKind]}</small>}
                    </td>
                  </tr>
                 :
                  <tr key={row.id}>
                    <td>{row.name || '—'}</td>
                    <td>{row.course}</td>
                    <td>{row.teacher || '—'}</td>
                    <td>{status(row.status)}</td>
                    <td>{enrollmentSources[row.source]}</td>
                    <td>{date(row.enrolledAt)}</td>
                  </tr>
                )
              }
            </tbody>
          </table>
        </div>
        <div className="v6-table-footer">
          <span>{results.total} mục</span>
          <div className="v6-pagination">
            <Button
              aria-label="Trang trước"
              disabled={results.page <= 1}
              onClick={() => setPage(results.page - 1)}
            >
              ‹
            </Button>
            <span>
              Trang {results.page}/{results.totalPages}
            </span>
            <Button
              aria-label="Trang sau"
              disabled={results.page >= results.totalPages}
              onClick={() => setPage(results.page + 1)}
            >
              ›
            </Button>
          </div>
        </div>
      </>
    }
  </Card>;
}

function AdminResults({ data }) {
  return <Card title="Kết quả gần đây · 30 ngày">
    <Table
      rows={data.results}
      search={row => `${row.name || ''} ${row.title}`}
      filterTitle="Học liệu"
      filterKey={row => row.module}
      filterOptions={[...new Set(data.results.map(row => row.module))].map(value => ({
        value,
        title: moduleName(value)
      }))}
      columns={[
        ['Học viên', row => row.name || '—'],
        ['Bài học', row => row.title],
        ['Học liệu', row => moduleName(row.module)],
        ['Hoàn thành', row => dateTime.format(new Date(row.completedAt))],
        ['Điểm', row => row.percent == null ? 'Tự xác nhận' : `${Number(row.percent.toFixed(1))}%`],
  ]}
    />
  </Card>;
}

function StaffActivity({ data, admin }) {
  return <>
    <div className="academic-staff-charts">
      {admin ?
        <>
          <Card title="Vai trò tài khoản">
            <CountBars items={data.accountKinds.map(row => [status(row.kind), row.count])} />
          </Card>
          <Card title="Trạng thái khóa học">
            <CountBars items={data.courseStatuses.map(row => [status(row.status), row.count])} />
          </Card>
          <Card title="Hồ sơ ứng tuyển giảng viên">
            <CountBars items={data.applicationStatuses.map(row => [status(row.status), row.count])} />
          </Card>
          <Card title="Sử dụng học liệu · 30 ngày">
            <CountBars items={data.moduleUsage.map(row => [moduleName(row.module), row.count])} />
          </Card>
        </>
       :
        <>
          <Card title="Tình trạng ghi danh">
            <CountBars items={data.enrollmentStatuses.map(row => [status(row.status), row.count])} />
          </Card>
          <Card title="Trình độ học viên">
            <CountBars items={data.levels.map(row => [row.level, row.count])} />
          </Card>
        </>
      }
    </div>
    <Card
      title="Hoạt động gần đây"
      extra={admin ? null : <small>{data.scoredSessions} phiên có điểm trong 30 ngày</small>}
    >
      {data.recentActivity.length === 0 && <p className="muted">Chưa có hoạt động trong 30 ngày qua.</p>}
      <ul className="academic-activity-list">
        {data.recentActivity.map(row =>
          <li key={row.id}>
            <div>
              <b>{row.title}</b>
              <small>
                {row.name || 'Học viên'} · {moduleName(row.module)} · {dateTime.format(new Date(row.updatedAt))}
              </small>
            </div>
            <span className="study-tag">
              {row.percent == null
                ? (row.status === 'Completed'
                  ? 'Tự xác nhận'
                  : status(row.status)) : `${Number(row.percent.toFixed(1))}%`}
            </span>
          </li>
        )}
      </ul>
    </Card>
  </>;
}

const studioStates = ['ChangesRequested', 'Draft', 'InReview', 'Approved', 'Published'];
const studioState = version => version.publicationState || version.status;
const studioStateLabel = state => state === 'Published' ? 'Đang công bố' : status(state);
const studioCourseRoute = id => '#/teacher/courses/' + id;
const studioHelp = {
  Draft: 'Thêm bài học, tải video hoặc audio và chọn bài tập từ ngân hàng trước khi gửi duyệt.',
  ChangesRequested: 'Chỉnh nội dung theo góp ý rồi gửi lại cho Admin.',
  InReview: 'Admin đang kiểm tra bài giảng, media và trắc nghiệm. Góp ý sẽ xuất hiện ở đây.',
  Approved: 'Admin đã duyệt nội dung. Khóa sẽ nhận ghi danh sau khi Admin xuất bản.',
  Published: 'Học viên có thể tìm và ghi danh vào phiên bản này trong danh mục khóa học.',
  Superseded: 'Phiên bản này giữ nội dung và kết quả của các lượt ghi danh trước đây.',
  Archived: 'Phiên bản đã dừng nhận ghi danh. Học viên đã ghi danh có thể tiếp tục học.',
  Hidden: 'Admin đã ẩn phiên bản này khỏi danh mục và tạm dừng truy cập.',
};

function CourseStudio({ accountId, remote, run, busy, error, courseId, reloadDashboard }) {
  const [form, setForm] = useState(null);
  const [confirmation, setConfirmation] = useState(null);
  const [showHistory, setShowHistory] = useState(false);
  const course = remote.value?.find(row => row.id === courseId);
  const state = course && studioState(course);
  const editable = course && ['Draft', 'ChangesRequested'].includes(course.status);
  const hasChapters = course?.sections.some(section => !section.isDefault);
  const hasLegacyExercises = course?.lessons.some(lesson =>
    lesson.blocks.some(block => block.exercise && block.schemaVersion !== 'quiz/1')
  );
  const currentRows =
    remote.value
      ?.filter(row => studioStates.includes(studioState(row)))
      .sort(
        (left, right) =>
          studioStates.indexOf(studioState(left)) - studioStates.indexOf(studioState(right)) ||
          left.title.localeCompare(right.title, 'vi') ||
          right.versionNumber - left.versionNumber
      ) ?? [];
  const historyRows =
    remote.value
      ?.filter(row => !studioStates.includes(studioState(row)))
      .sort(
        (left, right) =>
          left.title.localeCompare(right.title, 'vi') || right.versionNumber - left.versionNumber
      ) ?? [];
  const shownRows = showHistory ? historyRows : currentRows;
  const related = course
    ? currentRows.filter(row => row.courseId === course.courseId && row.id !== course.id)
    : [];
  const activeVersion = related.find(row => studioState(row) === 'Published');
  const workingVersion = related.find(row => studioState(row) !== 'Published');
  const canClone = ['Published', 'Archived'].includes(state) && !activeVersion && !workingVersion;
  const root = '/studio/courses';
  const path = root + '/' + courseId;
  const review = async () => {
    await remote.reload();
    await reloadDashboard();
  };
  const finish = async () => {
    await review();
    setForm(null);
  };
  const edit = (action, values, after = finish) =>
    run('/teacher/demo/courses/' + courseId, { action, revision: course.revision, ...values }, after);
  const select = id => {
    location.hash = studioCourseRoute(id);
  };
  const closeConfirmation = () => setConfirmation(null);
  const afterConfirmation = async () => {
    closeConfirmation();
    await finish();
  };
  const confirmRemoval = (title, message, action, values, after = afterConfirmation) =>
    setConfirmation({
      title,
      message,
      confirmLabel: title,
      danger: true,
      onConfirm: () => edit(action, values, after)
    });
  function reorder(url, items, itemId, offset) {
    const ids = items.map(item => item.id);
    const index = ids.indexOf(itemId);
    const adjacent = index + offset;
    if (index < 0 || adjacent < 0 || adjacent >= ids.length) return;
    [ids[index], ids[adjacent]] = [ids[adjacent], ids[index]];
    run(url, { revision: course.revision, ids }, finish);
  }
  const moveLesson = (lesson, offset) =>
    reorder(
      `${path}/sections/${lesson.sectionId}/lessons/reorder`,
      course.lessons.filter(row => row.sectionId === lesson.sectionId),
      lesson.id,
      offset
    );

  return <>
    <LoadState remote={remote} />
    {remote.value && !course &&
      <Card
        title="Khóa học của tôi"
        extra={
          <Button primary onClick={() => setForm({ type: 'course-new' })}>
            + Tạo khóa học
          </Button>
        }
      >
        {courseId && <p role="status">Không tìm thấy phiên bản khóa trong danh sách của bạn.</p>}
        <div className="v6-actions teacher-studio-views" role="group" aria-label="Nhóm phiên bản khóa">
          <Button
            primary={!showHistory}
            aria-pressed={!showHistory}
            onClick={() => setShowHistory(false)}
          >
            Đang quản lý
          </Button>
          <Button primary={showHistory} aria-pressed={showHistory} onClick={() => setShowHistory(true)}>
            Lịch sử phiên bản
          </Button>
        </div>
        <p className="teacher-studio-intro">
          {showHistory
            ? 'Xem lại các phiên bản đã thay thế, lưu trữ hoặc bị ẩn.'
            : 'Mở bản nháp để soạn bài, theo dõi bản gửi duyệt hoặc xem bản đang nhận ghi danh.'}
        </p>
        <Table
          key={String(showHistory)}
          rows={shownRows}
          search={row => row.title}
          filterKey={studioState}
          filterOptions={[...new Set(shownRows.map(studioState))].map(value => ({
            value,
            title: studioStateLabel(value)
          }))}
          placeholder="Tìm khóa học…"
          columns={[
            ['Khóa học', row => <a href={studioCourseRoute(row.id)}>{row.title}</a>],
            ['Trình độ', row => row.level],
            ['Phiên bản', row => 'v' + row.versionNumber],
            [
              'Trạng thái',
              row =>
                <span className="teacher-course-state" data-state={studioState(row)}>
                  {studioStateLabel(studioState(row))}
                </span>
            ],
            ['Giáo trình', row => <Button onClick={() => select(row.id)}>Mở →</Button>],
      ]}
        />
      </Card>
    }
    {course &&
      <>
        <Card
          title={course.title}
          extra={
            <a href="#/teacher/courses" className="btn">
              ← Danh sách khóa
            </a>
          }
        >
          <div className="teacher-course-context">
            <span className="teacher-course-state" data-state={state}>
              {studioStateLabel(state)}
            </span>
            <span>
              {course.level} · Phiên bản v{course.versionNumber}
            </span>
            <p>{studioHelp[state]}</p>
            {activeVersion &&
              <a href={studioCourseRoute(activeVersion.id)}>
                Mở bản đang công bố · v{activeVersion.versionNumber} →
              </a>
            }
            {workingVersion && !editable &&
              <a href={studioCourseRoute(workingVersion.id)}>
                {studioState(workingVersion) === 'Draft'
                  ? 'Mở bản nháp'
                  : 'Mở bản ' + studioStateLabel(studioState(workingVersion)).toLowerCase()}
                {' · v' + workingVersion.versionNumber} →
              </a>
            }
          </div>
          {course.summary && <p>{course.summary}</p>}
          {course.objective && <p>{course.objective}</p>}
          {course.reviewNote &&
            <p className="v6-error academic-comment-text">
              <strong>Góp ý duyệt</strong>
              {'\n' + course.reviewNote}
            </p>
          }
          {editable && hasLegacyExercises &&
            <p className="v6-notice">
              Hãy thay bài tập cũ bằng trắc nghiệm từ ngân hàng câu hỏi trước khi gửi duyệt.
            </p>
          }
          <div className="v6-actions">
            {editable &&
              <>
                <Button onClick={() => setForm({ type: 'course-edit' })}>Sửa khóa học</Button>
                <Button
                  primary
                  disabled={busy || !course.lessons.length || hasLegacyExercises}
                  onClick={() =>
                    run(path + '/submit', { revision: course.revision }, review, 'Đã gửi kiểm duyệt.')
                  }
                >
                  Gửi duyệt
                </Button>
                {course.status === 'Draft' &&
                  <Button
                    danger
                    disabled={busy}
                    onClick={() =>
                      confirmRemoval(
                        'Xóa bản nháp',
                        'Xóa bản nháp này và toàn bộ nội dung bên trong?',
                        'delete-course',
                        {},
                        async () => {
                          await afterConfirmation();
                          location.hash = '/teacher/courses';
                        }
                      )
                    }
                  >
                    Xóa bản nháp
                  </Button>
                }
              </>
            }
            {canClone &&
              <Button
                primary
                disabled={busy}
                onClick={() =>
                  run(
                    path + '/clone',
                    { revision: course.revision },
                    async value => {
                      await finish();
                      select(value.id);
                    },
                    'Đã tạo bản sửa từ khóa công bố.'
                  )
                }
              >
                Tạo bản sửa
              </Button>
            }
            {course.canArchive &&
              <Button
                disabled={busy}
                onClick={() =>
                  setConfirmation({
                    title: 'Lưu trữ khóa',
                    message: 'Học viên đã ghi danh có thể tiếp tục học. Khóa sẽ ngừng nhận ghi danh mới.',
                    confirmLabel: 'Lưu trữ',
                    onConfirm: () =>
                      run(
                        path + '/archive',
                        { revision: course.revision },
                        afterConfirmation,
                        'Đã lưu trữ khóa học.'
                      ),
      })
                }
              >
                Lưu trữ khóa
              </Button>
            }
          </div>
        </Card>
        <Card
          title="Giáo trình"
          extra={
            editable &&
              <Button primary disabled={busy} onClick={() => setForm({ type: 'lesson-new' })}>
                + Thêm bài học
              </Button>
          }
        >
          {!course.lessons.length && <p>Thêm ít nhất một bài học trước khi gửi duyệt.</p>}
          {(hasChapters || editable) &&
            <details className="teacher-course-chapters">
              <summary>Quản lý chương (tùy chọn)</summary>
              <p className="muted">
                Chương dùng để nhóm các bài học theo chủ đề. Bạn có thể thêm bài học trực tiếp vào khóa.
              </p>
              {editable &&
                <Button disabled={busy} onClick={() => setForm({ type: 'section-new' })}>
                  + Thêm chương
                </Button>
              }
              {hasChapters &&
                <div className="academic-list">
                  {course.sections.map((section, index) =>
                    <article className="academic-comment" key={section.id}>
                      <b>{section.title}</b>
                      {section.objective && <p>{section.objective}</p>}
                      {editable &&
                        <div className="v6-actions">
                          <Button
                            disabled={busy}
                            onClick={() => setForm({ type: 'section-edit', section })}
                          >
                            Sửa chương
                          </Button>
                          <Button
                            disabled={busy || index === 0}
                            onClick={() =>
                              reorder(`${path}/sections/reorder`, course.sections, section.id, -1)
                            }
                          >
                            ↑ Chuyển chương lên
                          </Button>
                          <Button
                            disabled={busy || index === course.sections.length - 1}
                            onClick={() =>
                              reorder(`${path}/sections/reorder`, course.sections, section.id, 1)
                            }
                          >
                            ↓ Chuyển chương xuống
                          </Button>
                          <Button
                            danger
                            disabled={busy || section.lessons.length > 0}
                            onClick={() =>
                              confirmRemoval(
                                'Xóa chương',
                                'Xóa chương trống này khỏi bản nháp?',
                                'delete-section',
                                { sectionId: section.id }
                              )
                            }
                          >
                            Xóa chương
                          </Button>
                        </div>
                      }
                    </article>
                  )}
                </div>
              }
            </details>
          }
          <div className="teacher-lesson-list">
            {course.lessons.map((lesson, index) => {
              const quiz = lesson.blocks.find(block => block.schemaVersion === 'quiz/1');
              return <article key={lesson.id} className="teacher-lesson-card">
                <header>
                  <h3>
                    Bài {index + 1} · {lesson.title}
                  </h3>
                  {hasChapters &&
                    <small>
                      {course.sections.find(section => section.id === lesson.sectionId)?.title}
                    </small>
                  }
                </header>
                {editable &&
                  <div className="v6-actions teacher-lesson-actions">
                    <Button disabled={busy} onClick={() => setForm({ type: 'text-new', lesson })}>
                      Thêm bài giảng
                    </Button>
                    <Button
                      disabled={busy}
                      onClick={() => setForm({ type: 'media', kind: 'video', lesson })}
                    >
                      Tải video lên
                    </Button>
                    <Button
                      disabled={busy}
                      onClick={() => setForm({ type: 'media', kind: 'audio', lesson })}
                    >
                      Tải audio lên
                    </Button>
                    <Button
                      primary
                      disabled={busy}
                      onClick={() =>
                        setForm(
                          quiz
                            ? { type: 'quiz-edit', lesson, block: quiz, revision: course.revision }
                            : { type: 'quiz-new', lesson }
                        )
                      }
                    >
                      {quiz ? 'Sửa bài tập' : 'Tạo bài tập'}
                    </Button>
                    <Button disabled={busy} onClick={() => setForm({ type: 'preview', lesson })}>
                      Xem trước
                    </Button>
                  </div>
                }
                <details>
                  <summary>Nội dung bài học</summary>
                  {editable &&
                    <div className="v6-actions">
                      <Button disabled={busy} onClick={() => setForm({ type: 'lesson-edit', lesson })}>
                        Sửa bài học
                      </Button>
                      {course.sections.length > 1 &&
                        <Button
                          disabled={busy}
                          onClick={() => setForm({ type: 'lesson-move', lesson })}
                        >
                          Chuyển sang chương khác
                        </Button>
                      }
                      <Button
                        disabled={busy || course.lessons[index - 1]?.sectionId !== lesson.sectionId}
                        onClick={() => moveLesson(lesson, -1)}
                      >
                        ↑ Chuyển lên
                      </Button>
                      <Button
                        disabled={busy || course.lessons[index + 1]?.sectionId !== lesson.sectionId}
                        onClick={() => moveLesson(lesson, 1)}
                      >
                        ↓ Chuyển xuống
                      </Button>
                      <Button
                        danger
                        disabled={busy}
                        onClick={() =>
                          confirmRemoval(
                            'Xóa bài học',
                            'Xóa bài học này và các bài tập bên trong?',
                            'delete-lesson',
                            { lessonId: lesson.id }
                          )
                        }
                      >
                        Xóa bài học
                      </Button>
                    </div>
                  }
                  {lesson.blocks.map((block, blockIndex) =>
                    <div key={block.id} className="line">
                      <div>
                        <b>{block.payload.text ?? block.payload.prompt}</b>
                        <small>
                          {block.payload.hasVideo
                            ? (block.payload.mediaKind === 'audio'
                              ? 'Âm thanh'
                              : 'Video') : block.payload.questions
                              ? `${block.payload.questions.length} câu trắc nghiệm`
                              : block.exercise
                                ? 'Bài tập cũ'
                                : 'Bài giảng'}
                        </small>
                      </div>
                      {editable &&
                        <div className="v6-actions">
                          <Button
                            disabled={busy || blockIndex === 0}
                            onClick={() =>
                              reorder(
                                `${path}/lessons/${lesson.id}/blocks/reorder`,
                                lesson.blocks,
                                block.id,
                                -1
                              )
                            }
                          >
                            ↑ Lên
                          </Button>
                          <Button
                            disabled={busy || blockIndex === lesson.blocks.length - 1}
                            onClick={() =>
                              reorder(
                                `${path}/lessons/${lesson.id}/blocks/reorder`,
                                lesson.blocks,
                                block.id,
                                1
                              )
                            }
                          >
                            ↓ Xuống
                          </Button>
                          {block.type === 'Instruction' &&
                            <>
                              <Button
                                disabled={busy}
                                onClick={() => setForm({ type: 'text-edit', lesson, block })}
                              >
                                {block.payload.hasVideo ? 'Đổi tên học liệu' : 'Sửa bài giảng'}
                              </Button>
                              {block.payload.hasVideo &&
                                <>
                                  <Button
                                    disabled={busy}
                                    onClick={() =>
                                      setForm({ type: 'media', kind: 'video', lesson, block })
                                    }
                                  >
                                    Thay bằng video
                                  </Button>
                                  <Button
                                    disabled={busy}
                                    onClick={() =>
                                      setForm({ type: 'media', kind: 'audio', lesson, block })
                                    }
                                  >
                                    Thay bằng audio
                                  </Button>
                                  <Button
                                    disabled={busy}
                                    onClick={() =>
                                      run(
                                        `${path}/video/${block.id}/detach`,
                                        { expectedAccountId: accountId, revision: course.revision },
                                        finish
                                      )
                                    }
                                  >
                                    Gỡ tệp media
                                  </Button>
                                </>
                              }
                            </>
                          }
                          <Button
                            danger
                            disabled={busy}
                            onClick={() =>
                              confirmRemoval(
                                'Xóa nội dung',
                                'Xóa nội dung này khỏi bản nháp?',
                                block.type === 'Instruction' ? 'delete-instruction' : 'delete-exercise',
                                { lessonId: lesson.id, blockId: block.id }
                              )
                            }
                          >
                            Xóa nội dung
                          </Button>
                        </div>
                      }
                    </div>
                  )}
                </details>
              </article>;
            })}
          </div>
        </Card>
      </>
    }
    {form &&
      <Modal
        title={
          {
            'course-new': 'Tạo khóa học',
            'course-edit': 'Sửa khóa học',
            'lesson-new': 'Thêm bài học',
            'lesson-edit': 'Sửa bài học',
            'quiz-new': 'Tạo bài tập',
            'quiz-edit': 'Sửa bài tập',
            'text-new': 'Thêm bài giảng',
            'text-edit': form.block?.payload.hasVideo ? 'Đổi tên học liệu' : 'Sửa bài giảng',
            preview: 'Xem trước bài học',
            media: form.kind === 'audio' ? 'Tải audio lên' : 'Tải video lên',
            'section-new': 'Thêm chương',
            'section-edit': 'Sửa chương',
            'lesson-move': 'Chuyển bài giữa các chương',
  }[form.type]
        }
        close={() => {
          if (!busy) setForm(null);
        }}
      >
        {error &&
          <p role="alert" className="v6-error">
            {error}
          </p>
        }
        {form.type === 'media' ?
          <StudioMediaForm
            accountId={accountId}
            versionId={course.id}
            revision={course.revision}
            blockId={form.block?.id}
            lessonId={form.block ? undefined : form.lesson.id}
            kind={form.kind}
            replace={Boolean(form.block?.payload.hasVideo)}
            busy={busy}
            onAttach={(url, values) => run(url, values, finish, 'Đã gắn học liệu vào bài học.')}
            showAvailability
          />
         : form.type === 'preview' ?
          <DraftPreview
            target={{ courseId, lessonId: form.lesson.id, revision: course.revision }}
            onClose={() => setForm(null)}
            onUnauthorized={() => setForm(null)}
          />
         : form.type.startsWith('quiz-') ?
          <QuizComposer
            accountId={accountId}
            busy={busy}
            currentQuiz={form.block?.payload}
            defaultTitle={form.lesson.title}
            onSave={values =>
              run(
                `/teacher/demo/courses/${courseId}/lessons/${form.lesson.id}/quiz${form.block ? '/' + form.block.id : ''}`,
                { ...values, revision: form.revision ?? course.revision },
                finish
              )
            }
          />
         : form.type.startsWith('text-') ?
          <Form
            busy={busy}
            initial={
              form.block && {
                text: form.block.payload.text,
      }
            }
            fields={
              form.block?.payload.hasVideo
                ? [{ ...f('Tên học liệu', 'text', 'text', null, true), maxLength: 160 }]
                : [{ ...f('Nội dung bài giảng', 'text', 'textarea', null, true), maxLength: 4000 }]
            }
            onSave={values =>
              form.block
                ? edit('edit-instruction', {
                    prompt: values.text,
                    requiresAcknowledgment: form.block.requiresAcknowledgment,
                    lessonId: form.lesson.id,
                    blockId: form.block.id
                  })
                : run(
                    `${path}/lessons/${form.lesson.id}/instruction-blocks`,
                    { ...values, revision: course.revision },
                    finish
                  )
            }
          />
         : form.type.startsWith('section-') ?
          <Form
            busy={busy}
            initial={form.section ?? {}}
            fields={[
              { ...f('Tên chương', 'title', 'text', null, true), maxLength: 160 },
              { ...f('Mục tiêu', 'objective', 'textarea'), maxLength: 1000 }
            ]}
            onSave={values =>
              run(
                path + '/sections' + (form.section ? '/' + form.section.id + '/rename' : ''),
                { ...values, revision: course.revision },
                finish
              )
            }
          />
         : form.type === 'lesson-move' ?
          <Form
            busy={busy}
            fields={[
              f(
                'Chương mới',
                'sectionId',
                'select',
                course.sections
                  .filter(section => section.id !== form.lesson.sectionId)
                  .map(section => ({ value: section.id, title: section.title })),
                true
              )
            ]}
            onSave={values =>
              run(
                `${path}/lessons/${form.lesson.id}/move`,
                { ...values, revision: course.revision },
                finish
              )
            }
          />
         : form.type.startsWith('course') ?
          <TeacherCourseForm
            busy={busy}
            key={form.type}
            course={form.type === 'course-edit' ? course : null}
            onCancel={() => setForm(null)}
            onSave={values =>
              form.type === 'course-new'
                ? run(
                    root,
                    values,
                    async value => {
                      await finish();
                      select(value.id);
                    },
                    'Đã tạo bản nháp. Bạn có thể thêm bài học ngay.'
                  )
                : edit('edit-course', values)
            }
          />
         :
          <Form
            busy={busy}
            key={form.type}
            initial={
              form.lesson && {
                title: form.lesson.title,
                instruction: form.lesson.blocks.find(block => block.type === 'Instruction')?.payload.text,
      }
            }
            fields={[
              { ...f('Tên bài học', 'title', 'text', null, true), maxLength: 160 },
              { ...f('Hướng dẫn', 'instruction', 'textarea', null, true), maxLength: 4000 },
              ...(!form.lesson && hasChapters
                ? [
                    f(
                      'Chương (tùy chọn)',
                      'sectionId',
                      'select',
                      course.sections.map(section => ({ value: section.id, title: section.title }))
                    )
                  ]
                : [])
            ]}
            onSave={values =>
              run(
                path + '/lessons' + (form.lesson ? '/' + form.lesson.id + '/edit' : ''),
                { ...values, sectionId: values.sectionId || null, revision: course.revision },
                finish
              )
            }
          />
        }
      </Modal>
    }
    {confirmation && <ConfirmAction {...confirmation} close={closeConfirmation} {...{ busy, error }} />}
  </>;
}

function TeacherCourseForm({ course, busy, onCancel, onSave }) {
  const [values, setValues] = useState(() => ({
    title: course?.title ?? '',
    level: course?.level ?? 'A1',
    summary: course?.summary ?? '',
    objective: course?.objective ?? '',
    topics: course?.topics?.map(topic => topic.slug) ?? [],
  }));
  const maxTopics = 3;
  const tagGroups = [
    ['Kỹ năng', courseSkills],
    ['Chủ đề', courseTopics]
  ];
  const set = (key, value) => setValues(previous => ({ ...previous, [key]: value }));

  function toggleTag(value) {
    setValues(previous => {
      const topics = previous.topics;
      if (topics.includes(value)) return { ...previous, topics: topics.filter(topic => topic !== value) };
      return topics.length < maxTopics ? { ...previous, topics: [...topics, value] } : previous;
    });
  }

  return <form
    className="teacher-course-form"
    aria-busy={busy}
    onSubmit={event => {
      event.preventDefault();
      if (!busy && values.title.trim()) onSave(values);
    }}
  >
    {!course && <p>Sau khi lưu bản nháp, bạn có thể thêm bài học và gửi khóa cho Admin duyệt.</p>}
    <div className="teacher-course-fields">
      <label>
        Tên khóa học
        <input
          required
          maxLength={160}
          disabled={busy}
          value={values.title}
          placeholder="Ví dụ Giao tiếp tiếng Anh khi đi du lịch"
          onChange={event => set('title', event.target.value)}
        />
      </label>
      <label>
        Trình độ
        <select
          aria-label="Trình độ"
          required
          disabled={busy}
          value={values.level}
          onChange={event => set('level', event.target.value)}
        >
          {courseLevels.map(level =>
            <option key={level}>{level}</option>
          )}
        </select>
      </label>
      <label className="teacher-course-wide">
        Tóm tắt
        <textarea
          rows={2}
          maxLength={2000}
          disabled={busy}
          value={values.summary}
          placeholder="Giới thiệu ngắn nội dung và đối tượng học."
          onChange={event => set('summary', event.target.value)}
        />
      </label>
      <label className="teacher-course-wide">
        Mục tiêu học tập
        <textarea
          rows={2}
          maxLength={1000}
          disabled={busy}
          value={values.objective}
          placeholder="Học viên có thể làm được gì sau khóa học?"
          onChange={event => set('objective', event.target.value)}
        />
      </label>
    </div>
    <div className="teacher-course-tags">
      <div className="teacher-course-tags-heading">
        <strong>Nhãn tìm kiếm</strong>
        <span aria-live="polite">
          Đã chọn {values.topics.length}/{maxTopics}
        </span>
      </div>
      {tagGroups.map(([label, tags]) =>
        <fieldset key={label} disabled={busy}>
          <legend>{label}</legend>
          <div>
            {tags.map(tag => {
              const checked = values.topics.includes(tag.value);
              return <label key={tag.value}>
                <input
                  type="checkbox"
                  checked={checked}
                  disabled={!checked && values.topics.length >= maxTopics}
                  onChange={() => toggleTag(tag.value)}
                />
                {tag.title}
              </label>;
            })}
          </div>
        </fieldset>
      )}
    </div>
    <div className="teacher-course-form-actions">
      <Button onClick={onCancel} disabled={busy}>
        Hủy
      </Button>
      <Button primary type="submit" disabled={busy || !values.title.trim()}>
        {busy ? 'Đang lưu…' : course ? 'Lưu thay đổi' : 'Tạo bản nháp'}
      </Button>
    </div>
  </form>;
}

function Roster({ rows }) {
  const [course, setCourse] = useState('');
  const grouped = new Map();
  const courses = new Map();
  for (const row of rows) {
    courses.set(row.versionId, row.courseTitle);
    if (course && row.versionId !== course) continue;
    if (!grouped.has(row.learnerId))
      grouped.set(row.learnerId, { id: row.learnerId, name: row.name, courses: [] });
    grouped.get(row.learnerId).courses.push(row);
  }
  const displayed = [...grouped.values()];
  const time = value => value ? dateTime.format(new Date(value)) : '—';
  return <Card
    title="Danh sách học viên"
    extra={
      <small>
        {new Set(rows.map(row => row.learnerId)).size} học viên · {rows.length} lượt ghi danh
      </small>
    }
  >
    <FilterSelect
      title="Khóa học"
      value={course}
      onChange={setCourse}
      items={[...courses].map(([value, title]) => ({ value, title }))}
    />
    <Table
      key={course}
      rows={displayed}
      search={student => `${student.name} ${student.courses.map(row => row.courseTitle).join(' ')}`}
      filterTitle="Tiến độ"
      filterKey={student => student.courses.every(row => row.completedAt) ? 'completed' : 'incomplete'}
      filterOptions={[
        { value: 'completed', title: 'Hoàn thành' },
        { value: 'incomplete', title: 'Chưa hoàn thành' }
      ]}
      columns={[
        ['Học viên', student => student.name || 'Học viên'],
        [
          'Ghi danh',
          student =>
            <details>
              <summary>{student.courses.length} lượt ghi danh</summary>
              <ul>
                {student.courses.map(row =>
                  <li key={row.id}>
                    <strong>{row.courseTitle}</strong>
                    <p>
                      {row.completedLessons}/{row.totalLessons} bài · {row.completedAt ? 'Hoàn thành' : 'Chưa hoàn thành'}
                    </p>
                    <small>
                      Ghi danh {time(row.enrolledAt)} · Hoàn thành {time(row.completedAt)} · Hoạt động gần
                      nhất {time(row.lastActivity)}
                    </small>
                    {row.bestQuizPercent != null &&
                      <p>Điểm Quiz cao nhất {Number(row.bestQuizPercent.toFixed(1))}%</p>
                    }
                  </li>
                )}
              </ul>
            </details>
        ],
    ]}
    />
  </Card>;
}

function TeacherReports({ accountId }) {
  const [filter, setFilter] = useState({});
  const [draft, setDraft] = useState({});
  const query = new URLSearchParams(Object.entries(filter).filter(([, value]) => value));
  const report = useRemote('/teacher/demo/report?' + query, accountId);
  const [previous, setPrevious] = useState(null);
  React.useEffect(() => {
    if (report.value) setPrevious(report.value);
  }, [report.value]);
  const options = report.value ?? previous;
  const courses = new Map(options?.courses.map(course => [course.id, course]));
  function update(field, value) {
    setDraft(current => ({
      ...current,
      [field]: value,
      ...(field === 'courseVersionId' ? { lessonId: '' } : {}),
      ...(field === 'courseStatus' ? { courseVersionId: '', lessonId: '' } : {})
    }));
  }
  const percent = (completed, total) => total ? `${Math.round(completed * 100 / total)}%` : '—';
  return <>
    <Card title="Báo cáo giảng dạy">
      {options &&
        <form
          className="v6-toolbar"
          onSubmit={event => {
            event.preventDefault();
            setFilter(draft);
          }}
        >
          <label>
            Từ ngày
            <input
              type="date"
              value={draft.start ?? options.first}
              onChange={event => update('start', event.target.value)}
            />
          </label>
          <label>
            Đến ngày
            <input
              type="date"
              value={draft.end ?? options.last}
              onChange={event => update('end', event.target.value)}
            />
          </label>
          <FilterSelect
            title="Trạng thái khóa"
            value={draft.courseStatus ?? ''}
            onChange={value => update('courseStatus', value)}
            items={[...new Set(options.courses.map(course => course.status))].map(value => ({
              value,
              title: status(value)
            }))}
          />
          <FilterSelect
            title="Phiên bản khóa"
            value={draft.courseVersionId ?? ''}
            onChange={value => update('courseVersionId', value)}
            items={options.courses
              .filter(course => !draft.courseStatus || course.status === draft.courseStatus)
              .map(course => ({ value: course.id, title: `${course.title} · v${course.number}` }))}
          />
          <FilterSelect
            title="Bài học"
            value={draft.lessonId ?? ''}
            onChange={value => update('lessonId', value)}
            items={options.lessons
              .filter(
                lesson =>
                  (!draft.courseVersionId || lesson.versionId === draft.courseVersionId) &&
                  (!draft.courseStatus || courses.get(lesson.versionId)?.status === draft.courseStatus)
              )
              .map(lesson => ({ value: lesson.id, title: lesson.title }))}
          />
          <Button primary type="submit" disabled={report.loading}>
            Áp dụng
          </Button>
        </form>
      }
      <LoadState remote={report} />
      {report.value &&
        <Metrics
          items={[
            ['Phiên bản khóa trong phạm vi', report.value.courseRows.length],
            ['Học viên ghi danh trong kỳ', report.value.learners],
            ['Lượt ghi danh trong kỳ', report.value.enrollments],
            ['Câu hỏi chưa phản hồi', report.value.rows.reduce((total, row) => total + row.unanswered, 0)],
    ]}
        />
      }
    </Card>
    {report.value &&
      <Card title="Hoàn thành theo khóa">
        <Table
          rows={report.value.courseRows}
          search={row => row.title}
          columns={[
            [
              'Phiên bản khóa',
              row =>
                <a href={`#/teacher/courses/${row.id}`}>
                  {row.title} · v{row.number}
                </a>
            ],
            ['Kiểm duyệt', row => status(row.status)],
            ['Lượt ghi danh đến cuối kỳ', row => row.enrollments],
            ['Hoàn thành trong kỳ', row => row.completed],
            ['Tỷ lệ', row => percent(row.completed, row.enrollments)],
    ]}
        />
      </Card>
    }
    {report.value &&
      <Card title="Tiến độ theo bài học">
        <Table
          rows={report.value.rows}
          search={row => row.title}
          columns={[
            [
              'Bài học',
              row =>
                <>
                  <b>{row.title}</b>
                  <small>{courses.get(row.versionId)?.title}</small>
                </>
            ],
            ['Kiểm duyệt', row => status(courses.get(row.versionId)?.status)],
            ['Lượt ghi danh đã hoàn thành', row => row.completed],
            ['Tỷ lệ hoàn thành', row => percent(row.completed, row.enrollments)],
            ['Lượt nộp Quiz', row => row.quizAttempts],
            [
              'Điểm Quiz trung bình',
              row => row.averageQuiz == null ? '—' : `${Number(row.averageQuiz.toFixed(1))}%`
            ],
            [
              'Bình luận chờ phản hồi',
              row =>
                row.unanswered ?
                  <a href={`#/teacher/discussion/${row.versionId}/${row.id}`}>{row.unanswered}</a>
                 :
                  0
            ],
    ]}
        />
      </Card>
    }
  </>;
}

function Users({ accountId, canManage, canManageAdminStatus, rows, reload, run, roles, busy }) {
  const [dialog, setDialog] = useState(null);
  const [createdDay, setCreatedDay] = useState('');
  const people = rows.filter(
    row =>
      (!roles || row.kind !== 'Learner') &&
      (!createdDay ||
        row.createdAt &&
          new Date(Date.parse(row.createdAt) + 7 * 3600000).toISOString().slice(0, 10) === createdDay));
  const kinds = ['Learner', 'Teacher', 'Admin'].map(value => ({ value, title: status(value) }));
  const accountStates = [
    { value: 'Active', title: 'Hoạt động' },
    { value: 'Locked', title: 'Khóa đăng nhập' },
    { value: 'Disabled', title: 'Vô hiệu hóa' },
    { value: 'PendingActivation', title: 'Chờ kích hoạt' },
  ];
  const accountState = row =>
    row.isSuspended
      ? 'Disabled'
      : row.activationState !== 'Active'
        ? row.activationState
        : row.isLocked
          ? 'Locked'
          : 'Active';
  const close = () => {
    if (!busy) setDialog(null);
  };
  const done = async () => {
    setDialog(null);
    await reload();
  };
  const learners = rows
    .filter(row => row.kind === 'Learner' && accountState(row) === 'Active' && !row.teacherLinkUnavailable)
    .map(row => ({ value: row.id, title: `${row.name} · ${row.email}` }));
  return <Card
    title={roles ? 'Vai trò tài khoản' : 'Tài khoản demo'}
    extra={
      !roles &&
      canManage &&
        <Button primary disabled={busy} onClick={() => setDialog({ type: 'new' })}>
          Tạo tài khoản
        </Button>
    }
  >
    <div className="v6-toolbar">
      <label>
        Ngày tạo (UTC+7)
        <input type="date" value={createdDay} onChange={event => setCreatedDay(event.target.value)} />
      </label>
    </div>
    <Table
      rows={people}
      search={row => `${row.name} ${row.email}`}
      filterKey={row => row.kind}
      filterTitle="Vai trò"
      filterOptions={['Learner', 'Teacher', 'Admin'].map(value => ({ value, title: status(value) }))}
      filters={[{ id: 'state', title: 'Trạng thái tài khoản', key: accountState, items: accountStates }]}
      columns={[
        [
          'Người dùng',
          row =>
            <div className="academic-user-cell">
              <b>{row.name}</b>
              <small>{row.email}</small>
            </div>
        ],
        ['Vai trò', row => status(row.kind)],
        ['Ngày tạo', row => row.createdAt ? dateTime.format(new Date(row.createdAt)) : '—'],
        [
          'Trạng thái',
          row =>
            <span className={'v6-status v6-' + accountState(row)}>
              {accountStates.find(option => option.value === accountState(row))?.title}
            </span>
        ],
        ...(roles
          ? [
              [
                'Quyền soạn khóa',
                row => row.kind === 'Teacher' ? (row.canCreateCourses ? 'Đã cấp' : 'Chưa cấp') : '—'
              ]
            ]
          : []),
        [
          'Thao tác',
          row =>
            canManage &&
            (roles ?
              row.kind === 'Teacher' &&
                <Button
                  disabled={busy || row.isSuspended || row.activationState !== 'Active'}
                  onClick={() =>
                    run(
                      '/admin/demo/users/' + row.id + '/role',
                      { revision: row.revision, canCreateCourses: !row.canCreateCourses },
                      reload,
                      (row.canCreateCourses ? 'Đã thu' : 'Đã cấp') +
                        ' quyền soạn khóa. Giáo viên cần đăng nhập lại.'
                    )
                  }
                >
                  {row.canCreateCourses ? 'Thu quyền soạn khóa' : 'Cấp quyền soạn khóa'}
                </Button>
             :
              <div className="v6-actions">
                {row.id !== accountId && (row.kind !== 'Admin' || canManageAdminStatus) &&
                  <Button
                    disabled={busy}
                    danger={!row.isSuspended}
                    onClick={() =>
                      setDialog({
                        type: 'suspension',
                        row,
                        title: row.isSuspended ? 'Kích hoạt lại tài khoản' : 'Vô hiệu hóa tài khoản',
        })
                    }
                  >
                    {row.isSuspended ? 'Kích hoạt lại' : 'Vô hiệu hóa'}
                  </Button>
                }
                {row.id !== accountId &&
                  !row.isSuspended &&
                  (row.isLocked || row.accessFailedCount > 0) &&
                    <Button
                      disabled={busy}
                      onClick={() =>
                        setDialog({
                          type: 'unlock',
                          row,
                          title: row.isLocked ? 'Mở khóa đăng nhập' : 'Đặt lại số lần đăng nhập lỗi'
                        })
                      }
                    >
                      {row.isLocked ? 'Mở khóa đăng nhập' : 'Đặt lại số lần đăng nhập lỗi'}
                    </Button>
                  }
                {row.kind === 'Teacher' && accountState(row) === 'PendingActivation' &&
                  <Button
                    disabled={busy}
                    onClick={() =>
                      setDialog({
                        type: 'teacher-activation',
                        row,
                        title: 'Cấp lại yêu cầu kích hoạt',
                        requestId: crypto.randomUUID(),
        })
                    }
                  >
                    Cấp lại kích hoạt
                  </Button>
                }
              </div>
            )
        ],
  ]}
    />
    {dialog?.type === 'new' &&
      <Modal title="Tạo tài khoản demo" close={close}>
        <Form
          busy={busy}
          onCancel={close}
          submit="Tạo tài khoản"
          fields={values => [
            f('Vai trò', 'kind', 'select', kinds, true),
            { ...f('Tên hiển thị', 'name', 'text', null, true), maxLength: 40 },
            { ...f('Email @estudy.test', 'email', 'email', null, true), maxLength: 254 },
            ...(values.kind === 'Teacher'
              ? [f('Học viên liên kết', 'linkedLearnerId', 'select', learners, true)]
              : []),
            { ...f('Mật khẩu', 'password', 'password', null, true), maxLength: 128 },
            { ...f('Xác nhận mật khẩu', 'confirmPassword', 'password', null, true), maxLength: 128 },
    ]}
          onSave={values =>
            run(
              '/admin/demo/users',
              {
                ...values,
                expectedAccountId: accountId,
                linkedLearnerId: values.kind === 'Teacher' ? values.linkedLearnerId : null
              },
              done,
              'Đã tạo tài khoản demo.'
            )
          }
        />
      </Modal>
    }
    {dialog?.row &&
      <Modal title={dialog.title} close={close}>
        <p>
          {dialog.row.name} · {dialog.row.email}
        </p>
        <Form
          busy={busy}
          onCancel={close}
          submit="Xác nhận"
          fields={[{ ...f('Lý do', 'reason', 'textarea', null, true), maxLength: 1000 },
    ]}
          onSave={values =>
            run(
              `/admin/demo/users/${dialog.row.id}/${dialog.type}`,
              {
                expectedAccountId: accountId,
                revision: dialog.row.revision,
                reason: values.reason,
                ...(dialog.type === 'suspension' ? { suspend: !dialog.row.isSuspended } : {}),
                ...(dialog.type === 'teacher-activation'
                  ? { requestId: dialog.requestId, expectedRevision: dialog.row.revision }
                  : {}),
    },
              done
            )
          }
        />
      </Modal>
    }
  </Card>;
}

function Applications({ rows, reload, run, busy, error }) {
  const [rejecting, setRejecting] = useState(null);
  const [reason, setReason] = useState('');
  return <Card title="Hồ sơ ứng tuyển giảng viên">
    <div className="academic-list">
      {rows.map(row =>
        <details key={row.id}>
          <summary>
            {row.name} · {status(row.status)}
          </summary>
          <p>{row.bio}</p>
          <p>{row.teachingExperience}</p>
          <p>{row.motivation}</p>
          <p>{row.qualificationSummary}</p>
          {row.decisionReason && <p>{row.decisionReason}</p>}
          {row.needsProvisioning &&
            <p>Hồ sơ đã duyệt. Hãy cấp tài khoản để ứng viên có thể kích hoạt.</p>
          }
          {(row.status === 'Pending' || row.needsProvisioning) &&
            <div className="v6-actions">
              <Button
                primary
                disabled={busy}
                onClick={() =>
                  run(
                    '/admin/demo/applications/' + row.id,
                    { revision: row.revision, approve: true },
                    reload,
                    'Đã cấp tài khoản giảng viên. Ứng viên có thể kích hoạt trong hồ sơ học viên.'
                  )
                }
              >
                {row.needsProvisioning ? 'Cấp tài khoản' : 'Duyệt hồ sơ'}
              </Button>
              {row.status === 'Pending' &&
                <Button
                  danger
                  disabled={busy}
                  onClick={() => {
                    setRejecting(row);
                    setReason('');
                  }}
                >
                  Từ chối
                </Button>
              }
            </div>
          }
        </details>
      )}
    </div>
    {!rows.length && <p>Chưa có hồ sơ.</p>}
    {rejecting &&
      <Modal
        title="Từ chối hồ sơ ứng tuyển"
        close={() => {
          if (!busy) setRejecting(null);
        }}
      >
        <p>
          Ứng viên <strong>{rejecting.name}</strong>
        </p>
        <form
          className="academic-form"
          onSubmit={event => {
            event.preventDefault();
            if (!reason.trim() || busy) return;
            run(
              '/admin/demo/applications/' + rejecting.id,
              { revision: rejecting.revision, approve: false, reason: reason.trim() },
              async () => {
                setRejecting(null);
                await reload();
              },
              'Đã lưu lý do từ chối hồ sơ.'
            );
          }}
        >
          <label>
            Lý do từ chối
            <textarea
              autoFocus
              required
              rows={4}
              maxLength={1000}
              value={reason}
              disabled={busy}
              onChange={event => setReason(event.target.value)}
            />
          </label>
          {error &&
            <p role="alert" className="v6-error">
              {error}
            </p>
          }
          <div className="v6-actions">
            <Button type="submit" danger disabled={busy || !reason.trim()}>
              Xác nhận từ chối
            </Button>
            <Button disabled={busy} onClick={() => setRejecting(null)}>
              Hủy
            </Button>
          </div>
        </form>
      </Modal>
    }
  </Card>;
}

function ReviewCourses({ account, reloadDashboard }) {
  const reviewStatuses = {
    InReview: 'Chờ duyệt',
    Approved: 'Đã duyệt · Chờ xuất bản',
    ChangesRequested: 'Yêu cầu sửa'
  };
  const [queuePage, setQueuePage] = useState(1);
  const [queueStatus, setQueueStatus] = useState('');
  const [queueSearch, setQueueSearch] = useState('');
  const queueQuery = new URLSearchParams({ page: String(queuePage), pageSize: '20', q: queueSearch });
  if (queueStatus) queueQuery.set('status', queueStatus);
  const queue = useRemote('/admin/courses/queue?' + queueQuery, account.id);
  const moderators = useRemote('/admin/demo/discussion-reports/moderators', account.id);
  const [publishedPage, setPublishedPage] = useState(1);
  const [publishedSearch, setPublishedSearch] = useState('');
  const publishedTerm = publishedSearch.trim();
  const publishedQuery = new URLSearchParams({ page: String(publishedPage) });
  if (publishedTerm) publishedQuery.set('q', publishedTerm);
  const published = useRemote('/admin/courses/published?' + publishedQuery, account.id);
  const [selected, setSelected] = useState(null);
  const [returnNote, setReturnNote] = useState(null);
  const [decisionError, setDecisionError] = useState('');
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [busy, setBusy] = useState(false);
  const [takedown, setTakedown] = useState(null);
  const [takedownError, setTakedownError] = useState('');
  const [takedownNotice, setTakedownNotice] = useState('');
  const [assignment, setAssignment] = useState(null);
  const decisionPending = useRef(false);
  const base = selected && '/admin/courses/' + selected.courseVersionId;
  const details = useRemote(
    base &&
      base +
        '/review-detail?' +
        new URLSearchParams({
          revision: selected.revision,
          ...(selected.reviewRequestId ? { requestId: selected.reviewRequestId } : {}),
  }),
    account.id
  );
  const assignedElsewhere = selected?.assignedReviewerId && selected.assignedReviewerId !== account.id;

  function openReview(row) {
    setReturnNote(null);
    setDecisionError('');
    setSelected(row);
  }

  async function decide(action) {
    const note = returnNote?.trim();
    if (
      decisionPending.current ||
      busy ||
      !details.value ||
      action === 'return' && (!note || note.length > 2000))
      return;
    decisionPending.current = true;
    setBusy(true);
    setDecisionError('');
    setNotice('');
    try {
      const payload = { revision: selected.revision, reviewRequestId: selected.reviewRequestId };
      if (action === 'publish') payload.expectedActiveVersionId = details.value.activePublicationVersionId;
      if (action === 'return') payload.note = note;
      await academic(base + '/' + action, payload, account.id);
      setSelected(null);
      setNotice(
        {
          publish: 'Đã xuất bản khóa học.',
          return: 'Đã gửi yêu cầu sửa cho giảng viên.',
          approve: 'Đã duyệt khóa học.'
        }[action]
      );
      const updates = [queue.reload(), reloadDashboard()];
      if (action === 'publish') updates.push(published.reload());
      await Promise.allSettled(updates);
    } catch (error) {
      setDecisionError(error.message);
    } finally {
      decisionPending.current = false;
      setBusy(false);
    }
  }

  async function moderate(event) {
    event.preventDefault();
    if (busy || !takedown?.reason.trim()) return;
    setBusy(true);
    setTakedownError('');
    try {
      const restore = takedown.row.isBlocked;
      await academic(
        `/admin/courses/${takedown.row.id}/${restore ? 'restore' : 'takedown'}`,
        {
          expectedAccountId: account.id,
          revision: takedown.row.revision,
          reason: takedown.reason.trim(),
          ...(restore ? { blockId: takedown.row.blockId } : { requestKey: takedown.requestKey }),
      },
        account.id
      );
      setTakedown(null);
      setTakedownNotice(restore ? 'Đã khôi phục phiên bản khóa học.' : 'Đã ẩn phiên bản khóa học.');
      await published.reload();
      await reloadDashboard();
    } catch (error) {
      setTakedownError(error.message);
    } finally {
      setBusy(false);
    }
  }

  async function assign(event) {
    event.preventDefault();
    if (busy || !assignment?.reviewer || !assignment.reason.trim()) return;
    setBusy(true);
    setError('');
    try {
      const row = assignment.row;
      await academic(
        `/admin/courses/${row.courseVersionId}/review-assignment`,
        {
          courseRevision: row.revision,
          reviewRequestId: row.reviewRequestId,
          assignmentRevision: row.assignmentRevision,
          reviewerId: assignment.reviewer,
          reason: assignment.reason.trim(),
      },
        account.id
      );
      setAssignment(null);
      await queue.reload();
      setNotice('Đã phân công người duyệt.');
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }

  return <>
    <Card title="Hàng chờ kiểm duyệt">
      <LoadState remote={queue} />
      <p className="muted">
        Xem bài giảng, media và đáp án trước khi duyệt hoặc gửi góp ý. Khi khóa đã duyệt, mở lại hồ sơ để
        xuất bản.
      </p>
      <div className="v6-toolbar staff-review-filters">
        <label>
          Tìm khóa hoặc giảng viên
          <input
            value={queueSearch}
            maxLength={160}
            onChange={event => {
              setQueuePage(1);
              setQueueSearch(event.target.value);
            }}
          />
        </label>
        <FilterSelect
          title="Trạng thái hàng chờ"
          value={queueStatus}
          onChange={value => {
            setQueuePage(1);
            setQueueStatus(value);
          }}
          items={Object.entries(reviewStatuses).map(([value, title]) => ({ value, title }))}
        />
      </div>
      {error &&
        <p role="alert" className="v6-error">
          {error}
        </p>
      }
      {notice &&
        <p role="status" className="v6-notice">
          {notice}
        </p>
      }
      {queue.value &&
        <Table
          rows={queue.value.items.map(row => ({ ...row, id: row.courseVersionId }))}
          placeholder="Lọc trong trang này…"
          columns={[
            ['Khóa học', row => row.title],
            ['Giảng viên', row => row.teacherName || '—'],
            ['Trạng thái', row => reviewStatuses[row.status]],
            ['Phiên bản', row => 'v' + row.versionNumber],
            [
              'Người duyệt',
              row =>
                moderators.value?.find(item => item.id === row.assignedReviewerId)?.name ||
                (row.assignedReviewerId ? 'Đã phân công' : '—')
            ],
            [
              'Thao tác',
              row =>
                <div className="v6-actions">
                  {row.status === 'ChangesRequested' ?
                    <small>Chờ giảng viên sửa và gửi lại</small>
                   :
                    <Button onClick={() => openReview(row)}>Xem hồ sơ</Button>
                  }
                  {row.status === 'InReview' && row.reviewRequestId && !!moderators.value?.length &&
                    <Button
                      onClick={() => {
                        setError('');
                        setAssignment({ row, reviewer: '', reason: '' });
                      }}
                    >
                      Phân công người duyệt
                    </Button>
                  }
                </div>
            ],
  ]}
        />
      }
      {queue.value?.totalPages > 1 &&
        <div className="v6-actions">
          <Button disabled={queuePage <= 1} onClick={() => setQueuePage(queuePage - 1)}>
            Trang trước hàng chờ
          </Button>
          <span>
            Trang {queuePage}/{queue.value.totalPages}
          </span>
          <Button
            disabled={queuePage >= queue.value.totalPages}
            onClick={() => setQueuePage(queuePage + 1)}
          >
            Trang sau hàng chờ
          </Button>
        </div>
      }
    </Card>
    {assignment &&
      <Modal
        title="Phân công người duyệt"
        close={() => {
          if (!busy) setAssignment(null);
        }}
      >
        {error && <p role="alert">{error}</p>}
        <form className="academic-form" onSubmit={assign}>
          <label>
            Người duyệt
            <select
              required
              value={assignment.reviewer}
              onChange={event => setAssignment({ ...assignment, reviewer: event.target.value })}
            >
              <option value="">Chọn người duyệt</option>
              {moderators.value
                ?.filter(item => item.id !== assignment.row.assignedReviewerId)
                .map(item =>
                  <option value={item.id} key={item.id}>
                    {item.name}
                  </option>
                )}
            </select>
          </label>
          <label>
            Lý do phân công
            <textarea
              required
              maxLength={500}
              value={assignment.reason}
              onChange={event => setAssignment({ ...assignment, reason: event.target.value })}
            />
          </label>
          <Button type="submit" primary disabled={busy}>
            Lưu phân công
          </Button>
        </form>
      </Modal>
    }
    <Card title="Khóa đã xuất bản">
      <div className="v6-toolbar">
        <SearchField
          value={publishedSearch}
          ariaLabel="Tìm khóa đã xuất bản"
          placeholder="Tìm theo tên khóa…"
          maxLength={160}
          disabled={busy}
          onChange={value => {
            setPublishedSearch(value);
            setPublishedPage(1);
          }}
        />
      </div>
      <LoadState remote={published} />
      {takedownError && !takedown &&
        <p role="alert" className="v6-error">
          {takedownError}
        </p>
      }
      {takedownNotice &&
        <p role="status" className="v6-notice">
          {takedownNotice}
        </p>
      }
      {published.value &&
        (published.value.items.length > 0 ?
          <div className="ws-table-wrap">
            <table className="ws-table">
              <thead>
                <tr>
                  {['Khóa học', 'Phiên bản', 'Trạng thái', 'Kiểm duyệt'].map(label =>
                    <th key={label} scope="col">
                      {label}
                    </th>
                  )}
                </tr>
              </thead>
              <tbody>
                {published.value.items.map(row =>
                  <tr key={row.id}>
                    <td>{row.title}</td>
                    <td>v{row.number}</td>
                    <td>
                      {row.isArchived ? 'Lưu trữ' : row.isActive ? 'Hiện hành' : 'Đã thay thế'}
                      {row.isBlocked && ' · Đã ẩn'}
                    </td>
                    <td>
                      {(!row.isBlocked || row.isActive && published.value.canRestore) &&
                        <Button
                          danger={!row.isBlocked}
                          disabled={busy}
                          onClick={() => {
                            setTakedownError('');
                            setTakedownNotice('');
                            setTakedown({ row, reason: '', requestKey: crypto.randomUUID() });
                          }}
                        >
                          {row.isBlocked ? 'Khôi phục' : 'Ẩn khóa'}
                        </Button>
                      }
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
         :
          <p role="status">
            {publishedTerm ? 'Không tìm thấy khóa phù hợp.' : 'Chưa có khóa đã xuất bản trên trang này.'}
          </p>
        )}
      <nav className="v6-actions" aria-label="Phân trang khóa đã xuất bản">
        <Button
          disabled={publishedPage === 1 || busy || published.loading}
          onClick={() => setPublishedPage(publishedPage - 1)}
        >
          Trang trước
        </Button>
        <span>Trang {publishedPage}</span>
        <Button
          disabled={!published.value?.hasMore || busy || published.loading}
          onClick={() => setPublishedPage(publishedPage + 1)}
        >
          Trang sau
        </Button>
      </nav>
    </Card>
    {takedown &&
      <Modal
        title={`${takedown.row.isBlocked ? 'Khôi phục' : 'Ẩn'} ${takedown.row.title} · v${takedown.row.number}`}
        close={() => {
          if (!busy) setTakedown(null);
        }}
      >
        <p>
          {takedown.row.isBlocked
            ? 'Phiên bản sẽ xuất hiện lại trong danh mục và tiếp tục phục vụ các phiên đã ghi danh.'
            : 'Phiên bản sẽ bị ẩn khỏi danh mục và ngừng truy cập. Kết quả đã lưu vẫn có trong lịch sử.'}
        </p>
        <form className="academic-form" onSubmit={moderate}>
          <label>
            Lý do
            <textarea
              value={takedown.reason}
              required
              maxLength={1000}
              disabled={busy}
              onChange={event => setTakedown({ ...takedown, reason: event.target.value })}
            />
          </label>
          {takedownError &&
            <p role="alert" className="v6-error">
              {takedownError}
            </p>
          }
          <div className="v6-actions">
            <Button
              type="submit"
              danger={!takedown.row.isBlocked}
              disabled={busy || !takedown.reason.trim()}
            >
              {takedown.row.isBlocked ? 'Xác nhận khôi phục' : 'Xác nhận ẩn khóa'}
            </Button>
            <Button
              disabled={busy}
              onClick={() => {
                setTakedown(null);
                setTakedownError('');
              }}
            >
              Hủy
            </Button>
          </div>
        </form>
      </Modal>
    }
    {selected &&
      <Modal
        title={selected.title}
        close={() => {
          if (!busy) setSelected(null);
        }}
      >
        <LoadState remote={details} />
        {details.value &&
          <>
            {selected.teacherName &&
              <p className="muted">
                Giảng viên <strong>{selected.teacherName}</strong>
              </p>
            }
            <ReviewContent item={selected} content={details.value.content} />
            {decisionError &&
              <p role="alert" className="v6-error">
                {decisionError}
              </p>
            }
            {selected.status === 'InReview' &&
              (returnNote === null ?
                <div className="v6-actions">
                  <Button primary disabled={busy || assignedElsewhere} onClick={() => decide('approve')}>
                    Duyệt khóa học
                  </Button>
                  <Button
                    disabled={busy || assignedElsewhere}
                    onClick={() => {
                      setDecisionError('');
                      setReturnNote('');
                    }}
                  >
                    Yêu cầu sửa
                  </Button>
                </div>
               :
                <form
                  className="academic-form academic-review-note"
                  onSubmit={event => {
                    event.preventDefault();
                    decide('return');
                  }}
                >
                  <label>
                    Góp ý gửi giảng viên
                    <textarea
                      autoFocus
                      required
                      rows={4}
                      maxLength={2000}
                      value={returnNote}
                      disabled={busy}
                      onChange={event => setReturnNote(event.target.value)}
                      placeholder="Ghi rõ bài học, câu hỏi hoặc nội dung cần chỉnh sửa."
                    />
                  </label>
                  <div className="v6-actions">
                    <Button
                      type="submit"
                      primary
                      disabled={busy || assignedElsewhere || !returnNote.trim()}
                    >
                      {busy ? 'Đang gửi…' : 'Gửi yêu cầu sửa'}
                    </Button>
                    <Button
                      disabled={busy}
                      onClick={() => {
                        setReturnNote(null);
                        setDecisionError('');
                      }}
                    >
                      Hủy
                    </Button>
                  </div>
                </form>
              )}
            {selected.status === 'Approved' &&
              <Button primary disabled={busy} onClick={() => decide('publish')}>
                Xuất bản khóa học
              </Button>
            }
          </>
        }
      </Modal>
    }
  </>;
}

function ReviewContent({ item, content }) {
  const sections = content.sections?.length
    ? content.sections
    : [{ id: content.id, isDefault: true, lessons: content.lessons }];
  return <div className="academic-review-content">
    <p className="muted">
      Trình độ {item.level} · Phiên bản {item.versionNumber} · {status(item.status)}
    </p>
    {content.summary && <p>{content.summary}</p>}
    {content.objective && <p className="academic-comment-text">{content.objective}</p>}
    {sections.map(section =>
      <div className="academic-list" key={section.id}>
        {!section.isDefault && <h3>{section.title}</h3>}
        {section.objective && <p className="academic-comment-text">{section.objective}</p>}
        {section.lessons.map(lesson => {
          const questions = lesson.blocks.reduce(
            (count, block) => count + (block.payload.questions?.length || 0),
            0
          );
          return <details key={lesson.id}>
            <summary>
              {lesson.title}
              {questions > 0 && <small> · {questions} câu trắc nghiệm</small>}
            </summary>
            {lesson.blocks.map(block =>
              <ReviewBlock key={block.id} block={block} versionId={item.courseVersionId} />
            )}
          </details>;
        })}
      </div>
    )}
  </div>;
}

function ReviewBlock({ block, versionId }) {
  const answer = block.exercise?.answer;
  const [error, setError] = useState(false);
  const media = `/api/v1/admin/courses/${versionId}/video/${block.id}`;
  const isAudio = block.payload.mediaKind === 'audio';
  const questions = block.payload.questions;
  return <div className="academic-comment">
    <h4>
      {questions
        ? 'Trắc nghiệm'
        : block.exercise
          ? 'Bài tập'
          : isAudio
            ? 'Âm thanh'
            : block.payload.hasVideo
              ? 'Video'
              : 'Bài giảng'}
    </h4>
    {(block.payload.text || block.payload.prompt) &&
      <p className="academic-comment-text">{block.payload.text || block.payload.prompt}</p>
    }
    {block.payload.hasVideo &&
      <>
        {isAudio ?
          <audio
            controls
            preload="metadata"
            aria-label="Âm thanh chờ duyệt"
            src={`${media}/content`}
            onError={() => setError(true)}
          />
         :
          <video
            controls
            preload="metadata"
            playsInline
            src={`${media}/content`}
            onError={() => setError(true)}
          >
            {block.payload.hasCaptions !== false &&
              <track src={`${media}/captions`} kind="subtitles" srcLang="en" label="English" />
            }
          </video>
        }
        {block.payload.hasTranscript !== false &&
          <a href={`${media}/transcript`} target="_blank" rel="noreferrer">
            Đọc bản chép lời
          </a>
        }
        {error && <p role="alert">Học liệu hiện không sẵn sàng.</p>}
      </>
    }
    {questions &&
      <ol className="academic-review-questions">
        {questions.map(question => {
          const key = answer?.answers?.find(row => row.questionId === question.id);
          return <li key={question.id}>
            <b>{question.prompt}</b>
            {question.passage && <p className="breakable">{question.passage}</p>}
            {question.audioAssetId &&
              <QuestionAudio
                src={`/api/v1/admin/courses/${versionId}/quiz/${block.id}/${encodeURIComponent(question.id)}/audio`}
              />
            }
            <ol type="A">
              {question.options.map(option =>
                <li
                  key={option.id}
                  className={option.id === key?.optionId ? 'academic-review-correct' : undefined}
                >
                  {option.text}
                  {option.id === key?.optionId && <small>Đáp án đúng</small>}
                </li>
              )}
            </ol>
            {key?.explanation && <p className="breakable">{key.explanation}</p>}
          </li>;
        })}
      </ol>
    }
    {answer?.expected && <p>Đáp án tham chiếu · {answer.expected}</p>}
    {block.exercise?.feedback && <p className="breakable">{block.exercise.feedback}</p>}
  </div>;
}
