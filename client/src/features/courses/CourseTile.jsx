import { courseHref } from './courseRoutes.js';
import { SkillArt } from '../../shared/ui/SkillArt.jsx';

export function CourseTile({ course, enrolled }) {
  const state =
    course.status === 'Active' && course.isCompleted
      ? 'Completed'
      : course.status;
  const status =
    enrolled &&
    {
      Active: 'Đang học',
      Completed: 'Đã hoàn thành',
      Withdrawn: 'Đã hủy ghi danh',
    }[state];
  return (
    <a
      className="course-hub__course"
      data-level={course.level}
      href={courseHref(enrolled ? course.courseVersionId : course.id)}
    >
      <div className="course-hub__course-meta">
        <span
          className="course-hub__level"
          aria-label={`Trình độ ${course.level}`}
        >
          {course.level}
        </span>
        {status && (
          <span
            className="course-hub__chip"
            data-status={state}
          >
            {status}
          </span>
        )}
        <SkillArt kind="Teacher" />
      </div>
      <div className="course-hub__course-body">
        <h3>{course.title}</h3>
        {course.teacherName && <p>{course.teacherName}</p>}
        <span
          className="course-hub__course-link"
          aria-hidden="true"
        >
          {enrolled ? 'Mở khóa học' : 'Xem khóa học'} <span>→</span>
        </span>
      </div>
    </a>
  );
}
