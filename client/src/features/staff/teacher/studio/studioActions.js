import { selectVersion } from './courseVersions.js';

export const courseRoot = '/studio/courses';

export function studioActions({
  accountId,
  course,
  run,
  refresh,
  closeForm,
  setConfirmation,
}) {
  const courseId = course?.id;
  const path = courseRoot + '/' + courseId;
  const finish = async () => {
    await refresh();
    closeForm();
  };
  const openVersion = async value => {
    await finish();
    selectVersion(value.id);
  };

  const edit = (action, values, after = finish) =>
    run(
      '/teacher/demo/courses/' + courseId,
      { action, revision: course.revision, ...values },
      after
    );
  const closeConfirmation = () => setConfirmation(null);
  const afterConfirmation = async () => {
    closeConfirmation();
    await finish();
  };
  const confirmRemoval = (
    title,
    message,
    action,
    values,
    after = afterConfirmation
  ) =>
    setConfirmation({
      title,
      message,
      confirmLabel: title,
      danger: true,
      onConfirm: () => edit(action, values, after),
    });
  function reorder(url, items, itemId, offset) {
    const ids = items.map(item => item.id);
    const index = ids.indexOf(itemId);
    const adjacent = index + offset;
    if (index < 0 || adjacent < 0 || adjacent >= ids.length) return;
    [ids[index], ids[adjacent]] = [ids[adjacent], ids[index]];
    run(url, { revision: course.revision, ids }, finish);
  }
  const moveLesson = (lesson, offset) =>
    reorder(
      `${path}/sections/${lesson.sectionId}/lessons/reorder`,
      course.lessons.filter(row => row.sectionId === lesson.sectionId),
      lesson.id,
      offset
    );

  const publication = {
    submit: () =>
      run(
        path + '/submit',
        { revision: course.revision },
        refresh,
        'Đã gửi kiểm duyệt.'
      ),
    clone: () =>
      run(
        path + '/clone',
        { revision: course.revision },
        openVersion,
        'Đã tạo bản sửa từ khóa công bố.'
      ),
    remove: () =>
      confirmRemoval(
        'Xóa bản nháp',
        'Xóa bản nháp này và toàn bộ nội dung bên trong?',
        'delete-course',
        {},
        async () => {
          await afterConfirmation();
          location.hash = '/teacher/courses';
        }
      ),
    archive: () =>
      setConfirmation({
        title: 'Lưu trữ khóa',
        message:
          'Học viên đã ghi danh có thể tiếp tục học. Khóa sẽ ngừng nhận ghi danh mới.',
        confirmLabel: 'Lưu trữ',
        onConfirm: () =>
          run(
            path + '/archive',
            { revision: course.revision },
            afterConfirmation,
            'Đã lưu trữ khóa học.'
          ),
      }),
  };

  const outline = {
    moveLesson,
    moveSection: (section, offset) =>
      reorder(path + '/sections/reorder', course.sections, section.id, offset),
    moveBlock: (lesson, block, offset) =>
      reorder(
        path + '/lessons/' + lesson.id + '/blocks/reorder',
        lesson.blocks,
        block.id,
        offset
      ),
    removeSection: section =>
      confirmRemoval(
        'Xóa chương',
        'Xóa chương trống này khỏi bản nháp?',
        'delete-section',
        {
          sectionId: section.id,
        }
      ),
    removeLesson: lesson =>
      confirmRemoval(
        'Xóa bài học',
        'Xóa bài học này và các bài tập bên trong?',
        'delete-lesson',
        {
          lessonId: lesson.id,
        }
      ),
    removeBlock: (lesson, block) =>
      confirmRemoval(
        'Xóa nội dung',
        'Xóa nội dung này khỏi bản nháp?',
        block.type === 'Instruction' ? 'delete-instruction' : 'delete-exercise',
        { lessonId: lesson.id, blockId: block.id }
      ),
    detach: block =>
      run(
        `${path}/video/${block.id}/detach`,
        { expectedAccountId: accountId, revision: course.revision },
        finish
      ),
  };

  const save = {
    media: (url, values) =>
      run(url, values, finish, 'Đã gắn học liệu vào bài học.'),
    quiz: (form, values) =>
      run(
        `/teacher/demo/courses/${courseId}/lessons/${form.lesson.id}/quiz${form.block ? '/' + form.block.id : ''}`,
        { ...values, revision: form.revision ?? course.revision },
        finish
      ),
    instruction: (form, values) =>
      form.block
        ? edit('edit-instruction', {
            prompt: values.text,
            requiresAcknowledgment: form.block.requiresAcknowledgment,
            lessonId: form.lesson.id,
            blockId: form.block.id,
          })
        : run(
            `${path}/lessons/${form.lesson.id}/instruction-blocks`,
            { ...values, revision: course.revision },
            finish
          ),
    section: (form, values) =>
      run(
        path +
          '/sections' +
          (form.section ? '/' + form.section.id + '/rename' : ''),
        { ...values, revision: course.revision },
        finish
      ),
    moveLesson: (form, values) =>
      run(
        `${path}/lessons/${form.lesson.id}/move`,
        { ...values, revision: course.revision },
        finish
      ),
    course: (form, values) =>
      form.type === 'course-new'
        ? run(
            courseRoot,
            values,
            openVersion,
            'Đã tạo bản nháp. Bạn có thể thêm bài học ngay.'
          )
        : edit('edit-course', values),
    lesson: (form, values) =>
      run(
        path + '/lessons' + (form.lesson ? '/' + form.lesson.id + '/edit' : ''),
        {
          ...values,
          sectionId: values.sectionId || null,
          revision: course.revision,
        },
        finish
      ),
  };
  return { publication, outline, save };
}
