import { Button } from '../../../../shared/ui/Button.jsx';
import { Card } from '../../../../shared/ui/Card.jsx';

export function CourseOutline({
  course,
  editable,
  busy,
  hasChapters,
  setForm,
  outline,
}) {
  return (
    <Card
      title="Giáo trình"
      extra={
        editable && (
          <Button
            primary
            disabled={busy}
            onClick={() => setForm({ type: 'lesson-new' })}
          >
            + Thêm bài học
          </Button>
        )
      }
    >
      {!course.lessons.length && (
        <p>Thêm ít nhất một bài học trước khi gửi duyệt.</p>
      )}
      {(hasChapters || editable) && (
        <details className="teacher-course-chapters">
          <summary>Quản lý chương (tùy chọn)</summary>
          <p className="muted">
            Chương dùng để nhóm các bài học theo chủ đề. Bạn có thể thêm bài học
            trực tiếp vào khóa.
          </p>
          {editable && (
            <Button
              disabled={busy}
              onClick={() => setForm({ type: 'section-new' })}
            >
              + Thêm chương
            </Button>
          )}
          {hasChapters && (
            <div className="academic-list">
              {course.sections.map((section, index) => (
                <article
                  className="academic-comment"
                  key={section.id}
                >
                  <b>{section.title}</b>
                  {section.objective && <p>{section.objective}</p>}
                  {editable && (
                    <div className="v6-actions">
                      <Button
                        disabled={busy}
                        onClick={() =>
                          setForm({ type: 'section-edit', section })
                        }
                      >
                        Sửa chương
                      </Button>
                      <Button
                        disabled={busy || index === 0}
                        onClick={() => outline.moveSection(section, -1)}
                      >
                        ↑ Chuyển chương lên
                      </Button>
                      <Button
                        disabled={busy || index === course.sections.length - 1}
                        onClick={() => outline.moveSection(section, 1)}
                      >
                        ↓ Chuyển chương xuống
                      </Button>
                      <Button
                        danger
                        disabled={busy || section.lessons.length > 0}
                        onClick={() => outline.removeSection(section)}
                      >
                        Xóa chương
                      </Button>
                    </div>
                  )}
                </article>
              ))}
            </div>
          )}
        </details>
      )}
      <div className="teacher-lesson-list">
        {course.lessons.map((lesson, index) => (
          <Lesson
            key={lesson.id}
            {...{
              course,
              lesson,
              index,
              editable,
              busy,
              hasChapters,
              setForm,
              outline,
            }}
          />
        ))}
      </div>
    </Card>
  );
}

function Lesson({
  course,
  lesson,
  index,
  editable,
  busy,
  hasChapters,
  setForm,
  outline,
}) {
  const quiz = lesson.blocks.find(block => block.schemaVersion === 'quiz/1');
  return (
    <article className="teacher-lesson-card">
      <header>
        <h3>
          Bài {index + 1} · {lesson.title}
        </h3>
        {hasChapters && (
          <small>
            {
              course.sections.find(section => section.id === lesson.sectionId)
                ?.title
            }
          </small>
        )}
      </header>
      {editable && (
        <div className="v6-actions teacher-lesson-actions">
          <Button
            disabled={busy}
            onClick={() => setForm({ type: 'text-new', lesson })}
          >
            Thêm bài giảng
          </Button>
          <Button
            disabled={busy}
            onClick={() => setForm({ type: 'media', kind: 'video', lesson })}
          >
            Tải video lên
          </Button>
          <Button
            disabled={busy}
            onClick={() => setForm({ type: 'media', kind: 'audio', lesson })}
          >
            Tải audio lên
          </Button>
          <Button
            primary
            disabled={busy}
            onClick={() =>
              setForm(
                quiz
                  ? {
                      type: 'quiz-edit',
                      lesson,
                      block: quiz,
                      revision: course.revision,
                    }
                  : { type: 'quiz-new', lesson }
              )
            }
          >
            {quiz ? 'Sửa bài tập' : 'Tạo bài tập'}
          </Button>
          <Button
            disabled={busy}
            onClick={() => setForm({ type: 'preview', lesson })}
          >
            Xem trước
          </Button>
        </div>
      )}
      <details>
        <summary>Nội dung bài học</summary>
        {editable && (
          <div className="v6-actions">
            <Button
              disabled={busy}
              onClick={() => setForm({ type: 'lesson-edit', lesson })}
            >
              Sửa bài học
            </Button>
            {course.sections.length > 1 && (
              <Button
                disabled={busy}
                onClick={() => setForm({ type: 'lesson-move', lesson })}
              >
                Chuyển sang chương khác
              </Button>
            )}
            <Button
              disabled={
                busy ||
                course.lessons[index - 1]?.sectionId !== lesson.sectionId
              }
              onClick={() => outline.moveLesson(lesson, -1)}
            >
              ↑ Chuyển lên
            </Button>
            <Button
              disabled={
                busy ||
                course.lessons[index + 1]?.sectionId !== lesson.sectionId
              }
              onClick={() => outline.moveLesson(lesson, 1)}
            >
              ↓ Chuyển xuống
            </Button>
            <Button
              danger
              disabled={busy}
              onClick={() => outline.removeLesson(lesson)}
            >
              Xóa bài học
            </Button>
          </div>
        )}

        {lesson.blocks.map((block, blockIndex) => (
          <LessonBlock
            key={block.id}
            {...{ lesson, block, blockIndex, editable, busy, setForm, outline }}
          />
        ))}
      </details>
    </article>
  );
}

function LessonBlock({
  lesson,
  block,
  blockIndex,
  editable,
  busy,
  setForm,
  outline,
}) {
  return (
    <div className="line">
      <div>
        <b>{block.payload.text ?? block.payload.prompt}</b>
        <small>
          {block.payload.hasVideo
            ? block.payload.mediaKind === 'audio'
              ? 'Âm thanh'
              : 'Video'
            : block.payload.questions
              ? `${block.payload.questions.length} câu trắc nghiệm`
              : block.exercise
                ? 'Bài tập cũ'
                : 'Bài giảng'}
        </small>
      </div>
      {editable && (
        <div className="v6-actions">
          <Button
            disabled={busy || blockIndex === 0}
            onClick={() => outline.moveBlock(lesson, block, -1)}
          >
            ↑ Lên
          </Button>
          <Button
            disabled={busy || blockIndex === lesson.blocks.length - 1}
            onClick={() => outline.moveBlock(lesson, block, 1)}
          >
            ↓ Xuống
          </Button>
          {block.type === 'Instruction' && (
            <>
              <Button
                disabled={busy}
                onClick={() => setForm({ type: 'text-edit', lesson, block })}
              >
                {block.payload.hasVideo ? 'Đổi tên học liệu' : 'Sửa bài giảng'}
              </Button>
              {block.payload.hasVideo && (
                <>
                  <Button
                    disabled={busy}
                    onClick={() =>
                      setForm({ type: 'media', kind: 'video', lesson, block })
                    }
                  >
                    Thay bằng video
                  </Button>
                  <Button
                    disabled={busy}
                    onClick={() =>
                      setForm({ type: 'media', kind: 'audio', lesson, block })
                    }
                  >
                    Thay bằng audio
                  </Button>
                  <Button
                    disabled={busy}
                    onClick={() => outline.detach(block)}
                  >
                    Gỡ tệp media
                  </Button>
                </>
              )}
            </>
          )}
          <Button
            danger
            disabled={busy}
            onClick={() => outline.removeBlock(lesson, block)}
          >
            Xóa nội dung
          </Button>
        </div>
      )}
    </div>
  );
}
