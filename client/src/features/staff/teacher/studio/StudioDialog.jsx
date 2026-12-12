import { QuizComposer } from '../../../../TeacherQuestions';
import { DraftPreview } from '../../../../app/DraftPreview';
import { StudioMediaForm } from '../../../../app/StudioMediaForm';
import { Form, Modal, f } from '../../../../v6/ui';
import { TeacherCourseForm } from './TeacherCourseForm';

export function StudioDialog({
  form,
  course,
  busy,
  error,
  hasChapters,
  accountId,
  save,
  closeForm,
}) {
  return (
    <Modal
      title={
        {
          'course-new': 'Tạo khóa học',
          'course-edit': 'Sửa khóa học',
          'lesson-new': 'Thêm bài học',
          'lesson-edit': 'Sửa bài học',
          'quiz-new': 'Tạo bài tập',
          'quiz-edit': 'Sửa bài tập',
          'text-new': 'Thêm bài giảng',
          'text-edit': form.block?.payload.hasVideo
            ? 'Đổi tên học liệu'
            : 'Sửa bài giảng',
          preview: 'Xem trước bài học',
          media: form.kind === 'audio' ? 'Tải audio lên' : 'Tải video lên',
          'section-new': 'Thêm chương',
          'section-edit': 'Sửa chương',
          'lesson-move': 'Chuyển bài giữa các chương',
        }[form.type]
      }
      close={() => {
        if (!busy) closeForm();
      }}
    >
      {error && (
        <p
          role="alert"
          className="v6-error"
        >
          {error}
        </p>
      )}
      <StudioEditor
        {...{ form, course, busy, hasChapters, accountId, save, closeForm }}
      />
    </Modal>
  );
}

function StudioEditor({
  form,
  course,
  busy,
  hasChapters,
  accountId,
  save,
  closeForm,
}) {
  switch (form.type) {
    case 'media':
      return (
        <StudioMediaForm
          accountId={accountId}
          versionId={course.id}
          revision={course.revision}
          blockId={form.block?.id}
          lessonId={form.block ? undefined : form.lesson.id}
          kind={form.kind}
          replace={Boolean(form.block?.payload.hasVideo)}
          busy={busy}
          onAttach={save.media}
          showAvailability
        />
      );
    case 'preview':
      return (
        <DraftPreview
          target={{
            courseId: course.id,
            lessonId: form.lesson.id,
            revision: course.revision,
          }}
          onClose={closeForm}
          onUnauthorized={closeForm}
        />
      );
    case 'quiz-new':
    case 'quiz-edit':
      return (
        <QuizComposer
          accountId={accountId}
          busy={busy}
          currentQuiz={form.block?.payload}
          defaultTitle={form.lesson.title}
          onSave={values => save.quiz(form, values)}
        />
      );
    case 'text-new':
    case 'text-edit':
      return (
        <Form
          busy={busy}
          initial={
            form.block && {
              text: form.block.payload.text,
            }
          }
          fields={
            form.block?.payload.hasVideo
              ? [
                  {
                    ...f('Tên học liệu', 'text', 'text', null, true),
                    maxLength: 160,
                  },
                ]
              : [
                  {
                    ...f('Nội dung bài giảng', 'text', 'textarea', null, true),
                    maxLength: 4000,
                  },
                ]
          }
          onSave={values => save.instruction(form, values)}
        />
      );
    case 'section-new':
    case 'section-edit':
      return (
        <Form
          busy={busy}
          initial={form.section ?? {}}
          fields={[
            { ...f('Tên chương', 'title', 'text', null, true), maxLength: 160 },
            { ...f('Mục tiêu', 'objective', 'textarea'), maxLength: 1000 },
          ]}
          onSave={values => save.section(form, values)}
        />
      );
    case 'lesson-move':
      return (
        <Form
          busy={busy}
          fields={[
            f(
              'Chương mới',
              'sectionId',
              'select',
              course.sections
                .filter(section => section.id !== form.lesson.sectionId)
                .map(section => ({ value: section.id, title: section.title })),
              true
            ),
          ]}
          onSave={values => save.moveLesson(form, values)}
        />
      );
    case 'course-new':
    case 'course-edit':
      return (
        <TeacherCourseForm
          busy={busy}
          key={form.type}
          course={form.type === 'course-edit' ? course : null}
          onCancel={closeForm}
          onSave={values => save.course(form, values)}
        />
      );
    case 'lesson-new':
    case 'lesson-edit':
      return (
        <Form
          busy={busy}
          key={form.type}
          initial={
            form.lesson && {
              title: form.lesson.title,
              instruction: form.lesson.blocks.find(
                block => block.type === 'Instruction'
              )?.payload.text,
            }
          }
          fields={[
            {
              ...f('Tên bài học', 'title', 'text', null, true),
              maxLength: 160,
            },
            {
              ...f('Hướng dẫn', 'instruction', 'textarea', null, true),
              maxLength: 4000,
            },
            ...(!form.lesson && hasChapters
              ? [
                  f(
                    'Chương (tùy chọn)',
                    'sectionId',
                    'select',
                    course.sections.map(section => ({
                      value: section.id,
                      title: section.title,
                    }))
                  ),
                ]
              : []),
          ]}
          onSave={values => save.lesson(form, values)}
        />
      );
    default:
      return null;
  }
}
