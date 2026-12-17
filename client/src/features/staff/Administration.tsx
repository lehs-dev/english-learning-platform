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
  if (page === 'editor') return <Studio />;
  if (page === 'classroom')
    return (
      <>
        <section className="sheet">
          <h1>Bài học theo lớp</h1>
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
    <section className="sheet">
      <h1>{pages[page]}</h1>
      {page === '' ? (
        <Dashboard />
      ) : page === 'accounts' ? (
        <Accounts />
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
        <Imports />
      ) : (
        <Approvals teachers={page === 'teachers'} />
      )}
    </section>
  );
}
function Dashboard() {
  const { can } = useAccount(),
    data = useQuery('getAdminDashboard', {});
  return (
    <Remote data={data}>
      {d => (
        <>
          {can('teacher.manage') && d.pendingTeacherApplications != null && (
            <a href="#/teachers">
              {d.pendingTeacherApplications} hồ sơ giảng viên chờ duyệt →
            </a>
          )}
          {can('class.approve') && d.pendingClassReviews != null && (
            <a href="#/approvals">{d.pendingClassReviews} lớp chờ duyệt →</a>
          )}
          {can('analytics.read') && d.learning && (
            <article>
              <h2>
                Hoạt động từ {d.learning.from} đến trước {d.learning.to}
              </h2>
              <p>
                {d.learning.activeLearners} học viên · {d.learning.checkIns}{' '}
                lượt điểm danh
              </p>
              <p>
                Đã hoàn thành {d.learning.completedSelfStudyLessons} bài tự học
                và {d.learning.completedClassLessons} bài lớp.
              </p>
            </article>
          )}
          {!d.learning &&
            d.pendingClassReviews == null &&
            d.pendingTeacherApplications == null && (
              <p>Chọn một chức năng được cấp quyền ở thanh điều hướng.</p>
            )}
        </>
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
    [showAll, toggle] = useState(false);
  return (
    <>
      {teachers && (
        <details>
          <summary>Tạo trực tiếp giảng viên</summary>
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
      <button onClick={() => toggle(!showAll)}>
        {showAll ? 'Chỉ xem đang chờ' : 'Xem cả lịch sử'}
      </button>
      {teachers ? (
        <List
          key={version}
          id="listTeacherApplications"
          input={{ query: { state: showAll ? undefined : 'Pending' } }}
          render={a => (
            <article key={a.userId}>
              <h2>{a.displayName}</h2>
              <p>
                {a.education} · {a.bio}
              </p>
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
          input={{ query: { state: showAll ? undefined : 'Pending' } }}
          render={r => {
            const path = { classId: r.classId, reviewId: r.reviewId },
              expectedStamp = r.stamp;
            return (
              <article key={r.reviewId}>
                <h2>
                  Lớp #{r.classId} · Vòng {r.roundNo}
                </h2>
                <p>
                  {r.reason ??
                    {
                      Pending: 'Đang chờ',
                      Approved: 'Đã duyệt',
                      Returned: 'Trả sửa',
                    }[r.outcome]}
                </p>
                {adminPages(can).classroom && (
                  <a href={'#/classroom/' + r.classId}>Xem bài trong lớp →</a>
                )}
                {r.isCurrent && r.outcome === 'Pending' && (
                  <div className="bar">
                    <button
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
function Accounts() {
  const [q, find] = useState(''),
    [rev, set] = useState(0),
    job = useCommand(),
    { can } = useAccount();
  const catalog = useQuery('getPermissions', can('roles.manage') ? {} : null);
  return (
    <>
      <Search onSearch={find} />
      <Status job={job} />
      <List
        key={rev}
        id="listAccounts"
        input={{ query: { q } }}
        render={u => {
          const path = { userId: u.userId },
            expectedStamp = u.stamp,
            reload = () => set(rev + 1);
          return (
            <article key={u.userId}>
              <h2>
                {u.displayName} · @{u.handle}
              </h2>
              <small>
                {u.publicCode} · {u.accountKind} · {u.state}
              </small>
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
function Roles() {
  const data = useQuery('getPermissions', {}),
    job = useCommand();
  return (
    <>
      <Status job={job} />
      <Remote data={data}>
        {d =>
          [undefined, ...d.groups].map(g => (
            <details key={g?.stamp ?? 'new'}>
              <summary>{g?.name ?? 'Tạo nhóm quyền'}</summary>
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
                      {p}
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
  return (
    <form
      onSubmit={e => {
        const get = fields(e),
          id = get('id'),
          expectedStamp = get('stamp'),
          reason = get('reason');
        if (action <= 1)
          job.run('setClassVisibility', {
            path: { classId: id },
            body: { expectedStamp, reason, hidden: action === 0 },
          });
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
        onChange={e => set(Number(e.target.value))}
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
          pattern="[1-9][0-9]*"
        />
      </label>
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
          {action < 5 && (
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
      <button disabled={job.busy}>Thực hiện</button>
    </form>
  );
}
