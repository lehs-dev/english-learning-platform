import { useState } from 'react';
import {
  courseLevels,
  courseSkills,
  courseTopics,
} from '../../../courses/courseMetadata.js';
import { Button } from '../../../../shared/ui/Button.jsx';

export function TeacherCourseForm({ course, busy, onCancel, onSave }) {
  const [values, setValues] = useState(() => ({
    title: course?.title ?? '',
    level: course?.level ?? 'A1',
    summary: course?.summary ?? '',
    objective: course?.objective ?? '',
    topics: course?.topics?.map(topic => topic.slug) ?? [],
  }));
  const maxTopics = 3;
  const tagGroups = [
    ['Kỹ năng', courseSkills],
    ['Chủ đề', courseTopics],
  ];
  const set = (key, value) =>
    setValues(previous => ({ ...previous, [key]: value }));

  function toggleTag(value) {
    setValues(previous => {
      const topics = previous.topics;
      if (topics.includes(value))
        return { ...previous, topics: topics.filter(topic => topic !== value) };
      return topics.length < maxTopics
        ? { ...previous, topics: [...topics, value] }
        : previous;
    });
  }

  return (
    <form
      className="teacher-course-form"
      aria-busy={busy}
      onSubmit={event => {
        event.preventDefault();
        if (!busy && values.title.trim()) onSave(values);
      }}
    >
      {!course && (
        <p>
          Sau khi lưu bản nháp, bạn có thể thêm bài học và gửi khóa cho Admin
          duyệt.
        </p>
      )}
      <div className="teacher-course-fields">
        <label>
          Tên khóa học
          <input
            required
            maxLength={160}
            disabled={busy}
            value={values.title}
            placeholder="Ví dụ Giao tiếp tiếng Anh khi đi du lịch"
            onChange={event => set('title', event.target.value)}
          />
        </label>
        <label>
          Trình độ
          <select
            aria-label="Trình độ"
            required
            disabled={busy}
            value={values.level}
            onChange={event => set('level', event.target.value)}
          >
            {courseLevels.map(level => (
              <option key={level}>{level}</option>
            ))}
          </select>
        </label>
        <label className="teacher-course-wide">
          Tóm tắt
          <textarea
            rows={2}
            maxLength={2000}
            disabled={busy}
            value={values.summary}
            placeholder="Giới thiệu ngắn nội dung và đối tượng học."
            onChange={event => set('summary', event.target.value)}
          />
        </label>
        <label className="teacher-course-wide">
          Mục tiêu học tập
          <textarea
            rows={2}
            maxLength={1000}
            disabled={busy}
            value={values.objective}
            placeholder="Học viên có thể làm được gì sau khóa học?"
            onChange={event => set('objective', event.target.value)}
          />
        </label>
      </div>
      <div className="teacher-course-tags">
        <div className="teacher-course-tags-heading">
          <strong>Nhãn tìm kiếm</strong>
          <span aria-live="polite">
            Đã chọn {values.topics.length}/{maxTopics}
          </span>
        </div>
        {tagGroups.map(([label, tags]) => (
          <fieldset
            key={label}
            disabled={busy}
          >
            <legend>{label}</legend>
            <div>
              {tags.map(tag => {
                const checked = values.topics.includes(tag.value);
                return (
                  <label key={tag.value}>
                    <input
                      type="checkbox"
                      checked={checked}
                      disabled={!checked && values.topics.length >= maxTopics}
                      onChange={() => toggleTag(tag.value)}
                    />
                    {tag.title}
                  </label>
                );
              })}
            </div>
          </fieldset>
        ))}
      </div>
      <div className="teacher-course-form-actions">
        <Button
          onClick={onCancel}
          disabled={busy}
        >
          Hủy
        </Button>
        <Button
          primary
          type="submit"
          disabled={busy || !values.title.trim()}
        >
          {busy ? 'Đang lưu…' : course ? 'Lưu thay đổi' : 'Tạo bản nháp'}
        </Button>
      </div>
    </form>
  );
}
