import { dateTimeFormatter } from '../../shared/formatting/dateTime.js';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import { courseHref } from './courseRoutes.js';

export function EnrollmentPanel({
  enrollment,
  enrollmentId,
  progress,
  enroll,
  start,
  busy,
  versionId,
  lessonId,
}) {
  const title = enrollmentId ? 'Tiến độ khóa học' : 'Ghi danh khóa học';
  const { summary, lessonProgress } = progress;
  const currentEnrollment = enrollment.value?.enrollment;
  const pinned = enrollment.value?.pinnedEnrollment;
  const openLessonSession = lessonProgress?.openSessionId;
  const progressSummary = summary.value;

  return (
    <aside
      className="teacher-lesson-surface teacher-lesson-enrollment"
      aria-label={title}
    >
      <h2>{title}</h2>
      <LoadState remote={summary} />
      {progressSummary && (
        <>
          {progressSummary.totalLessons > 0 && (
            <progress
              aria-label="Tiến độ khóa học"
              value={progressSummary.completedLessons}
              max={progressSummary.totalLessons}
            />
          )}
          <p>
            {progressSummary.completedLessons}/{progressSummary.totalLessons}{' '}
            bài hoàn thành
            {progressSummary.firstCompletedAt &&
              ` · Hoàn thành khóa ngày ${dateTimeFormatter.format(new Date(progressSummary.firstCompletedAt))}`}
          </p>
        </>
      )}
      {pinned && (
        <a
          className="btn dark"
          href={courseHref(pinned.courseVersionId)}
        >
          Mở khóa đã ghi danh →
        </a>
      )}
      {currentEnrollment?.status === 'Withdrawn' && !pinned && (
        <p>Ghi danh này đã được hủy.</p>
      )}
      {enrollment.value && !currentEnrollment && !pinned && (
        <button
          className="btn dark"
          onClick={enroll}
          disabled={busy}
        >
          Ghi danh →
        </button>
      )}
      {lessonId && enrollmentId && (
        <div className="teacher-lesson-action-stack">
          {openLessonSession ? (
            <a
              className="btn dark"
              href={courseHref(versionId, lessonId, openLessonSession)}
            >
              Tiếp tục bài học →
            </a>
          ) : (
            <button
              className="btn dark"
              onClick={() => start(lessonId)}
              disabled={busy}
            >
              {lessonProgress?.isCompleted ? 'Học lại bài' : 'Mở bài học'} →
            </button>
          )}
          {lessonProgress?.lastSessionId && (
            <a
              className="btn"
              href={courseHref(
                versionId,
                lessonId,
                lessonProgress.lastSessionId
              )}
            >
              Kết quả gần nhất
            </a>
          )}
        </div>
      )}
    </aside>
  );
}
