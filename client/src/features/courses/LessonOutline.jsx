import { courseHref } from './courseRoutes.js';

export function LessonContentCounts({ item, id }) {
  return (
    <span
      className="teacher-lesson-counts"
      id={id}
    >
      {item.quizCount} bài test · {item.videoCount} video · {item.audioCount}{' '}
      audio
    </span>
  );
}

export function LessonOutline({
  details,
  versionId,
  lessonId,
  enrolled,
  completed,
}) {
  return (
    <section className="teacher-lesson-surface">
      <div className="teacher-lesson-outline-heading">
        <h2>Giáo trình khóa học</h2>
        <p className="teacher-course-totals">
          {details.lessonCount} bài học · <LessonContentCounts item={details} />
        </p>
      </div>
      <ol
        className="teacher-lesson-outline"
        role="list"
      >
        {details.lessons.map((lesson, index) => (
          <OutlineItem
            key={lesson.id}
            {...{ lesson, index, enrolled, versionId }}
            current={lesson.id === lessonId}
            completed={completed.has(lesson.id)}
          />
        ))}
      </ol>
    </section>
  );
}

function OutlineItem({
  lesson,
  index,
  enrolled,
  versionId,
  current,
  completed,
}) {
  const title = `Bài ${index + 1} · ${lesson.title}`;
  const statusId = completed ? `teacher-lesson-status-${lesson.id}` : undefined;
  const countsId = `teacher-lesson-counts-${lesson.id}`;
  const content = (
    <>
      <span
        className="teacher-lesson-index"
        aria-hidden="true"
      >
        {index + 1}
      </span>
      <span className="teacher-lesson-outline-title">
        <strong>{lesson.title}</strong>
        <LessonContentCounts
          item={lesson}
          id={countsId}
        />
      </span>
      {completed && (
        <span
          className="teacher-lesson-done"
          id={statusId}
        >
          Đã hoàn thành
        </span>
      )}
    </>
  );
  return (
    <li>
      {enrolled ? (
        <a
          href={courseHref(versionId, lesson.id)}
          aria-label={title}
          aria-describedby={statusId ? `${countsId} ${statusId}` : countsId}
          aria-current={current ? 'page' : undefined}
        >
          {content}
          <span
            className="teacher-lesson-arrow"
            aria-hidden="true"
          >
            ↗
          </span>
        </a>
      ) : (
        <div>{content}</div>
      )}
    </li>
  );
}

export function LessonNavigation({ versionId, lessonId, lessons }) {
  const index = lessons?.findIndex(lesson => lesson.id === lessonId) ?? -1;
  if (index < 0 || lessons.length < 2) return null;
  const previous = lessons[index - 1];
  const next = lessons[index + 1];
  const path = item => courseHref(versionId, item.id);
  return (
    <nav
      className="teacher-lesson-neighbors"
      aria-label="Điều hướng bài học"
    >
      {previous && (
        <a
          className="teacher-lesson-previous"
          href={path(previous)}
          aria-label={`Bài trước · ${previous.title}`}
        >
          <span aria-hidden="true">←</span>
          <div>
            <small>Bài trước</small>
            <strong>{previous.title}</strong>
          </div>
        </a>
      )}
      {next && (
        <a
          className="teacher-lesson-next"
          href={path(next)}
          aria-label={`Bài tiếp theo · ${next.title}`}
        >
          <div>
            <small>Bài tiếp theo</small>
            <strong>{next.title}</strong>
          </div>
          <span aria-hidden="true">→</span>
        </a>
      )}
    </nav>
  );
}
