import { useState } from 'react';
import { useRemote } from '../../shared/api/useRemote.js';
import { searchKey } from '../../shared/formatting/searchKey.js';
import { SearchField } from '../../shared/ui/SearchField.jsx';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import { teacherHref } from './courseRoutes.js';
import { CourseTile } from './CourseTile.jsx';

export function TeacherDirectory({ teacherId }) {
  const remote = useRemote('/catalog/demo-teachers');
  const [query, setQuery] = useState('');
  const term = searchKey(query);
  const names = remote.value?.filter(
    row =>
      (!teacherId || row.id === teacherId) &&
      searchKey(row.name + ' ' + (row.specialties || '')).includes(term)
  );
  return (
    <section className="course-hub__section">
      <div className="course-hub__directory-header">
        <h2>Giảng viên EStudy</h2>
        {teacherId ? (
          <a href="#/giao-vien?tab=teachers">← Tất cả giảng viên</a>
        ) : (
          <SearchField
            value={query}
            onChange={setQuery}
            ariaLabel="Tìm giảng viên"
            placeholder="Tìm tên hoặc chuyên môn…"
          />
        )}
      </div>
      <LoadState
        remote={remote}
        loading="Đang tải giảng viên…"
      />
      {names?.length === 0 && (
        <p className="course-hub__empty">
          Không tìm thấy giảng viên có khóa đã xuất bản.
        </p>
      )}
      <div className="course-hub__grid">
        {names?.map(row =>
          teacherId ? (
            <div
              key={row.id}
              className="course-hub__profile"
            >
              <div className="course-hub__teacher-bio">
                <div className="course-hub__teacher-heading">
                  <TeacherAvatar teacher={row} />
                  <h3>{row.name}</h3>
                </div>
                {row.introduction && <p>{row.introduction}</p>}
                {row.specialties && (
                  <p>
                    <strong>Chuyên môn</strong> · {row.specialties}
                  </p>
                )}
                {row.qualifications && (
                  <p>
                    <strong>Bằng cấp</strong> · {row.qualifications}
                  </p>
                )}
                {row.experience && (
                  <p>
                    <strong>Kinh nghiệm</strong> · {row.experience}
                  </p>
                )}
                {row.levels?.length > 0 && (
                  <p>
                    <strong>Trình độ giảng dạy</strong> ·{' '}
                    {row.levels.join(', ')}
                  </p>
                )}
              </div>
              <div className="course-hub__grid">
                {row.courses.map(course => (
                  <CourseTile
                    key={course.id}
                    course={course}
                  />
                ))}
              </div>
            </div>
          ) : (
            <a
              key={row.id}
              className="course-hub__teacher"
              href={teacherHref(row.id)}
            >
              <TeacherAvatar teacher={row} />
              <div>
                <b>{row.name}</b>
                <small>{row.courses.length} khóa đã xuất bản</small>
                {row.introduction && <p>{row.introduction}</p>}
              </div>
              <span aria-hidden="true">›</span>
            </a>
          )
        )}
      </div>
    </section>
  );
}

function TeacherAvatar({ teacher }) {
  const initials = teacher.name
    .trim()
    .split(/\s+/)
    .slice(-2)
    .map(part => Array.from(part)[0])
    .join('')
    .toUpperCase();
  return (
    <span
      className="course-hub__avatar"
      aria-hidden="true"
    >
      {teacher.avatarUrl ? (
        <img
          alt=""
          src={teacher.avatarUrl}
          loading="lazy"
        />
      ) : (
        initials
      )}
    </span>
  );
}
