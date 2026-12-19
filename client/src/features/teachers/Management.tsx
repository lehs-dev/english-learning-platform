import { useClassReviews } from '../social/Social';
import { useCollection } from '../../shared/api/useCollection';
import { go } from '../../shared/navigation/useHashRoute';
import { SkillArt } from '../../shared/ui/SkillArt';
import { ClassCard, ClassFacts, classStates } from '../../shared/ui/ClassCard';
import { Avatar, Heading, Metric, Blank } from '../../shared/ui/WorkspaceUI';
import { Search } from '../../shared/ui/Remote';
import { useState, useCallback } from 'react';
import { useVisibleRefresh } from '../../shared/api/useVisibleRefresh';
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
  useVisibleRefresh(
    data.reload,
    data.value?.application?.state === 'Pending' && !job.busy
  );
  return (
    <section className="paper lilac taped">
      <a href="#/profile">← Cài đặt</a>
      <h1>
        <SkillArt kind="Teacher" />
        Hồ sơ giảng viên
      </h1>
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
                    () => {
                      set([]);
                      data.reload();
                    }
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
                  Đã tải {images.length} ảnh bằng cấp. Khi được duyệt, bạn có
                  thể chuyển giữa giảng dạy và tự học trong Cài đặt.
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
type DashboardData = Schema['TeacherDashboard'];
export function Teaching({
  page,
  id,
  tab,
}: {
  page: string;
  id?: string;
  tab?: string;
}) {
  const { can, user } = useAccount();
  const dashboard = useQuery(
    'getTeacherDashboard',
    page === 'manage' ? null : {}
  );
  useClassReviews(dashboard.reload);
  useVisibleRefresh(dashboard.reload, page === 'questions' || !page);
  if (page === 'manage')
    return (
      <Classes
        id={id}
        tab={tab}
      />
    );
  if (page === 'students' && !can('class.manage.own'))
    return <p>Không có quyền truy cập.</p>;
  const create = can('class.create') ? (
    <a
      className="action primary"
      href="#/manage/new"
    >
      ＋ Tạo lớp
    </a>
  ) : undefined;
  return (
    <Remote data={dashboard}>
      {d => {
        if (page === 'students' || page === 'questions') {
          const students = page === 'students',
            current =
              d.classes.find(c => c.classId === id) ??
              (students ? d.classes[0] : undefined);
          return (
            <>
              <Heading
                icon={students ? 'Friends' : 'Messages'}
                tone={students ? 'coral' : 'lilac'}
                title={students ? 'Quản lý học viên.' : 'Bình luận & hỏi đáp.'}
              >
                <select
                  aria-label="Chọn lớp"
                  value={current?.classId ?? ''}
                  onChange={e => go('/' + page + '/' + e.target.value)}
                >
                  {!students && <option value="">Tất cả lớp</option>}
                  {d.classes.map(c => (
                    <option
                      key={c.classId}
                      value={c.classId}
                    >
                      {c.title}
                    </option>
                  ))}
                </select>
                {current && (
                  <a href={'#/manage/' + current.classId}>Chi tiết lớp →</a>
                )}
              </Heading>
              {students ? (
                current ? (
                  <Roster classId={current.classId} />
                ) : (
                  <Blank icon="Teacher">Bạn chưa có lớp học.</Blank>
                )
              ) : (
                <>
                  <Questions
                    data={d}
                    classId={current?.classId}
                  />
                  {current ? (
                    ['Open', 'Closed'].includes(current.effectiveState) ? (
                      <LessonDiscussions classId={current.classId} />
                    ) : (
                      <p>
                        Thảo luận không khả dụng ở trạng thái hiện tại của lớp.
                      </p>
                    )
                  ) : (
                    <section className="paper sky">
                      <h2>Trao đổi theo lớp</h2>
                      {d.classes.map(c => (
                        <a
                          className="slip bar"
                          key={c.classId}
                          href={'#/questions/' + c.classId}
                        >
                          {c.title}{' '}
                          <small>{c.unansweredCount} câu hỏi chờ →</small>
                        </a>
                      ))}
                    </section>
                  )}
                </>
              )}
            </>
          );
        }
        return (
          <>
            <Heading
              title="Tổng quan giảng dạy."
              icon="Teacher"
              tone="mint"
              action={create}
            >
              <span>Chào {user?.displayName}</span>
              <a href="#/manage">Quản lý lớp →</a>
            </Heading>
            <div className="metric-grid">
              <Metric
                icon="Teacher"
                label="Lớp phụ trách"
                value={d.classCount}
                tone="sky"
                href="#/manage"
              />
              <Metric
                icon="Friends"
                label="Học viên"
                value={d.learnerCount}
                tone="peach"
                href={can('class.manage.own') ? '#/students' : undefined}
              />
              <Metric
                icon="Messages"
                label="Câu hỏi chờ trả lời"
                value={d.unansweredCount}
                tone="lilac"
                href="#/questions"
              />
            </div>
            <div className="office-overview">
              <section className="paper sand taped">
                <div className="bar">
                  <h2>
                    <SkillArt kind="Progress" />
                    Tiến độ lớp.
                  </h2>
                  <a href="#/manage">Xem tất cả →</a>
                </div>
                {!d.classes.length && (
                  <Blank icon="Teacher">Chưa có lớp học.</Blank>
                )}
                {d.classes.map(c => (
                  <a
                    key={c.classId}
                    className="slip class-summary"
                    href={'#/manage/' + c.classId}
                  >
                    <div className="bar">
                      <h3>{c.title}</h3>
                      <span className={'state ' + c.effectiveState}>
                        {classStates[c.effectiveState]}
                      </span>
                    </div>
                    <div className="bar">
                      <small>
                        {c.learnerCount} học viên ·{' '}
                        {c.assignedLessons
                          ? `${c.completedLessons}/${c.assignedLessons} lượt hoàn thành bài`
                          : 'Chưa có bài được giao'}
                      </small>
                      <b>{Math.round(c.progressPct)}%</b>
                    </div>
                    <progress
                      max="100"
                      value={c.progressPct}
                      aria-label={c.title}
                    />
                  </a>
                ))}
              </section>
              <div className="stack">
                <Questions data={d} />
                <section className="paper graph sky">
                  <h2>
                    <SkillArt kind="Briefcase" />
                    Công cụ giảng dạy.
                  </h2>
                  <a
                    className="slip bar"
                    href="#/manage"
                  >
                    Soạn bài và quản lý lớp <b>→</b>
                  </a>
                  {can('class.manage.own') && (
                    <a
                      className="slip bar"
                      href="#/students"
                    >
                      Duyệt yêu cầu ghi danh <b>→</b>
                    </a>
                  )}
                  <a
                    className="slip bar"
                    href="#/questions"
                  >
                    Xem trao đổi từng bài <b>→</b>
                  </a>
                </section>
              </div>
            </div>
          </>
        );
      }}
    </Remote>
  );
}
function Questions({
  data: d,
  classId,
}: {
  data: DashboardData;
  classId?: string;
}) {
  const rows = d.unanswered.filter(x => !classId || x.classId === classId);
  return (
    <section className="paper">
      <div className="bar">
        <h2>
          <SkillArt kind="Messages" />
          Câu hỏi cần trả lời.
        </h2>
        <b>{rows.length}</b>
      </div>
      {!rows.length && (
        <Blank icon="Messages">Bạn đã trả lời hết các câu hỏi.</Blank>
      )}
      {rows.map(x => (
        <a
          className="slip bar"
          key={x.commentId}
          href={'#/comments/' + x.classId + '/' + x.lessonId}
        >
          <b>
            {d.classes.find(c => c.classId === x.classId)?.title} · Bài #
            {x.lessonId}
          </b>
          <small>{new Date(x.createdAt).toLocaleString('vi')} →</small>
        </a>
      ))}
    </section>
  );
}
function LessonDiscussions({ classId }: { classId: string }) {
  const { can } = useAccount();
  if (!can('lesson.edit.own') && !can('lesson.publish.own')) return null;
  return (
    <section className="paper sand">
      <h2>Thảo luận theo bài</h2>
      <List
        id="listStudioLessons"
        input={{ query: { classId, visibility: 'Active' } }}
        render={l =>
          l.liveVersionId ? (
            <a
              className="slip bar"
              key={l.lessonId}
              href={'#/comments/' + classId + '/' + l.lessonId}
            >
              {l.title} <small>Thảo luận →</small>
            </a>
          ) : (
            <small key={l.lessonId}>{l.title} · Chưa xuất bản</small>
          )
        }
      />
    </section>
  );
}
function Classes({ id, tab }: { id?: string; tab?: string }) {
  const { can } = useAccount(),
    [q, search] = useState(''),
    [state, filter] = useState<Schema['ClassState']>();
  const detail = useCollection(
    'listManagedClasses',
    id && id !== 'new' ? {} : null
  );
  const [revision, bump] = useState(0);
  const refreshDetail = detail.reload;
  useClassReviews(
    useCallback(() => {
      if (!id) bump(v => v + 1);
      else if (id !== 'new' && !tab) refreshDetail();
    }, [id, tab, refreshDetail])
  );
  if (id === 'new' && can('class.create'))
    return (
      <>
        <Heading
          title="Tạo lớp học."
          icon="Teacher"
          tone="mint"
        >
          <a href="#/manage">← Quản lý lớp</a>
        </Heading>
        <section className="paper taped">
          <ClassForm reload={created => go('/manage/' + created.classId)} />
        </section>
      </>
    );
  if (id)
    return (
      <Remote data={detail}>
        {items => {
          const c = items.find(c => c.classId === id);
          return c ? (
            <Course
              c={c}
              tab={tab}
              reload={detail.reload}
            />
          ) : (
            <a href="#/manage">Lớp không khả dụng. Trở lại danh sách →</a>
          );
        }}
      </Remote>
    );
  return (
    <>
      <Heading
        title="Quản lý lớp."
        icon="Teacher"
        tone="sky"
        action={
          can('class.create') && (
            <a
              className="action primary"
              href="#/manage/new"
            >
              ＋ Tạo lớp
            </a>
          )
        }
      >
        <Search
          label="Tìm tên lớp"
          onSearch={search}
        />
        <select
          aria-label="Trạng thái lớp"
          value={state ?? ''}
          onChange={e =>
            filter((e.target.value as Schema['ClassState']) || undefined)
          }
        >
          <option value="">Tất cả trạng thái</option>
          {Object.entries(classStates).map(([k, label]) => (
            <option
              key={k}
              value={k}
            >
              {label}
            </option>
          ))}
        </select>
      </Heading>
      <div className="directory-grid">
        <List
          key={revision}
          id="listManagedClasses"
          input={{ query: { q, state } }}
          empty="Chưa có lớp phù hợp."
          render={c => (
            <ClassCard
              managed
              key={c.classId}
              course={c}
              actions={
                <div className="bar">
                  <span className={'state ' + c.effectiveState}>
                    {classStates[c.effectiveState]}
                  </span>
                  <a href={'#/manage/' + c.classId}>Chi tiết</a>
                  {(can('lesson.edit.own') || can('lesson.publish.own')) && (
                    <button
                      onClick={() => go('/manage/' + c.classId + '/studio')}
                    >
                      Bài học
                    </button>
                  )}
                </div>
              }
            />
          )}
        />
      </div>
    </>
  );
}
type Managed = Schema['ManagedClass'];
function ClassForm({
  c,
  reload,
}: {
  c?: Managed;
  reload: (c: Managed) => void;
}) {
  const job = useCommand();
  const topics = useQuery('listTeacherTopics', {});
  const choices = topics.value?.items ?? [];
  return (
    <form
      onInput={e => {
        e.currentTarget.querySelector('textarea')?.setCustomValidity('');
        e.currentTarget
          .querySelector<HTMLSelectElement>('select[name=max]')
          ?.setCustomValidity('');
      }}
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
        const description = form.querySelector('textarea')!;
        const max = form.querySelector<HTMLSelectElement>('select[name=max]')!;
        description.setCustomValidity(
          body.description.trim() ? '' : 'Hãy nhập giới thiệu lớp.'
        );
        max.setCustomValidity(
          levels.indexOf(body.maxLevel) < levels.indexOf(body.minLevel)
            ? 'Trình độ kết thúc phải từ ' + body.minLevel + ' trở lên.'
            : ''
        );
        if (!form.reportValidity()) return;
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
          job.run('createClass', { body }, created => {
            form.reset();
            reload(created);
          });
      }}
    >
      <label>
        Tên lớp
        <input
          required
          name="title"
          maxLength={180}
          pattern=".*\S.*"
          defaultValue={c?.title}
        />
      </label>
      <label>
        Giới thiệu
        <textarea
          name="description"
          required
          maxLength={1200}
          defaultValue={c?.description}
        />
      </label>
      <Remote data={topics}>
        {() =>
          choices.length ? (
            <label>
              Chủ đề lớp học
              <select
                name="topic"
                required
                defaultValue={c?.topicId ?? ''}
              >
                <option
                  value=""
                  disabled
                >
                  Chọn chủ đề
                </option>
                {choices.map(t => (
                  <option
                    key={t.topicId}
                    value={t.topicId}
                  >
                    {t.title}
                  </option>
                ))}
              </select>
            </label>
          ) : (
            <p role="alert">
              Chưa có chủ đề. Hãy nhờ quản trị viên thêm chủ đề trước khi tạo
              lớp.
            </p>
          )
        }
      </Remote>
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
      <button disabled={job.busy || !choices.length}>
        {c ? 'Lưu thông tin' : 'Tạo lớp mới'}
      </button>
    </form>
  );
}
function Course({
  c,
  tab,
  reload,
}: {
  c: Managed;
  tab?: string;
  reload: () => void;
}) {
  const { can } = useAccount(),
    job = useCommand();
  const path = { classId: c.classId },
    body = { expectedStamp: c.stamp },
    manage = can('class.manage.own'),
    editable =
      manage && !['Hidden', 'Archived', 'Pending'].includes(c.effectiveState),
    open = ['Open', 'Closed'].includes(c.effectiveState);
  const studio = can('lesson.edit.own') || can('lesson.publish.own');
  useVisibleRefresh(
    reload,
    !tab && c.effectiveState !== 'Archived' && !job.busy
  );
  const root = '#/manage/' + c.classId;
  return (
    <>
      <Heading
        title={c.title}
        icon="Teacher"
        tone="sky"
        action={
          <span className={'state ' + c.effectiveState}>
            {classStates[c.effectiveState]}
          </span>
        }
      >
        <a href="#/manage">← Danh sách lớp</a>
        <a
          href={root}
          aria-current={!tab ? 'page' : undefined}
        >
          Tổng quan
        </a>
        {editable && (
          <a
            href={root + '/edit'}
            aria-current={tab === 'edit' ? 'page' : undefined}
          >
            Thông tin
          </a>
        )}
        {studio && (
          <a
            href={root + '/studio'}
            aria-current={tab === 'studio' ? 'page' : undefined}
          >
            Bài học
          </a>
        )}
        {manage && <a href={'#/students/' + c.classId}>Học viên và yêu cầu</a>}
        <a href={'#/questions/' + c.classId}>Hỏi đáp</a>
      </Heading>
      {tab === 'studio' && studio ? (
        <Studio course={c} />
      ) : tab === 'edit' && editable ? (
        <section className="paper taped">
          <h2>Chỉnh sửa lớp học</h2>
          <ClassForm
            key={c.stamp}
            c={c}
            reload={reload}
          />
          <h2>Chương trình học</h2>
          {c.sections.map(s => (
            <div
              className="slip"
              key={s.sectionKey}
            >
              {s.sortNo} · {s.title}
            </div>
          ))}
          <form
            className="bar"
            key={'section-' + c.stamp}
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
        </section>
      ) : (
        <>
          <section className="paper sand taped">
            <div className="bar">
              <h2>
                {c.topicName} · {c.minLevel}–{c.maxLevel}
              </h2>
              <small>Mã lớp #{c.classId}</small>
            </div>
            <p>{c.description}</p>
            <ClassFacts course={c} />
            {c.effectiveState === 'Pending' && (
              <div className="bar slip">
                <span>Đã gửi lớp cho quản trị viên duyệt.</span>
                <button onClick={reload}>Cập nhật trạng thái</button>
              </div>
            )}
            {c.currentReview?.outcome === 'Approved' &&
              c.effectiveState === 'Closed' && (
                <p className="slip">
                  {c.lessons ? (
                    'Lớp đã được duyệt. Mở đăng ký khi bạn sẵn sàng nhận học viên.'
                  ) : (
                    <>
                      Lớp đã được duyệt.{' '}
                      <a href={root + '/studio'}>Xuất bản bài đầu tiên</a> để mở
                      đăng ký.
                    </>
                  )}
                </p>
              )}
            {c.currentReview?.reason && (
              <p className="slip">{c.currentReview.reason}</p>
            )}
            <div className="bar">
              {studio && ['Returned', 'Draft'].includes(c.effectiveState) && (
                <p>
                  Trước khi gửi duyệt, hãy{' '}
                  <a href={root + '/studio'}>lưu ít nhất một bài hoàn chỉnh</a>.
                </p>
              )}
              {can('class.submit.own') &&
                ['Returned', 'Draft'].includes(c.effectiveState) && (
                  <button
                    onClick={() =>
                      job.run('submitClass', { path, body }, reload, e => {
                        if (e.code !== 'resource.invalid_state') return false;
                        job.notify(
                          'Kiểm tra lại bản nháp. Lớp cần ít nhất một bài hợp lệ để gửi duyệt.'
                        );
                        return true;
                      })
                    }
                  >
                    Gửi duyệt
                  </button>
                )}
              {manage && open && (
                <button
                  disabled={job.busy || (c.gate !== 'Open' && !c.lessons)}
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
              {manage &&
                !['Hidden', 'Archived'].includes(c.effectiveState) &&
                c.joinMode === 'Code' && (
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
            </div>
          </section>
          {open && <LessonDiscussions classId={c.classId} />}
        </>
      )}
      <Status job={job} />
    </>
  );
}
function Roster({ classId }: { classId: string }) {
  const job = useCommand(),
    [rev, set] = useState(0),
    [q, search] = useState(''),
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
      {import.meta.env.MODE !== 'mock' && (
        <section className="paper">
          <h2>Học viên đã loại</h2>
          <List
            id="listRemovedLearners"
            input={{ path: { classId } }}
            empty="Chưa có học viên bị loại."
            render={r => (
              <div
                className="bar"
                key={r.learnerId}
              >
                <b>{r.displayName}</b>
                <button
                  disabled={job.busy}
                  onClick={() => decide(r.learnerId, r.stamp, 'AllowRejoin')}
                >
                  Cho phép ghi danh lại
                </button>
              </div>
            )}
          />
          <small>
            Học viên cần ghi danh lại để tiếp tục từ tiến độ đã lưu.
          </small>
        </section>
      )}
      {import.meta.env.MODE === 'mock' && removed && (
        <button
          onClick={() =>
            decide(removed.learnerId, removed.stamp, 'AllowRejoin')
          }
        >
          Cho phép ghi danh lại
        </button>
      )}
      <section className="paper sand taped">
        <h2>
          <SkillArt kind="Bell" />
          Yêu cầu ghi danh.
        </h2>
        <List
          id="listEnrollmentRequests"
          refreshWhileVisible
          empty="Không có yêu cầu đang chờ."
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
      </section>
      <section className="paper">
        <div className="bar">
          <h2>
            <SkillArt kind="Friends" />
            Học viên trong lớp.
          </h2>
          <Search
            label="Tìm tên học viên"
            onSearch={search}
          />
        </div>
        <List
          id="listClassLearners"
          refreshWhileVisible
          empty="Chưa có học viên phù hợp."
          input={{ path: { classId }, query: { q } }}
          render={r => (
            <div
              className="bar"
              key={r.learnerId}
            >
              <div className="byline">
                <Avatar
                  name={r.displayName}
                  src={r.avatarUrl}
                />
                <div>
                  <b>{r.displayName}</b>
                  <small>
                    {r.lastClassActivityAt
                      ? 'Lần học gần nhất · ' +
                        new Date(r.lastClassActivityAt).toLocaleString('vi')
                      : 'Chưa học'}
                  </small>
                </div>
              </div>
              <div>
                <b>
                  {r.completedLessons}/{r.totalLessons} bài ·{' '}
                  {Math.round(r.progressPct)}%
                </b>
                <progress
                  max="100"
                  value={r.progressPct}
                  aria-label={'Tiến độ của ' + r.displayName}
                />
              </div>
              <button onClick={() => decide(r.learnerId, r.stamp, 'Remove')}>
                Loại khỏi lớp
              </button>
            </div>
          )}
        />
      </section>
    </div>
  );
}
