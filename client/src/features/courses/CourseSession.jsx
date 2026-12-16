import { useRef, useState } from 'react';
import { requestApi, useRemote } from '../../shared/api/useRemote.js';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import { CourseDiscussion } from '../discussions/CourseDiscussion.jsx';
import { courseHref } from './courseRoutes.js';
import { LessonContentCounts, LessonNavigation } from './LessonOutline.jsx';
import { CompletionResult } from './session/CompletionResult.tsx';
import { LearningActivities } from './session/LearningActivities.tsx';

function useSessionCommands(id, accountId, refresh) {
  const remote = useRemote('/sessions/' + id, accountId);
  const [session, setSession] = useState(null);
  const current = session || remote.value;
  const result = useRemote(
    current?.status === 'Completed' ? '/sessions/' + id + '/result' : null,
    accountId
  );
  const [busy, setBusy] = useState(false);
  const pending = useRef(false);
  const retry = useRef(null);
  const [error, setError] = useState('');

  async function command(path, data = {}) {
    if (pending.current) return;
    pending.current = true;
    setBusy(true);
    setError('');
    try {
      const input = { revision: current.revision, ...data };
      // A retry after an ambiguous response must reuse the original request key.
      const intent = JSON.stringify([path, input]);
      if (retry.current?.intent !== intent)
        retry.current = { intent, requestKey: crypto.randomUUID() };
      const answer = await requestApi(
        '/sessions/' + id + '/' + path,
        { ...input, requestKey: retry.current.requestKey },
        accountId
      );
      setSession(await remote.reload());
      retry.current = null;
      if (path === 'complete') await refresh?.();
      return answer;
    } catch (error) {
      setError(error.message);
      throw error;
    } finally {
      pending.current = false;
      setBusy(false);
    }
  }
  const issue = (...args) => command(...args).catch(() => {});

  return { remote, current, result, busy, error, command, issue };
}

export function CourseSession({
  id,
  account,
  courseId,
  courseTitle,
  lessons,
  refresh,
  restart,
  starting,
  startError,
}) {
  const { remote, current, result, busy, error, command, issue } =
    useSessionCommands(id, account.id, refresh);
  const lesson = lessons?.find(item => item.id === current?.lessonId);
  return (
    <div className="teacher-course-view teacher-course-session">
      <nav
        className="teacher-lesson-breadcrumbs"
        aria-label="Đường dẫn bài học"
      >
        <a href={courseHref(courseId)}>← Về khóa học</a>
      </nav>
      <header className="teacher-lesson-hero">
        {courseTitle && (
          <p className="teacher-session-course-name">{courseTitle}</p>
        )}
        <h1>{current?.lessonTitle || 'Bài học'}</h1>
        {lesson && current?.courseVersionId === courseId && (
          <div className="teacher-lesson-selected-counts">
            <LessonContentCounts item={lesson} />
          </div>
        )}
      </header>
      <LoadState remote={remote} />
      {(error || startError) && (
        <p
          className="study-error"
          role="alert"
        >
          {error || startError}
        </p>
      )}
      {current && (
        <section className="teacher-session-content">
          {current.status === 'Completed' ? (
            <div className="teacher-session-result">
              <LoadState remote={result} />
              {result.value && <CompletionResult result={result.value} />}
              {current.courseVersionId === courseId && (
                <div className="teacher-session-actions">
                  <button
                    className="btn dark"
                    disabled={starting}
                    onClick={() => restart(current.lessonId)}
                  >
                    Học lại bài
                  </button>
                </div>
              )}
            </div>
          ) : current.status === 'Paused' ? (
            <div className="teacher-lesson-surface teacher-session-paused">
              <p>Bài học đã tạm dừng.</p>
              <button
                className="btn dark"
                onClick={() => issue('resume')}
                disabled={busy}
              >
                Tiếp tục bài học
              </button>
            </div>
          ) : current.status === 'Active' ? (
            <>
              <LearningActivities
                session={current}
                busy={busy}
                accountId={account.id}
                onSubmit={(exerciseId, answer) =>
                  command('answers', { exerciseId, answer })
                }
                onAcknowledge={block =>
                  issue('instructions/' + block + '/acknowledge')
                }
                onAssistance={(action, exercise) =>
                  issue('exercises/' + exercise + '/' + action)
                }
              />
              <div className="teacher-session-actions">
                <button
                  className="btn"
                  onClick={() => issue('pause')}
                  disabled={busy}
                >
                  Tạm dừng
                </button>
                <button
                  className="btn dark"
                  onClick={() => issue('complete')}
                  disabled={busy}
                >
                  Hoàn thành bài học
                </button>
              </div>
            </>
          ) : (
            <p className="teacher-lesson-surface">Phiên học đã kết thúc.</p>
          )}
        </section>
      )}
      {current?.courseVersionId === courseId && (
        <LessonNavigation
          versionId={courseId}
          lessonId={current.lessonId}
          lessons={lessons}
        />
      )}
      {current?.lessonId && current.courseVersionId && (
        <div className="teacher-lesson-discussion">
          <CourseDiscussion
            versionId={current.courseVersionId}
            lessonId={current.lessonId}
            accountId={account.id}
          />
        </div>
      )}
    </div>
  );
}
