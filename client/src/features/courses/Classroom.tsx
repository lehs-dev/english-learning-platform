import { useState } from 'react';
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
      open={(mode: string) => go('/' + mode)}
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
export function Directory({ page, id }: { page: string; id?: string }) {
  const [q, set] = useState(''),
    { user } = useAccount(),
    teachers = page === 'giao-vien';
  const detail = useQuery(
    'getTeacher',
    teachers && id ? { path: { teacherId: id } } : null
  );
  return (
    <section className="sheet">
      <div className="bar">
        <a href="#/khoa-hoc">Tìm lớp</a>
        <a href="#/giao-vien">Giảng viên</a>
        {user?.nextStep === 'Learn' && <a href="#/enrolled">Lớp của tôi</a>}
      </div>
      {page === 'enrolled' ? (
        <List
          id="listEnrollments"
          input={{}}
          render={e => (
            <a
              key={e.enrollmentId}
              href={'#/khoa-hoc/' + e.classId}
            >
              Lớp {e.classId} · {states[e.state]}
            </a>
          )}
        />
      ) : !teachers && id ? (
        <Detail classId={id} />
      ) : (
        <>
          <Remote data={detail}>
            {t => (
              <div>
                <h1>{t.displayName}</h1>
                <p>{t.education}</p>
                <p>{t.bio}</p>
              </div>
            )}
          </Remote>
          <Search
            label={teachers && !id ? 'Tên giảng viên' : 'Tên lớp'}
            onSearch={set}
          />
          {teachers && !id ? (
            <List
              id="listTeachers"
              input={{ query: { q } }}
              render={t => (
                <a
                  key={t.teacherId}
                  href={'#/giao-vien/' + t.teacherId}
                >
                  <h2>{t.displayName}</h2>
                  {t.education} · {t.openClasses} lớp đang mở
                </a>
              )}
            />
          ) : (
            <List
              id="listClasses"
              input={{ query: { q, teacherId: id } }}
              render={c => (
                <article key={c.classId}>
                  <small>
                    {c.minLevel}–{c.maxLevel} · {c.teacherName} · {c.lessons}{' '}
                    bài
                  </small>
                  <h2>{c.title}</h2>
                  <p>{c.description}</p>
                  <a href={'#/khoa-hoc/' + c.classId}>Xem lớp →</a>
                </article>
              )}
            />
          )}
        </>
      )}
    </section>
  );
}
function Detail({ classId }: { classId: string }) {
  const path = { classId },
    data = useQuery('getClass', { path }),
    job = useCommand(),
    { user, can, refresh } = useAccount(),
    [leaving, set] = useState(false);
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
            <h1>{c.title}</h1>
            <a href={'#/giao-vien/' + c.teacherId}>{c.teacherName}</a>
            <p>{c.description}</p>
            <p>
              {c.topicName} · {c.lessons} bài · {c.learners} học viên
            </p>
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
            <Remote data={progress}>
              {p => (
                <>
                  <h2>
                    {p.completed}/{p.total} bài · {p.percent}%
                  </h2>
                  {p.latestLessonId && can('study.learn') && (
                    <a href={lesson(p.latestLessonId)}>Tiếp tục →</a>
                  )}
                  {p.lessons.map(l => (
                    <article
                      className="bar"
                      key={l.lessonId}
                    >
                      <div>
                        <small>
                          {l.sectionTitle} {l.firstCompletedAt && '✓ Đã xong'}{' '}
                          {l.hasNewVersion && '· Có bản mới'}
                        </small>
                        <h2>{l.title}</h2>
                      </div>
                      {can('study.learn') && (
                        <a href={lesson(l.lessonId)}>Mở bài</a>
                      )}
                      <a href={'#/comments/' + classId + '/' + l.lessonId}>
                        Thảo luận
                      </a>
                    </article>
                  ))}
                </>
              )}
            </Remote>
            {e &&
              actions.includes('Leave') &&
              (leaving ? (
                <div
                  role="alertdialog"
                  aria-label="Xác nhận rời lớp"
                >
                  <p>
                    Rời lớp sẽ xóa tiến độ học của bạn trong lớp này. Nếu tham
                    gia lại, bạn sẽ học từ đầu.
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
              ) : (
                <button onClick={() => set(true)}>Rời lớp</button>
              ))}
            <Status job={job} />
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
    <section className="sheet">
      <h2>Thảo luận và hỏi đáp</h2>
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
        input={{ path }}
        render={c => {
          const target = { ...path, commentId: c.commentId },
            expectedStamp = c.stamp,
            a = c.allowedActions;
          return (
            <article
              key={c.commentId}
              style={{ paddingLeft: c.parentId ? 22 : 0 }}
            >
              <b>
                {c.authorName} {c.isQuestion && '· Câu hỏi'}
              </b>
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
