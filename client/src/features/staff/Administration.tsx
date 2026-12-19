import {
  Metric,
  Heading,
  staffIcons,
  Avatar,
} from '../../shared/ui/WorkspaceUI';
import { SkillArt } from '../../shared/ui/SkillArt';
import { useState } from 'react';
import { fields, Remote, Status, List, Search } from '../../shared/ui/Remote';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { useAccount } from '../../shared/api/session';
import { urlFor, type Schema } from '../../shared/api/v2';
import { go } from '../../shared/navigation/useHashRoute';
import { Studio } from '../teachers/Studio';
import { Publishing, Imports, Settings } from './Publishing';
export function adminPages(can: (key: string) => boolean) {
  const pages: Record<string, string> = { '': 'Tổng quan' };
  if (can('teacher.manage')) pages.teachers = 'Giảng viên';
  if (can('class.approve')) pages.approvals = 'Duyệt lớp';
  if (can('accounts.manage')) pages.accounts = 'Tài khoản';
  if (can('roles.manage')) pages.roles = 'Phân quyền';
  if (
    can('selfstudy.edit') ||
    can('selfstudy.publish') ||
    can('lesson.read.all')
  )
    pages.editor = 'Học liệu';
  if (
    can('lesson.read.all') ||
    can('lesson.edit.all') ||
    can('lesson.publish.all')
  )
    pages.classroom = 'Bài học theo lớp';
  if (can('selfstudy.edit') || can('selfstudy.publish')) {
    pages.publish = 'Lộ trình';
  }
  if (can('selfstudy.edit')) {
    pages.imports = 'Nhập Oxford';
    pages.settings = 'Chủ đề và lịch';
  }
  if (
    [
      'class.hide',
      'lesson.hide',
      'engagement.xp.reverse',
      'comment.moderate.all',
    ].some(can)
  )
    pages.moderate = 'Kiểm duyệt';
  if (can('audit.read')) pages.audit = 'Nhật ký';
  return pages;
}
export function Administration({ page, id }: { page: string; id?: string }) {
  const { can } = useAccount();
  const pages = adminPages(can);
  if (!Object.hasOwn(pages, page)) return <p>Không có quyền truy cập.</p>;
  if (!page) return <Dashboard />;
  const [icon, tone] = staffIcons[page];
  const heading = (
    <Heading
      title={pages[page] + '.'}
      icon={icon}
      tone={tone}
    >
      <a href="#/">← Tổng quan</a>
      {page === 'teachers' && can('accounts.manage') && (
        <a href="#/accounts/Teacher">Tài khoản giảng viên →</a>
      )}
      {page === 'roles' && can('accounts.manage') && (
        <a href="#/accounts">Gán nhóm cho tài khoản</a>
      )}
    </Heading>
  );
  if (page === 'editor')
    return (
      <>
        {heading}
        <Studio />
      </>
    );
  if (page === 'classroom')
    return (
      <>
        {heading}
        <section className="paper">
          <form
            className="bar"
            onSubmit={e => go('/classroom/' + fields(e)('id'))}
          >
            <label>
              Mã lớp
              <input
                name="id"
                required
                pattern="[1-9][0-9]{0,18}"
                defaultValue={id}
              />
            </label>
            <button>Mở lớp</button>
          </form>
        </section>
        {id && <Studio classId={id} />}
      </>
    );
  return (
    <>
      {heading}
      <section className={'sheet admin-content ' + page}>
        {page === 'accounts' ? (
          <Accounts teachers={id === 'Teacher'} />
        ) : page === 'roles' ? (
          <Roles />
        ) : page === 'moderate' ? (
          <Moderation />
        ) : page === 'audit' ? (
          <List
            id="listAuditEntries"
            input={{}}
            render={a => (
              <div key={a.eventId}>
                <b>{a.action}</b> · {a.targetType} #{a.targetId}
                <p>{a.reason}</p>
                <small>
                  {new Date(a.occurredAt).toLocaleString('vi')} · {a.actorId}
                </small>
              </div>
            )}
          />
        ) : page === 'publish' ? (
          <Publishing />
        ) : page === 'settings' ? (
          <Settings />
        ) : page === 'imports' ? (
          <Imports importId={id} />
        ) : (
          <Approvals teachers={page === 'teachers'} />
        )}
      </section>
    </>
  );
}
const descriptions: Record<string, string> = {
  teachers: 'Xét hồ sơ và tạo giảng viên',
  approvals: 'Xem các vòng duyệt lớp',
  accounts: 'Quản lý trạng thái tài khoản',
  roles: 'Chỉnh sửa quyền theo nhóm',
  editor: 'Biên soạn và xuất bản bài',
  classroom: 'Xem nội dung theo lớp',
  publish: 'Sắp xếp nhóm bài và phát hành',
  imports: 'Nhập và duyệt từ theo cấp',
  settings: 'Sắp xếp chủ đề và mốc học',
  moderate: 'Xử lý nội dung và điểm',
  audit: 'Tra cứu hoạt động quản trị',
};
function Dashboard() {
  const { can, user } = useAccount();
  const pages = adminPages(can);
  const [invalidRange, mark] = useState(false);
  const [range, change] = useState<{ from: string; to: string }>();
  const data = useQuery('getAdminDashboard', { query: range });
  const review = can('teacher.manage') || can('class.approve');
  const shortcuts = Object.keys(pages).filter(
    p => p && p !== 'approvals' && p !== 'teachers'
  );
  const date = (v: string) =>
    new Date(v + 'T00:00Z').toLocaleDateString('vi', { timeZone: 'UTC' });
  return (
    <>
      <Heading
        title="Tổng quan quản trị."
        icon="Briefcase"
        tone="lilac"
        action={<button onClick={data.reload}>Làm mới ↻</button>}
      >
        <span>Chào {user?.displayName}</span>
        {can('analytics.read') && (
          <details>
            <summary>Khoảng thống kê</summary>
            <form
              className="bar"
              onSubmit={e => {
                const get = fields(e);
                const invalid = get('from') >= get('to');
                mark(invalid);
                if (!invalid) change({ from: get('from'), to: get('to') });
              }}
            >
              <label>
                Từ ngày
                <input
                  type="date"
                  name="from"
                  required
                  defaultValue={data.value?.learning?.from}
                />
              </label>
              <label>
                Đến trước ngày
                <input
                  type="date"
                  name="to"
                  required
                  defaultValue={data.value?.learning?.to}
                />
              </label>
              <button>Áp dụng</button>
              <button
                type="button"
                onClick={e => {
                  e.currentTarget.form?.reset();
                  mark(false);
                  change(undefined);
                }}
              >
                Tháng này
              </button>
            </form>
            {invalidRange && (
              <p role="alert">Ngày bắt đầu phải trước ngày kết thúc.</p>
            )}
          </details>
        )}
      </Heading>
      <Remote data={data}>
        {d => (
          <>
            {can('analytics.read') && d.learning && (
              <>
                <h2 className="range-title">
                  Hoạt động từ {date(d.learning.from)} đến trước{' '}
                  {date(d.learning.to)}
                </h2>
                <div className="metric-grid">
                  <Metric
                    icon="Friends"
                    label="Học viên hoạt động"
                    value={d.learning.activeLearners}
                    tone="mint"
                  />
                  <Metric
                    icon="Progress"
                    label="Lượt điểm danh"
                    value={d.learning.checkIns}
                    tone="peach"
                  />
                  <Metric
                    icon="Reading"
                    label="Lượt hoàn thành bài tự học"
                    value={d.learning.completedSelfStudyLessons}
                    tone="sky"
                  />
                  <Metric
                    icon="Teacher"
                    label="Lượt hoàn thành bài lớp"
                    value={d.learning.completedClassLessons}
                    tone="pink"
                  />
                </div>
              </>
            )}
            <div
              className={
                review && shortcuts.length ? 'office-overview' : 'stack'
              }
            >
              {shortcuts.length > 0 && (
                <section className="paper graph taped">
                  <h2>
                    <SkillArt kind="Settings" />
                    Công cụ quản trị.
                  </h2>
                  <div className="quick-grid">
                    {shortcuts.map(k => (
                      <a
                        className="slip"
                        key={k}
                        href={'#/' + k}
                      >
                        <span className={'quick-icon ' + staffIcons[k][1]}>
                          <SkillArt kind={staffIcons[k][0]} />
                        </span>
                        <div>
                          <h3>{pages[k]}</h3>
                          <small>{descriptions[k]}</small>
                        </div>
                        <b>→</b>
                      </a>
                    ))}
                  </div>
                </section>
              )}
              {review && (
                <section className="paper sand taped">
                  <h2>
                    <SkillArt kind="Bell" />
                    Đang chờ duyệt.
                  </h2>
                  {can('teacher.manage') &&
                    d.pendingTeacherApplications != null && (
                      <a
                        className="slip review-link"
                        href="#/teachers"
                      >
                        <SkillArt kind="Teacher" />
                        <div>
                          <h3>Hồ sơ giảng viên</h3>
                          <small>Xem hồ sơ và bằng cấp →</small>
                        </div>
                        <strong>{d.pendingTeacherApplications}</strong>
                      </a>
                    )}
                  {can('class.approve') && d.pendingClassReviews != null && (
                    <a
                      className="slip review-link"
                      href="#/approvals"
                    >
                      <SkillArt kind="Grammar" />
                      <div>
                        <h3>Lớp học</h3>
                        <small>Xem yêu cầu mở lớp →</small>
                      </div>
                      <strong>{d.pendingClassReviews}</strong>
                    </a>
                  )}
                </section>
              )}
              {!review && !shortcuts.length && !d.learning && (
                <p>Tài khoản chưa được cấp thêm quyền quản lý.</p>
              )}
            </div>
          </>
        )}
      </Remote>
    </>
  );
}
const applicationLabels: Record<Schema['ApplicationState'], string> = {
  Pending: 'Chờ duyệt',
  Active: 'Đang dạy',
  Rejected: 'Đã từ chối',
  Suspended: 'Đình chỉ',
};
const reviewLabels: Record<Schema['ReviewState'], string> = {
  Pending: 'Chờ duyệt',
  Approved: 'Đã duyệt',
  Returned: 'Yêu cầu sửa',
};
function ReviewProfile({ classId }: { classId: string }) {
  const details = useQuery('getClassReviewDetail', { path: { classId } });
  return (
    <Remote data={details}>
      {d => (
        <div className="paper sky">
          <h3>{d.title}</h3>
          <p>
            {d.teacherName} · {d.topicName} · {d.minLevel} → {d.maxLevel}
          </p>
          <p>{d.description}</p>
          <small>
            {d.lessons} bài hiện có ·{' '}
            {d.joinMode === 'Direct'
              ? 'Vào trực tiếp'
              : d.joinMode === 'Code'
                ? 'Cần mã lớp'
                : 'Giáo viên duyệt ghi danh'}
          </small>
        </div>
      )}
    </Remote>
  );
}
function Approvals({ teachers }: { teachers: boolean }) {
  const { can } = useAccount();
  const job = useCommand(),
    [version, set] = useState(0),
    reload = () => {
      set(v => v + 1);
      job.notify('Đã xử lý.');
    },
    [teacherState, setTeacherState] = useState<
      Schema['ApplicationState'] | undefined
    >('Pending'),
    [reviewState, setReviewState] = useState<Schema['ReviewState'] | undefined>(
      'Pending'
    );
  const labels = teachers ? applicationLabels : reviewLabels;
  const current = teachers ? teacherState : reviewState;
  return (
    <>
      {teachers && (
        <details className="paper mint">
          <summary>＋ Tạo trực tiếp giảng viên</summary>
          <form
            onSubmit={e => {
              const get = fields(e),
                form = e.currentTarget;
              job.run(
                'createTeacher',
                {
                  body: {
                    email: get('Email'),
                    displayName: get('Họ tên'),
                    handle: get('Tên tìm bạn'),
                    education: get('Học vấn'),
                    bio: get('Giới thiệu'),
                  },
                },
                () => {
                  form.reset();
                  reload();
                }
              );
            }}
          >
            {['Email', 'Họ tên', 'Tên tìm bạn', 'Học vấn', 'Giới thiệu'].map(
              n => (
                <label key={n}>
                  {n}
                  <input
                    type={n === 'Email' ? 'email' : 'text'}
                    required
                    name={n}
                  />
                </label>
              )
            )}
            <button disabled={job.busy}>Tạo giảng viên</button>
          </form>
        </details>
      )}
      <Status job={job} />
      <div className="bar review-head">
        <h2>
          <SkillArt kind={teachers ? 'Teacher' : 'Grammar'} />
          {teachers ? 'Hồ sơ đăng ký dạy.' : 'Các vòng duyệt lớp.'}
        </h2>
        <div className="tabs">
          {[...Object.entries(labels), ['', 'Tất cả']].map(([state, label]) => (
            <button
              key={state}
              aria-pressed={state === (current ?? '')}
              onClick={() =>
                teachers
                  ? setTeacherState(
                      (state as Schema['ApplicationState']) || undefined
                    )
                  : setReviewState(
                      (state as Schema['ReviewState']) || undefined
                    )
              }
            >
              {label}
            </button>
          ))}
        </div>
      </div>
      {teachers ? (
        <List
          key={version}
          id="listTeacherApplications"
          refreshWhileVisible={teacherState === 'Pending' && !job.busy}
          input={{ query: { state: teacherState } }}
          empty={
            teacherState !== 'Pending'
              ? 'Chưa có hồ sơ giảng viên.'
              : 'Đã xử lý hết hồ sơ giảng viên.'
          }
          render={a => (
            <article
              className="slip"
              key={a.userId}
            >
              <div className="bar">
                <div className="byline">
                  <Avatar
                    name={a.displayName}
                    src={a.avatarUrl}
                  />
                  <div>
                    <h2>{a.displayName}</h2>
                    <small>{a.education}</small>
                  </div>
                </div>
                <span className={'state ' + a.state}>
                  {applicationLabels[a.state]}
                </span>
              </div>
              {a.bio && <p>{a.bio}</p>}
              {a.reason && <p>Lý do · {a.reason}</p>}
              {a.decidedAt && (
                <small>
                  Đã xử lý ngày {new Date(a.decidedAt).toLocaleDateString('vi')}
                </small>
              )}
              {a.credentialAssetIds.length > 0 && (
                <b>Ảnh bằng cấp · {a.credentialAssetIds.length}</b>
              )}
              {a.credentialAssetIds.map(assetId => (
                <img
                  key={assetId}
                  alt="Ảnh bằng cấp"
                  src={urlFor('getCredentialImage', {
                    userId: a.userId,
                    assetId,
                  })}
                />
              ))}
              <div className="bar">
                {(['Approve', 'Reject', 'Suspend', 'Reinstate'] as const).map(
                  (decision, i) =>
                    ['Pending', 'Pending', 'Active', 'Suspended'][i] ===
                      a.state && (
                      <button
                        className={i === 0 || i === 3 ? 'primary' : ''}
                        disabled={job.busy}
                        key={decision}
                        onClick={() => {
                          const reason =
                            i === 1 || i === 2
                              ? prompt('Lý do xử lý')
                              : undefined;
                          if (reason === null || reason === '') return;
                          job.run(
                            'decideTeacher',
                            {
                              path: { userId: a.userId },
                              body: {
                                decision,
                                reason,
                                expectedStamp: a.stamp,
                              },
                            },
                            reload
                          );
                        }}
                      >
                        {['Duyệt', 'Từ chối', 'Đình chỉ', 'Khôi phục'][i]}
                      </button>
                    )
                )}
              </div>
            </article>
          )}
        />
      ) : (
        <List
          key={version}
          id="listClassReviews"
          refreshWhileVisible={reviewState === 'Pending' && !job.busy}
          empty={
            reviewState !== 'Pending'
              ? 'Chưa có yêu cầu duyệt lớp.'
              : 'Không còn lớp chờ duyệt.'
          }
          input={{ query: { state: reviewState } }}
          render={r => {
            const path = { classId: r.classId, reviewId: r.reviewId },
              expectedStamp = r.stamp;
            return (
              <article
                className="slip"
                key={r.reviewId}
              >
                <div className="bar">
                  <div className="byline">
                    <SkillArt kind="Teacher" />
                    <div>
                      <h2>
                        Lớp #{r.classId} · Vòng {r.roundNo}
                      </h2>
                      <small>
                        Gửi ngày {new Date(r.submittedAt).toLocaleString('vi')}
                        {!r.isCurrent && ' · Lịch sử'}
                      </small>
                    </div>
                  </div>
                  <span className={'state ' + r.outcome}>
                    {reviewLabels[r.outcome]}
                  </span>
                </div>
                {import.meta.env.MODE !== 'mock' && (
                  <ReviewProfile classId={r.classId} />
                )}
                {r.reason && <p>{r.reason}</p>}
                {adminPages(can).classroom && (
                  <a href={'#/classroom/' + r.classId}>Xem bài trong lớp →</a>
                )}
                {r.isCurrent && r.outcome === 'Pending' && (
                  <div className="bar">
                    <button
                      className="primary"
                      disabled={job.busy}
                      onClick={() =>
                        job.run(
                          'decideClassReview',
                          {
                            path,
                            body: { decision: 'Approve', expectedStamp },
                          },
                          reload
                        )
                      }
                    >
                      Duyệt lớp
                    </button>
                    <button
                      disabled={job.busy}
                      onClick={() => {
                        const reason = prompt('Nội dung cần sửa');
                        if (reason)
                          job.run(
                            'decideClassReview',
                            {
                              path,
                              body: {
                                decision: 'ReturnForRevision',
                                expectedStamp,
                                reason,
                              },
                            },
                            reload
                          );
                      }}
                    >
                      Trả sửa
                    </button>
                  </div>
                )}
              </article>
            );
          }}
        />
      )}
    </>
  );
}
function Accounts({ teachers }: { teachers: boolean }) {
  const [q, find] = useState(''),
    [rev, set] = useState(0),
    [role, choose] = useState<Schema['Role'] | undefined>(
      teachers ? 'Teacher' : undefined
    ),
    job = useCommand(),
    { can } = useAccount();
  const catalog = useQuery('getPermissions', can('roles.manage') ? {} : null);
  const invites = useQuery(
    'listAdminInvites',
    can('roles.manage') &&
      can('accounts.manage') &&
      import.meta.env.MODE !== 'mock'
      ? {}
      : null
  );
  return (
    <>
      {catalog.value && invites.value && (
        <details className="paper sky">
          <summary>
            Mời quản trị viên · {invites.value.items.length} lời mời đang chờ
          </summary>
          <form
            onSubmit={e => {
              const get = fields(e);
              const form = e.currentTarget;
              job.run(
                'inviteAdmin',
                {
                  body: {
                    email: get('email'),
                    displayName: get('displayName'),
                    handle: get('handle'),
                    groupId: get('groupId'),
                  },
                },
                () => {
                  form.reset();
                  invites.reload();
                  job.notify(
                    'Đã gửi liên kết tạo mật khẩu. Lời mời có hiệu lực 30 phút.'
                  );
                }
              );
            }}
          >
            <label>
              Họ tên
              <input
                required
                name="displayName"
                maxLength={100}
              />
            </label>
            <label>
              Tên tài khoản
              <input
                required
                name="handle"
                minLength={3}
                maxLength={40}
              />
            </label>
            <label>
              Email mới
              <input
                required
                type="email"
                name="email"
              />
            </label>
            <label>
              Nhóm quyền
              <select
                required
                name="groupId"
                defaultValue=""
              >
                <option
                  value=""
                  disabled
                >
                  Chọn quyền cần thiết
                </option>
                {catalog.value.groups
                  .filter(
                    g =>
                      g.permissions.includes('admin.access') &&
                      g.permissions.every(can)
                  )
                  .map(g => (
                    <option
                      key={g.groupId}
                      value={g.groupId}
                    >
                      {g.name}
                    </option>
                  ))}
              </select>
            </label>
            <button
              className="primary"
              disabled={job.busy}
            >
              Gửi lời mời
            </button>
          </form>
          {invites.value.items.map(i => (
            <div
              className="bar"
              key={i.id}
            >
              {i.displayName} · đến {new Date(i.expiresAt).toLocaleString('vi')}
              <button
                disabled={job.busy}
                onClick={() =>
                  job.run(
                    'revokeAdminInvite',
                    { path: { id: i.id }, body: {} },
                    invites.reload
                  )
                }
              >
                Thu hồi
              </button>
            </div>
          ))}
        </details>
      )}
      <div className="bar">
        <Search
          label="Tên hoặc mã tài khoản"
          onSearch={find}
        />
        <select
          aria-label="Loại tài khoản"
          value={role ?? ''}
          onChange={e =>
            choose((e.target.value as Schema['Role']) || undefined)
          }
        >
          <option value="">Mọi vai trò</option>
          <option value="Learner">Học viên</option>
          <option value="Teacher">Giảng viên</option>
          <option value="Admin">Quản trị viên</option>
        </select>
      </div>
      <Status job={job} />
      <List
        key={rev}
        id="listAccounts"
        input={{ query: { q, role } }}
        render={u => {
          const path = { userId: u.userId },
            expectedStamp = u.stamp,
            reload = () => set(rev + 1);
          return (
            <article
              key={u.userId}
              className="slip"
            >
              <div className="byline">
                <Avatar name={u.displayName} />
                <div>
                  <h2>{u.displayName}</h2>
                  <small>
                    @{u.handle} · {u.publicCode}
                  </small>
                </div>
                <span className="state">
                  {
                    {
                      Learner: 'Học viên',
                      Teacher: 'Giảng viên',
                      Admin: 'Quản trị viên',
                    }[u.accountKind]
                  }
                </span>
                <span className={'state ' + u.state}>
                  {
                    {
                      Active: 'Hoạt động',
                      Suspended: 'Đã khóa',
                      Closed: 'Đã đóng',
                    }[u.state]
                  }
                </span>
              </div>
              <div className="bar">
                {(['Active', 'Suspended', 'Closed'] as const).map(
                  (state, i) =>
                    u.state !== state && (
                      <button
                        key={state}
                        disabled={job.busy}
                        onClick={() => {
                          const reason = prompt('Lý do nội bộ');
                          if (reason)
                            job.run(
                              'changeAccountState',
                              { path, body: { state, reason, expectedStamp } },
                              reload
                            );
                        }}
                      >
                        {['Kích hoạt', 'Khóa', 'Đóng tài khoản'][i]}
                      </button>
                    )
                )}
              </div>
              {u.accountKind === 'Admin' && can('roles.manage') && (
                <Remote data={catalog}>
                  {g => (
                    <details>
                      <summary>Nhóm quyền của tài khoản</summary>
                      <form
                        onSubmit={e => {
                          e.preventDefault();
                          job.run(
                            'setAdminGroups',
                            {
                              path,
                              body: {
                                expectedStamp,
                                groupIds: new FormData(e.currentTarget)
                                  .getAll('g')
                                  .map(String),
                              },
                            },
                            reload
                          );
                        }}
                      >
                        {g.groups.map(x => (
                          <label
                            className="option"
                            key={x.groupId}
                          >
                            <input
                              type="checkbox"
                              name="g"
                              value={x.groupId}
                              defaultChecked={u.groupIds.includes(x.groupId)}
                            />
                            {x.name}
                          </label>
                        ))}
                        <button>Lưu nhóm</button>
                      </form>
                    </details>
                  )}
                </Remote>
              )}
            </article>
          );
        }}
      />
    </>
  );
}
const permissions: Record<string, string> = {
  'admin.access': 'Truy cập quản trị',
  'accounts.manage': 'Quản lý tài khoản',
  'teacher.manage': 'Quản lý giảng viên',
  'roles.manage': 'Phân quyền',
  'class.approve': 'Duyệt mở lớp',
  'class.hide': 'Ẩn và hiện lớp',
  'lesson.hide': 'Kiểm duyệt bài và tệp',
  'analytics.read': 'Xem thống kê',
  'audit.read': 'Xem nhật ký',
  'engagement.xp.reverse': 'Đảo khoản XP',
  'selfstudy.edit': 'Soạn học liệu tự học',
  'selfstudy.publish': 'Xuất bản học liệu tự học',
  'lesson.read.all': 'Xem bài mọi lớp',
  'lesson.edit.all': 'Soạn bài mọi lớp',
  'lesson.publish.all': 'Xuất bản bài mọi lớp',
  'comment.moderate.all': 'Kiểm duyệt bình luận',
  'comment.write': 'Viết bình luận',
};
function Roles() {
  const data = useQuery('getPermissions', {}),
    job = useCommand();
  return (
    <>
      <Status job={job} />
      <Remote data={data}>
        {d =>
          [undefined, ...d.groups].map(g => (
            <details
              className={'paper ' + (g ? '' : 'lilac')}
              key={g?.stamp ?? 'new'}
            >
              <summary>
                {g
                  ? g.name + ' · ' + g.permissions.length + ' quyền'
                  : '＋ Tạo nhóm quyền'}
              </summary>
              <form
                onSubmit={e => {
                  e.preventDefault();
                  const form = new FormData(e.currentTarget),
                    body = {
                      name: String(form.get('name')),
                      permissions: form.getAll('p').map(String),
                    };
                  if (g)
                    job.run(
                      'updatePermissionGroup',
                      {
                        path: { groupId: g.groupId },
                        body: { ...body, expectedStamp: g.stamp },
                      },
                      data.reload
                    );
                  else job.run('createPermissionGroup', { body }, data.reload);
                }}
              >
                <label>
                  Tên nhóm
                  <input
                    name="name"
                    required
                    defaultValue={g?.name}
                  />
                </label>
                <div className="split">
                  {d.assignablePermissions.map(p => (
                    <label
                      key={p}
                      className="option"
                    >
                      <input
                        type="checkbox"
                        value={p}
                        defaultChecked={g?.permissions.includes(p)}
                        name="p"
                      />
                      <span>
                        {permissions[p] ?? p}
                        <small>{p}</small>
                      </span>
                    </label>
                  ))}
                </div>
                <button disabled={job.busy}>Lưu nhóm quyền</button>
              </form>
            </details>
          ))
        }
      </Remote>
    </>
  );
}
function Moderation() {
  const { can } = useAccount(),
    job = useCommand();
  const choices = [
    ['class.hide', 'Ẩn lớp'],
    ['class.hide', 'Hiện lớp'],
    ['lesson.hide', 'Ẩn bài'],
    ['lesson.hide', 'Hiện bài'],
    ['lesson.hide', 'Chặn phiên bản'],
    ['lesson.hide', 'Chặn tệp'],
    ['engagement.xp.reverse', 'Đảo điểm'],
    ['comment.moderate.all', 'Xem bình luận'],
  ];
  const [action, set] = useState(choices.findIndex(([p]) => can(p)));
  const [target, setTarget] = useState('');
  const lookup = action <= 1 && can('class.approve');
  const details = useQuery(
    'getClassReviewDetail',
    lookup && /^[1-9][0-9]{0,18}$/.test(target)
      ? { path: { classId: target } }
      : null
  );
  return (
    <form
      onSubmit={e => {
        const get = fields(e),
          id = get('id'),
          expectedStamp = lookup ? (details.value?.stamp ?? '') : get('stamp'),
          reason = get('reason');
        if (action < 5 && !expectedStamp) return;
        if (action <= 1)
          job.run(
            'setClassVisibility',
            {
              path: { classId: id },
              body: { expectedStamp, reason, hidden: action === 0 },
            },
            () => {
              job.notify(
                action === 0
                  ? 'Đã ẩn lớp #' + id + '.'
                  : 'Đã hiện lớp #' +
                      id +
                      '. Giảng viên cần mở lại đăng ký để nhận học viên mới.'
              );
              details.reload();
            },
            error => {
              if (error.code === 'resource.changed') details.reload();
              return false;
            }
          );
        if (action === 2 || action === 3)
          job.run('setLessonVisibility', {
            path: { lessonId: id },
            body: {
              expectedStamp,
              reason,
              visibility: action === 2 ? 'Hidden' : 'Active',
            },
          });
        if (action === 4)
          job.run('blockVersion', {
            path: { lessonId: id, versionId: get('version') },
            body: { expectedStamp, reason },
          });
        if (action === 5)
          job.run('blockAsset', { path: { assetId: id }, body: { reason } });
        if (action === 6)
          job.run('reverseXp', { path: { grantId: id }, body: { reason } });
        if (action === 7) go('/comments/' + id + '/' + get('lesson'));
      }}
    >
      <select
        aria-label="Thao tác"
        value={action}
        disabled={job.busy}
        onChange={e => {
          set(Number(e.target.value));
          setTarget('');
          job.notify('');
        }}
      >
        {choices.map(
          ([p, label], i) =>
            can(p) && (
              <option
                key={i}
                value={i}
              >
                {label}
              </option>
            )
        )}
      </select>
      <label>
        Mã{' '}
        {
          ['lớp', 'lớp', 'bài', 'bài', 'bài', 'tệp', 'khoản điểm', 'lớp'][
            action
          ]
        }
        <input
          required
          name="id"
          value={target}
          onChange={e => {
            setTarget(e.target.value);
            job.notify('');
          }}
          disabled={job.busy}
          pattern="[1-9][0-9]{0,18}"
        />
      </label>
      {lookup && (
        <Remote data={details}>
          {row => (
            <p>
              {row.title} · {row.teacherName}
            </p>
          )}
        </Remote>
      )}
      {action === 7 ? (
        <label>
          Mã bài
          <input
            name="lesson"
            required
          />
        </label>
      ) : (
        <>
          <label>
            Lý do
            <input
              name="reason"
              required
            />
          </label>
          {action === 4 && (
            <label>
              Mã phiên bản
              <input
                name="version"
                required
              />
            </label>
          )}
          {action < 5 && !lookup && (
            <label>
              Stamp hiện tại
              <input
                name="stamp"
                required
              />
            </label>
          )}
        </>
      )}
      <Status job={job} />
      <button disabled={job.busy || (lookup && !details.value?.stamp)}>
        Thực hiện
      </button>
    </form>
  );
}
