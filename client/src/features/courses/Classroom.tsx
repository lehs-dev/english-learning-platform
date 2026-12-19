import { Avatar, Heading } from '../../shared/ui/WorkspaceUI';
import {
  ClassCard,
  ClassFacts,
  enrollmentLabels,
} from '../../shared/ui/ClassCard';
import { SkillArt } from '../../shared/ui/SkillArt';
import { levels } from '../learner/Library';
import { useState } from 'react';
import { useVisibleRefresh } from '../../shared/api/useVisibleRefresh';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { useAccount } from '../../shared/api/session';
import { Remote, Status, List, Search, fields } from '../../shared/ui/Remote';
import { go } from '../../shared/navigation/useHashRoute';
import type { Schema } from '../../shared/api/v2';
import LandingPage from '../landing/LandingPage';
export function Welcome() {
  const catalog = useQuery('listClasses', { query: { limit: 4 } });
  return (
    <LandingPage
      open={(mode: string) => {
        location.hash = '/' + mode;
      }}
      catalog={
        catalog.value?.items.map(c => ({
          id: c.classId,
          title: c.title,
          level: c.minLevel + '–' + c.maxLevel,
          teacherName: c.teacherName,
        })) ?? []
      }
      catalogLoading={catalog.loading}
      catalogCount={catalog.value?.items.length === 0 ? 0 : undefined}
      catalogError={catalog.error?.message}
      retryCatalog={catalog.reload}
      discovery
    />
  );
}
const join = { Direct: 'Ghi danh', Approval: 'Gửi yêu cầu', Code: 'Nhập mã' };
const states = {
  Pending: 'Đang chờ duyệt',
  Rejected: 'Đã từ chối',
  Active: 'Đang tham gia',
  Left: 'Đã rời lớp',
  Removed: 'Đã bị loại',
};
function TeacherCard({
  teacher: t,
  detail = false,
}: {
  teacher: Schema['TeacherCard'];
  detail?: boolean;
}) {
  return (
    <section
      className={'paper teacher-card ' + (detail ? 'mint' : 'sand taped')}
    >
      <div className="byline">
        <Avatar
          name={t.displayName}
          src={t.avatarUrl}
        />
        <div>
          <h2>{t.displayName}</h2>
          <small>{t.openClasses} lớp đang mở</small>
        </div>
      </div>
      <p>
        <strong>Học vấn</strong> · {t.education}
      </p>
      {t.bio && <p>{t.bio}</p>}
      {!detail && (
        <a
          className="action"
          href={'#/giao-vien/' + t.teacherId}
        >
          Xem giảng viên →
        </a>
      )}
    </section>
  );
}
function Enrolled({ item: e }: { item: Schema['Enrollment'] }) {
  const info = useQuery(
    'getClass',
    ['Left', 'Removed'].includes(e.state)
      ? null
      : { path: { classId: e.classId } }
  );
  const badge = (
    <div className="bar">
      <b>{states[e.state]}</b>
      <a href={'#/khoa-hoc/' + e.classId}>Xem lớp →</a>
    </div>
  );
  if (info.loading || info.value)
    return (
      <Remote data={info}>
        {c => (
          <ClassCard
            course={c}
            actions={badge}
          />
        )}
      </Remote>
    );
  return (
    <section className="paper">
      <h2>Lớp #{e.classId}</h2>
      {badge}
      <Remote data={info}>{() => null}</Remote>
    </section>
  );
}
export function Directory({ page, id }: { page: string; id?: string }) {
  const [q, set] = useState(''),
    [cefr, filter] = useState<Schema['Level']>(),
    { user } = useAccount(),
    teachers = page === 'giao-vien';
  const detail = useQuery(
    'getTeacher',
    teachers && id ? { path: { teacherId: id } } : null
  );
  const links: Record<string, string> = {
    'khoa-hoc': 'Tìm lớp',
    'giao-vien': 'Giảng viên',
  };
  if (user?.nextStep === 'Learn') links.enrolled = 'Lớp của tôi';
  return (
    <>
      <Heading
        title="Học với giáo viên."
        icon="Teacher"
        tone="peach"
      >
        {Object.entries(links).map(([key, label]) => (
          <a
            key={key}
            aria-current={key === page ? 'page' : undefined}
            href={'#/' + key}
          >
            {label}
          </a>
        ))}
      </Heading>
      {page === 'enrolled' ? (
        <div className="directory-grid">
          <List
            id="listEnrollments"
            refreshWhileVisible
            input={{}}
            empty="Bạn chưa ghi danh lớp nào."
            render={e => (
              <Enrolled
                item={e}
                key={e.enrollmentId}
              />
            )}
          />
        </div>
      ) : !teachers && id ? (
        <Detail classId={id} />
      ) : (
        <>
          <Remote data={detail}>
            {t => (
              <TeacherCard
                teacher={t}
                detail
              />
            )}
          </Remote>
          <section className="paper directory-filter">
            <h2>
              <SkillArt kind={teachers && !id ? 'Friends' : 'Reading'} />
              {id
                ? 'Lớp đang giảng dạy'
                : teachers
                  ? 'Tìm giảng viên'
                  : 'Khám phá lớp học'}
            </h2>
            <Search
              label={teachers && !id ? 'Tên giảng viên' : 'Tên lớp'}
              onSearch={set}
            />
            <select
              aria-label="Trình độ"
              value={cefr ?? ''}
              onChange={e =>
                filter((e.target.value as Schema['Level']) || undefined)
              }
            >
              <option value="">Mọi trình độ</option>
              {levels.map(l => (
                <option key={l}>{l}</option>
              ))}
            </select>
          </section>
          <div className="directory-grid">
            {teachers && !id ? (
              <List
                id="listTeachers"
                input={{ query: { q, cefr } }}
                empty="Không tìm thấy giảng viên phù hợp."
                render={t => (
                  <TeacherCard
                    key={t.teacherId}
                    teacher={t}
                  />
                )}
              />
            ) : (
              <List
                id="listClasses"
                input={{ query: { q, teacherId: id, cefr } }}
                empty="Không tìm thấy lớp phù hợp."
                render={c => (
                  <ClassCard
                    course={c}
                    key={c.classId}
                  />
                )}
              />
            )}
          </div>
        </>
      )}
    </>
  );
}
function Detail({ classId }: { classId: string }) {
  const path = { classId },
    data = useQuery('getClass', { path }),
    job = useCommand(),
    { user, can, refresh } = useAccount(),
    [leaving, set] = useState(false);
  useVisibleRefresh(
    data.reload,
    !!data.value?.enrollment && !job.busy && !leaving
  );
  const progress = useQuery(
    'getClassProgress',
    data.value?.allowedActions.includes('Study') ? { path } : null
  );
  return (
    <Remote data={data}>
      {c => {
        const actions = c.allowedActions,
          e = c.enrollment,
          lesson = (id: string) => '#/study/' + id + '?class=' + classId;
        return (
          <>
            <div className="book-columns">
              <section className="paper graph sky">
                <div className="bar">
                  <h1>{c.title}</h1>
                  <b>
                    {c.minLevel}–{c.maxLevel}
                  </b>
                </div>
                <div className="tabs">
                  <span>{c.topicName}</span>
                  <span>{c.lessons} bài học</span>
                  <span>{enrollmentLabels[c.joinMode]}</span>
                </div>
                <p>{c.description}</p>
                <ClassFacts course={c} />
                <div className="bar enrollment">
                  {!user && <a href="#/login">Đăng nhập để tham gia</a>}
                  {e && <b>{states[e.state]}</b>}
                  {can('class.join') &&
                    actions.some(a =>
                      ['Enroll', 'EnterCode', 'RequestJoin'].includes(a)
                    ) && (
                      <form
                        onSubmit={e => {
                          const get = fields(e);
                          job.run(
                            'enroll',
                            { path, body: { code: get('code') || undefined } },
                            () => data.reload()
                          );
                        }}
                      >
                        {c.joinMode === 'Code' && (
                          <label>
                            Mã vào lớp
                            <input
                              required
                              type="password"
                              name="code"
                              autoComplete="off"
                            />
                          </label>
                        )}
                        <button
                          className="primary"
                          disabled={job.busy}
                        >
                          {join[c.joinMode]}
                        </button>
                      </form>
                    )}
                  {e && actions.includes('Leave') && !leaving && (
                    <button onClick={() => set(true)}>Rời lớp</button>
                  )}
                </div>
                <Status job={job} />
              </section>
              <TeacherCard teacher={c.teacher} />
            </div>
            {e && actions.includes('Leave') && leaving && (
              <div
                className="paper coral"
                role="alertdialog"
                aria-label="Xác nhận rời lớp"
              >
                <p>
                  Rời lớp sẽ xóa tiến độ học của bạn trong lớp này. Nếu tham gia
                  lại, bạn sẽ học từ đầu.
                </p>
                <div className="bar">
                  <button onClick={() => set(false)}>Ở lại</button>
                  <button
                    disabled={job.busy}
                    onClick={() =>
                      job.run(
                        'leaveClass',
                        {
                          path,
                          body: {
                            confirmProgressReset: true,
                            expectedStamp: e.stamp,
                            enrollmentId: e.enrollmentId,
                          },
                        },
                        () => {
                          go('/enrolled');
                          refresh();
                        }
                      )
                    }
                  >
                    Rời lớp và xóa tiến độ
                  </button>
                </div>
              </div>
            )}
            <Remote data={progress}>
              {p => (
                <section className="paper taped">
                  <div className="bar">
                    <h2>
                      <SkillArt kind="Grammar" />
                      Bài học trong lớp
                    </h2>
                    <b>
                      {p.completed}/{p.total} bài · {Math.round(p.percent)}%
                    </b>
                  </div>
                  <progress
                    aria-label="Tiến độ lớp"
                    max={100}
                    value={p.percent}
                  />
                  {!p.lessons.length && (
                    <p>Giảng viên chưa xuất bản bài nào.</p>
                  )}
                  {p.latestLessonId && can('study.learn') && (
                    <a href={lesson(p.latestLessonId)}>
                      {p.lessons.some(
                        l =>
                          l.lessonId === p.latestLessonId && l.firstCompletedAt
                      )
                        ? 'Học lại bài gần nhất →'
                        : 'Tiếp tục →'}
                    </a>
                  )}
                  {p.lessons.map(l => (
                    <article
                      className="slip bar course-lesson"
                      key={l.lessonId}
                    >
                      <strong>{l.sortNo}</strong>
                      <div>
                        <small>
                          {l.sectionTitle} {l.firstCompletedAt && '✓ Đã xong'}{' '}
                          {l.hasNewVersion && '· Có bản mới'}
                        </small>
                        <h2>{l.title}</h2>
                      </div>
                      {can('study.learn') && (
                        <a
                          className="action primary"
                          href={lesson(l.lessonId)}
                        >
                          Mở bài
                        </a>
                      )}
                      <a href={'#/comments/' + classId + '/' + l.lessonId}>
                        Thảo luận
                      </a>
                    </article>
                  ))}
                </section>
              )}
            </Remote>
            <section className="paper sand">
              <div className="bar">
                <h2>
                  <SkillArt kind="Teacher" />
                  Lớp của {c.teacherName}
                </h2>
                <a href={'#/giao-vien/' + c.teacherId}>Xem hồ sơ →</a>
              </div>
              <List
                id="listClasses"
                input={{ query: { teacherId: c.teacherId, limit: 6 } }}
                render={item => {
                  const l = item.classId === classId ? c : item;
                  return (
                    <a
                      className="slip bar"
                      key={l.classId}
                      href={'#/khoa-hoc/' + l.classId}
                    >
                      <b>
                        {l.title}
                        {l.classId === classId && ' · Đang xem'}
                      </b>
                      <small>
                        {l.learners} học viên · {l.lectures} bài giảng ·{' '}
                        {l.videos} video · {l.questions} câu hỏi
                      </small>
                    </a>
                  );
                }}
              />
            </section>
          </>
        );
      }}
    </Remote>
  );
}
export function Comments({
  classId,
  lessonId,
}: {
  classId: string;
  lessonId: string;
}) {
  const [rev, change] = useState(0),
    [parent, set] = useState<Schema['Comment']>(),
    job = useCommand(),
    { user, can } = useAccount();
  const path = { classId, lessonId },
    reload = () => {
      change(v => v + 1);
      set(undefined);
    };
  return (
    <section className="paper taped conversation">
      <div className="bar">
        <h2>
          <SkillArt kind="Messages" />
          Thảo luận và hỏi đáp
        </h2>
        <a
          className="action"
          href={
            user?.accountKind === 'Teacher'
              ? '#/questions/' + classId
              : user?.accountKind === 'Admin'
                ? '#/moderate'
                : '#/khoa-hoc/' + classId
          }
        >
          {user?.accountKind === 'Teacher'
            ? '← Hỏi đáp theo lớp'
            : user?.accountKind === 'Admin'
              ? '← Kiểm duyệt'
              : '← Về lớp'}
        </a>
      </div>
      {can('comment.write') && (
        <form
          onSubmit={e => {
            const get = fields(e),
              form = e.currentTarget;
            job.run(
              'postComment',
              {
                path,
                body: {
                  body: get('body'),
                  parentId: parent?.commentId,
                  isQuestion: !parent && get('question') ? true : undefined,
                },
              },
              () => {
                form.reset();
                reload();
              }
            );
          }}
        >
          {parent && (
            <button
              type="button"
              onClick={() => set(undefined)}
            >
              Trả lời {parent.authorName} ×
            </button>
          )}
          <textarea
            name="body"
            aria-label="Bình luận"
            required
            placeholder="Viết bình luận…"
          />
          {!parent && user?.accountKind === 'Learner' && (
            <label className="option">
              <input
                type="checkbox"
                name="question"
              />
              Đặt câu hỏi
            </label>
          )}
          <button disabled={job.busy}>Gửi bình luận</button>
        </form>
      )}
      <Status job={job} />
      <List
        key={rev}
        id="listComments"
        refreshWhileVisible={!job.busy}
        empty="Chưa có trao đổi nào trong bài học này."
        input={{ path }}
        render={c => {
          const target = { ...path, commentId: c.commentId },
            expectedStamp = c.stamp,
            a = c.allowedActions;
          return (
            <article
              className="slip"
              key={c.commentId}
              data-reply={!!c.parentId}
            >
              <div className="byline">
                <Avatar name={c.authorName} />
                <div>
                  <b>
                    {c.authorName} {c.isQuestion && '· Câu hỏi'}
                  </b>
                  <small>
                    {new Date(c.createdAt).toLocaleString('vi')}
                    {c.state === 'Visible' && c.editedAt && ' · Đã sửa'}
                  </small>
                </div>
              </div>
              <p>
                {c.state === 'Visible'
                  ? c.body
                  : 'Bình luận không còn hiển thị.'}
              </p>
              <div className="bar">
                {can('comment.write') && a.includes('Reply') && (
                  <button onClick={() => set(c)}>Trả lời</button>
                )}
                {a.includes('Edit') && c.authorId === user?.userId && (
                  <button
                    onClick={() => {
                      const body = prompt('Sửa bình luận', c.body ?? '');
                      if (body)
                        job.run(
                          'editComment',
                          { path: target, body: { body, expectedStamp } },
                          reload
                        );
                    }}
                  >
                    Sửa
                  </button>
                )}
                {a.includes('Delete') && c.authorId === user?.userId && (
                  <button
                    onClick={() =>
                      confirm('Xóa bình luận?') &&
                      job.run(
                        'deleteComment',
                        { path: target, stamp: expectedStamp },
                        reload
                      )
                    }
                  >
                    Xóa
                  </button>
                )}
                {a.includes('Hide') &&
                  (can('comment.moderate.own') ||
                    can('comment.moderate.all')) && (
                    <button
                      onClick={() => {
                        const reason = prompt('Lý do ẩn');
                        if (reason)
                          job.run(
                            'hideComment',
                            { path: target, body: { reason, expectedStamp } },
                            reload
                          );
                      }}
                    >
                      Ẩn
                    </button>
                  )}
              </div>
            </article>
          );
        }}
      />
    </section>
  );
}
