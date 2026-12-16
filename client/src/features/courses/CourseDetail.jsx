import { LoadState } from '../../shared/ui/LoadState.jsx';
import { CourseDiscussion } from '../discussions/CourseDiscussion.jsx';
import { courseHref, isRouteId, teacherHref } from './courseRoutes.js';
import { CourseSession } from './CourseSession.jsx';
import { EnrollmentPanel } from './EnrollmentPanel.jsx';
import {
  LessonContentCounts,
  LessonNavigation,
  LessonOutline,
} from './LessonOutline.jsx';
import { useEnrollment } from './useEnrollment.js';

export function CourseDetail({
  id,
  lessonId,
  sessionId,
  account,
  onLogin,
  refresh,
}) {
  const sessionOpen = Boolean(account && isRouteId(sessionId));
  const {
    course,
    enrollment,
    enrollmentId,
    progress,
    enroll,
    start,
    busy,
    error,
    notice,
  } = useEnrollment(id, account, lessonId, sessionOpen);

  if (sessionOpen)
    return (
      <CourseSession
        key={sessionId}
        id={sessionId}
        account={account}
        refresh={refresh}
        courseId={id}
        courseTitle={course.value?.title}
        lessons={course.value?.lessons}
        restart={start}
        starting={busy}
        startError={error}
      />
    );

  const details = course.value;
  const selected = details?.lessons.find(lesson => lesson.id === lessonId);
  if (!account)
    return (
      <GuestCoursePreview
        course={course}
        onLogin={onLogin}
      />
    );

  return (
    <div className="teacher-course-view">
      <nav
        className="teacher-lesson-breadcrumbs"
        aria-label="Đường dẫn khóa học"
      >
        <a href="#/khoa-hoc">← Danh mục</a>
        {selected && (
          <>
            <span aria-hidden="true">/</span>
            <a href={courseHref(id)}>{details.title}</a>
          </>
        )}
      </nav>
      <header className="teacher-lesson-hero">
        {details && (
          <ul
            className="teacher-lesson-meta"
            aria-label="Thông tin khóa học"
          >
            <li>Trình độ {details.level}</li>
            {details.estimatedMinutes > 0 && (
              <li>Thời lượng dự kiến · {details.estimatedMinutes} phút</li>
            )}
          </ul>
        )}
        <h1>{selected?.title || details?.title || 'Khóa học'}</h1>
        {selected && (
          <div className="teacher-lesson-selected-counts">
            <LessonContentCounts item={selected} />
          </div>
        )}
        {details?.summary && !selected && <p>{details.summary}</p>}

        <TeacherByline details={details} />
      </header>
      <LoadState remote={course} />
      <LoadState remote={enrollment} />
      {notice && (
        <p
          role="status"
          className="teacher-lesson-notice"
        >
          {notice}
        </p>
      )}
      {error && (
        <p
          role="alert"
          className="study-error"
        >
          {error}
        </p>
      )}
      {details && (
        <div className="teacher-lesson-layout">
          <div className="teacher-lesson-main">
            {!selected && <Objective details={details} />}
            <LessonOutline
              {...{ details, lessonId }}
              versionId={id}
              enrolled={Boolean(enrollmentId)}
              completed={progress.completed}
            />
            {selected && enrollmentId && (
              <LessonNavigation
                versionId={id}
                lessonId={lessonId}
                lessons={details.lessons}
              />
            )}
          </div>

          <EnrollmentPanel
            {...{ enrollment, enrollmentId, progress, enroll, start, busy }}
            versionId={id}
            lessonId={selected?.id}
          />
        </div>
      )}
      {selected && enrollmentId && (
        <div className="teacher-lesson-discussion">
          <CourseDiscussion
            key={selected.id}
            versionId={id}
            lessonId={selected.id}
            accountId={account.id}
          />
        </div>
      )}
    </div>
  );
}

function TeacherByline({ details }) {
  if (!details?.teacherId) return null;
  return (
    <div className="teacher-lesson-byline">
      <span>Giảng viên</span>
      <a href={teacherHref(details.teacherId)}>
        {details.teacherName || 'Xem hồ sơ'}
      </a>
    </div>
  );
}

function Objective({ details }) {
  if (!details.objective) return null;
  return (
    <section className="teacher-lesson-surface">
      <h2>Mục tiêu học tập</h2>
      <p className="teacher-lesson-objective">{details.objective}</p>
    </section>
  );
}

function GuestCoursePreview({ course, onLogin }) {
  const details = course.value;
  return (
    <div className="teacher-course-view guest-course-view">
      <nav
        className="teacher-lesson-breadcrumbs"
        aria-label="Đường dẫn khóa học"
      >
        <a href="#/khoa-hoc">← Danh mục khóa học</a>
      </nav>
      <header className="teacher-lesson-hero">
        {details?.level && (
          <ul className="teacher-lesson-meta">
            <li>Trình độ {details.level}</li>
          </ul>
        )}
        <h1>{details?.title || 'Khóa học'}</h1>
        {details?.summary && <p>{details.summary}</p>}

        <TeacherByline details={details} />
      </header>
      <LoadState remote={course} />
      {details && (
        <div className="teacher-lesson-layout guest-course-layout">
          <aside
            className="teacher-lesson-surface teacher-lesson-enrollment"
            aria-label="Ghi danh khóa học"
          >
            <h2>Bắt đầu học</h2>
            {details.estimatedMinutes > 0 && (
              <p>
                Thời lượng dự kiến{' '}
                <strong>{details.estimatedMinutes} phút</strong>
              </p>
            )}
            <p>Ghi danh để mở các bài học và lưu tiến độ.</p>
            <button
              type="button"
              className="btn dark"
              onClick={onLogin}
            >
              Đăng nhập để ghi danh <span aria-hidden="true">→</span>
            </button>
          </aside>
          <div className="teacher-lesson-main">
            <Objective details={details} />
            <section className="teacher-lesson-surface">
              <div className="teacher-lesson-outline-heading">
                <h2>Giáo trình khóa học</h2>
                <span>{details.lessons.length} bài học</span>
              </div>
              <ol
                className="teacher-lesson-outline"
                role="list"
              >
                {details.lessons.map((item, index) => (
                  <li key={item.id}>
                    <div>
                      <span
                        className="teacher-lesson-index"
                        aria-hidden="true"
                      >
                        {index + 1}
                      </span>
                      <strong>{item.title}</strong>
                    </div>
                  </li>
                ))}
              </ol>
            </section>
          </div>
        </div>
      )}
    </div>
  );
}
