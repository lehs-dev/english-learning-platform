import { useState } from 'react';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { List, Remote, Status, fields } from '../../shared/ui/Remote';
import { useAccount } from '../../shared/api/session';
import { urlFor, type Schema } from '../../shared/api/v2';
import { levels } from '../learner/Library';
import { Upload, Studio } from './Studio';

export function Apply() {
  const data = useQuery('getTeacherApplication', {}),
    job = useCommand(),
    [images, set] = useState<string[]>([]);
  return (
    <section className="sheet">
      <h1>Hồ sơ giảng viên</h1>
      <Remote data={data}>
        {({ application: a }) => (
          <>
            {a && (
              <>
                <h2>
                  {
                    {
                      Active: 'Đã duyệt',
                      Pending: 'Chờ duyệt',
                      Rejected: 'Cần chỉnh sửa',
                      Suspended: 'Đã đình chỉ',
                    }[a.state]
                  }
                </h2>
                <p>{a.reason}</p>
                {a.credentialAssetIds.map(assetId => (
                  <img
                    alt="Bằng cấp"
                    src={urlFor('getCredentialImage', {
                      userId: a.userId,
                      assetId,
                    })}
                    key={assetId}
                  />
                ))}
              </>
            )}
            {(!a || a.state === 'Rejected') && (
              <form
                onSubmit={e => {
                  const get = fields(e);
                  job.run(
                    'submitTeacherApplication',
                    {
                      body: {
                        education: get('education'),
                        bio: get('bio'),
                        credentialAssetIds: images,
                        expectedStamp: a?.stamp ?? null,
                      },
                    },
                    data.reload
                  );
                }}
              >
                <label>
                  Học vấn
                  <input
                    name="education"
                    required
                    defaultValue={a?.education}
                  />
                </label>
                <label>
                  Giới thiệu
                  <textarea
                    name="bio"
                    required
                    defaultValue={a?.bio}
                  />
                </label>
                <Upload
                  kind="Image"
                  purpose="Credential"
                  done={id => set(prev => [...prev, id])}
                />
                <p>
                  Đã tải {images.length} ảnh bằng cấp. Khi được duyệt, tài khoản
                  chuyển hẳn sang giảng viên.
                </p>
                <button disabled={!images.length || job.busy}>Gửi hồ sơ</button>
              </form>
            )}
          </>
        )}
      </Remote>
      <Status job={job} />
    </section>
  );
}
export function Teaching({ page }: { page: string }) {
  const dashboard = useQuery(
      'getTeacherDashboard',
      page === 'manage' ? null : {}
    ),
    { can } = useAccount();
  const [rev, set] = useState(0),
    reload = () => set(v => v + 1);
  if (page === 'manage')
    return (
      <section className="sheet">
        <h1>Quản lý lớp</h1>
        {can('class.create') && (
          <details>
            <summary>Tạo lớp</summary>
            <ClassForm reload={reload} />
          </details>
        )}
        <List
          id="listManagedClasses"
          key={rev}
          input={{}}
          render={c => (
            <Course
              key={c.classId}
              c={c}
              reload={reload}
            />
          )}
        />
      </section>
    );
  return (
    <Remote data={dashboard}>
      {d => (
        <>
          <section className="hero">
            <h1>Tổng quan giảng dạy</h1>
            <p>
              {d.classCount} lớp · {d.learnerCount} học viên ·{' '}
              {d.unansweredCount} câu hỏi chờ
            </p>
          </section>
          <section className="sheet">
            <h2>Tiến độ lớp</h2>
            {d.classes.map(c => (
              <div key={c.classId}>
                <b>{c.title}</b> · {c.learnerCount} học viên · {c.progressPct}%
                <progress
                  max={100}
                  value={c.progressPct}
                />
              </div>
            ))}
            <a href="#/manage">Quản lý lớp →</a>
            <h2>Câu hỏi cần trả lời</h2>
            {!d.unanswered.length && <p>Không có câu hỏi chờ.</p>}
            {d.unanswered.map(x => (
              <a
                href={'#/comments/' + x.classId + '/' + x.lessonId}
                key={x.commentId}
              >
                Lớp {x.classId} · Bài {x.lessonId} ·{' '}
                {new Date(x.createdAt).toLocaleString('vi')}
              </a>
            ))}
          </section>
        </>
      )}
    </Remote>
  );
}
type Managed = Schema['ManagedClass'];
function ClassForm({ c, reload }: { c?: Managed; reload: () => void }) {
  const job = useCommand();
  return (
    <form
      onSubmit={e => {
        const get = fields(e),
          body = {
            title: get('title'),
            description: get('description'),
            topicId: get('topic'),
            minLevel: get('min') as Schema['Level'],
            maxLevel: get('max') as Schema['Level'],
            joinMode: get('mode') as Schema['JoinMode'],
          };
        const form = e.currentTarget;
        if (c)
          job.run(
            'patchClass',
            {
              path: { classId: c.classId },
              body: { ...body, expectedStamp: c.stamp },
            },
            reload
          );
        else
          job.run('createClass', { body }, () => {
            form.reset();
            reload();
          });
      }}
    >
      <label>
        Tên lớp
        <input
          required
          name="title"
          defaultValue={c?.title}
        />
      </label>
      <label>
        Giới thiệu
        <textarea
          name="description"
          defaultValue={c?.description}
        />
      </label>
      <label>
        Mã chủ đề
        <input
          name="topic"
          required
          pattern="[1-9][0-9]*"
          defaultValue={c?.topicId}
        />
      </label>
      <div className="bar">
        <label>
          Từ
          <select
            name="min"
            defaultValue={c?.minLevel}
          >
            {levels.map(l => (
              <option key={l}>{l}</option>
            ))}
          </select>
        </label>
        <label>
          Đến
          <select
            name="max"
            defaultValue={c?.maxLevel ?? 'B1'}
          >
            {levels.map(l => (
              <option key={l}>{l}</option>
            ))}
          </select>
        </label>
        <label>
          Cách vào lớp
          <select
            name="mode"
            defaultValue={c?.joinMode}
          >
            <option value="Direct">Trực tiếp</option>
            <option value="Code">Dùng mã</option>
            <option value="Approval">Duyệt từng người</option>
          </select>
        </label>
      </div>
      <Status job={job} />
      <button disabled={job.busy}>{c ? 'Lưu thông tin' : 'Tạo lớp mới'}</button>
    </form>
  );
}
function Course({ c, reload }: { c: Managed; reload: () => void }) {
  const { can } = useAccount(),
    job = useCommand(),
    [tab, set] = useState('');
  const path = { classId: c.classId },
    body = { expectedStamp: c.stamp },
    manage = can('class.manage.own');
  const open = ['Open', 'Closed'].includes(c.effectiveState);
  return (
    <article className="stack">
      <h2>
        {c.title} · #{c.classId}
      </h2>
      <p>
        {
          {
            Draft: 'Bản nháp',
            Pending: 'Chờ duyệt',
            Returned: 'Cần chỉnh sửa',
            Open: 'Đang mở',
            Closed: 'Đã đóng',
            Hidden: 'Đã ẩn',
            Archived: 'Lưu trữ',
          }[c.effectiveState]
        }{' '}
        · {c.learners} học viên · {c.lessons} bài {c.currentReview?.reason}
      </p>
      <div className="bar">
        {manage && <button onClick={() => set('edit')}>Thông tin</button>}
        {can('class.submit.own') &&
          ['Returned', 'Draft'].includes(c.effectiveState) && (
            <button
              onClick={() => job.run('submitClass', { path, body }, reload)}
            >
              Gửi duyệt
            </button>
          )}
        {manage && open && (
          <button
            onClick={() =>
              job.run(
                'setClassGate',
                {
                  path,
                  body: {
                    ...body,
                    gate: c.gate === 'Open' ? 'Closed' : 'Open',
                  },
                },
                reload
              )
            }
          >
            {c.gate === 'Open' ? 'Đóng đăng ký' : 'Mở đăng ký'}
          </button>
        )}
        {manage && open && (
          <button
            disabled={job.busy}
            onClick={() =>
              confirm('Lưu trữ lớp và dừng quyền học trong lớp?') &&
              job.run(
                'setClassGate',
                { path, body: { ...body, gate: 'Archived' } },
                reload
              )
            }
          >
            Lưu trữ
          </button>
        )}
        {manage && c.joinMode === 'Code' && (
          <button
            onClick={() =>
              job.run('issueClassCode', { path, body }, r => {
                alert('Mã vào lớp · ' + r.code);
                reload();
              })
            }
          >
            Cấp mã mới
          </button>
        )}
        {manage && (
          <button onClick={() => set('people')}>Học viên và yêu cầu</button>
        )}
        {(can('lesson.edit.own') || can('lesson.publish.own')) && (
          <button onClick={() => set('studio')}>Bài học</button>
        )}
      </div>
      <Status job={job} />
      {tab === 'edit' && (
        <>
          <ClassForm
            c={c}
            reload={reload}
          />
          <form
            className="bar"
            onSubmit={e =>
              job.run(
                'addSection',
                {
                  path,
                  body: {
                    title: fields(e)('title'),
                    sortNo: c.sections.length + 1,
                  },
                },
                reload
              )
            }
          >
            <input
              name="title"
              placeholder="Tên chương"
              aria-label="Tên chương"
              required
            />
            <button>Thêm chương</button>
          </form>
        </>
      )}
      {tab === 'people' && <Roster classId={c.classId} />}
      {tab === 'studio' && <Studio course={c} />}
    </article>
  );
}
function Roster({ classId }: { classId: string }) {
  const job = useCommand(),
    [rev, set] = useState(0),
    [removed, store] = useState<Schema['Enrollment']>();
  function decide(
    learnerId: string,
    expectedStamp: string,
    action: Schema['EnrollmentDecision']['action']
  ) {
    if (action === 'Remove' && !confirm('Loại học viên khỏi lớp?')) return;
    job.run(
      'decideEnrollment',
      { path: { classId, learnerId }, body: { action, expectedStamp } },
      r => {
        store(r.state === 'Removed' ? r : undefined);
        set(rev + 1);
      }
    );
  }
  return (
    <div
      className="stack"
      key={rev}
    >
      <Status job={job} />
      {removed && (
        <button
          onClick={() =>
            decide(removed.learnerId, removed.stamp, 'AllowRejoin')
          }
        >
          Cho phép ghi danh lại
        </button>
      )}
      <h3>Chờ duyệt</h3>
      <List
        id="listEnrollmentRequests"
        input={{ path: { classId } }}
        render={r => (
          <div
            className="bar"
            key={r.learnerId}
          >
            {r.displayName}
            <button onClick={() => decide(r.learnerId, r.stamp, 'Approve')}>
              Chấp nhận
            </button>
            <button onClick={() => decide(r.learnerId, r.stamp, 'Reject')}>
              Từ chối
            </button>
          </div>
        )}
      />
      <h3>Đang học</h3>
      <List
        id="listClassLearners"
        input={{ path: { classId } }}
        render={r => (
          <div
            className="bar"
            key={r.learnerId}
          >
            {r.avatarUrl && (
              <img
                width="40"
                src={r.avatarUrl}
                alt=""
              />
            )}
            <b>{r.displayName}</b>
            {r.completedLessons}/{r.totalLessons} · {r.progressPct}% ·{' '}
            {r.lastClassActivityAt
              ? new Date(r.lastClassActivityAt).toLocaleString('vi')
              : 'Chưa học'}
            <button onClick={() => decide(r.learnerId, r.stamp, 'Remove')}>
              Loại khỏi lớp
            </button>
          </div>
        )}
      />
    </div>
  );
}
