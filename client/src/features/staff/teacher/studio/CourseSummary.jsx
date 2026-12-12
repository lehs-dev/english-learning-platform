import { Button } from '../../../../shared/ui/Button.jsx';
import { Card } from '../../../../shared/ui/Card.jsx';
import {
  studioState,
  studioStateLabel,
  studioCourseRoute,
  relatedVersions,
} from './courseVersions.js';

const studioHelp = {
  Draft:
    'Thêm bài học, tải video hoặc audio và chọn bài tập từ ngân hàng trước khi gửi duyệt.',
  ChangesRequested: 'Chỉnh nội dung theo góp ý rồi gửi lại cho Admin.',
  InReview:
    'Admin đang kiểm tra bài giảng, media và trắc nghiệm. Góp ý sẽ xuất hiện ở đây.',
  Approved:
    'Admin đã duyệt nội dung. Khóa sẽ nhận ghi danh sau khi Admin xuất bản.',
  Published:
    'Học viên có thể tìm và ghi danh vào phiên bản này trong danh mục khóa học.',
  Superseded:
    'Phiên bản này giữ nội dung và kết quả của các lượt ghi danh trước đây.',
  Archived:
    'Phiên bản đã dừng nhận ghi danh. Học viên đã ghi danh có thể tiếp tục học.',
  Hidden: 'Admin đã ẩn phiên bản này khỏi danh mục và tạm dừng truy cập.',
};

export function CourseSummary({
  course,
  editable,
  busy,
  versions,
  publication,
  onEdit,
}) {
  const state = studioState(course);
  const { activeVersion, workingVersion, canClone } = relatedVersions(
    versions,
    course
  );
  const hasLegacyExercises = course.lessons.some(lesson =>
    lesson.blocks.some(
      block => block.exercise && block.schemaVersion !== 'quiz/1'
    )
  );
  return (
    <Card
      title={course.title}
      extra={
        <a
          href="#/teacher/courses"
          className="btn"
        >
          ← Danh sách khóa
        </a>
      }
    >
      <div className="teacher-course-context">
        <span
          className="teacher-course-state"
          data-state={state}
        >
          {studioStateLabel(state)}
        </span>
        <span>
          {course.level} · Phiên bản v{course.versionNumber}
        </span>
        <p>{studioHelp[state]}</p>
        {activeVersion && (
          <a href={studioCourseRoute(activeVersion.id)}>
            Mở bản đang công bố · v{activeVersion.versionNumber} →
          </a>
        )}
        {workingVersion && !editable && (
          <a href={studioCourseRoute(workingVersion.id)}>
            {studioState(workingVersion) === 'Draft'
              ? 'Mở bản nháp'
              : 'Mở bản ' +
                studioStateLabel(studioState(workingVersion)).toLowerCase()}
            {' · v' + workingVersion.versionNumber} →
          </a>
        )}
      </div>
      {course.summary && <p>{course.summary}</p>}
      {course.objective && <p>{course.objective}</p>}
      {course.reviewNote && (
        <p className="v6-error academic-comment-text">
          <strong>Góp ý duyệt</strong>
          {'\n' + course.reviewNote}
        </p>
      )}
      {editable && hasLegacyExercises && (
        <p className="v6-notice">
          Hãy thay bài tập cũ bằng trắc nghiệm từ ngân hàng câu hỏi trước khi
          gửi duyệt.
        </p>
      )}
      <div className="v6-actions">
        {editable && (
          <>
            <Button onClick={onEdit}>Sửa khóa học</Button>
            <Button
              primary
              disabled={busy || !course.lessons.length || hasLegacyExercises}
              onClick={publication.submit}
            >
              Gửi duyệt
            </Button>
            {course.status === 'Draft' && (
              <Button
                danger
                disabled={busy}
                onClick={publication.remove}
              >
                Xóa bản nháp
              </Button>
            )}
          </>
        )}
        {canClone && (
          <Button
            primary
            disabled={busy}
            onClick={publication.clone}
          >
            Tạo bản sửa
          </Button>
        )}
        {course.canArchive && (
          <Button
            disabled={busy}
            onClick={publication.archive}
          >
            Lưu trữ khóa
          </Button>
        )}
      </div>
    </Card>
  );
}
