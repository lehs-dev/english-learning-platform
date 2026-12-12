import { useState } from 'react';
import { dateTimeFormatter } from '../../../shared/formatting/dateTime.js';
import { Card } from '../../../shared/ui/Card.jsx';
import { FilterSelect } from '../../../shared/ui/FilterSelect.jsx';
import { DataTable } from '../../../shared/ui/DataTable.jsx';

export function LearnerRoster({ rows }) {
  const [course, setCourse] = useState('');
  const grouped = new Map();
  const courses = new Map();
  for (const row of rows) {
    courses.set(row.versionId, row.courseTitle);
    if (course && row.versionId !== course) continue;
    if (!grouped.has(row.learnerId))
      grouped.set(row.learnerId, {
        id: row.learnerId,
        name: row.name,
        courses: [],
      });
    grouped.get(row.learnerId).courses.push(row);
  }
  const displayed = [...grouped.values()];
  const time = value =>
    value ? dateTimeFormatter.format(new Date(value)) : '—';
  return (
    <Card
      title="Danh sách học viên"
      extra={
        <small>
          {new Set(rows.map(row => row.learnerId)).size} học viên ·{' '}
          {rows.length} lượt ghi danh
        </small>
      }
    >
      <FilterSelect
        title="Khóa học"
        value={course}
        onChange={setCourse}
        items={[...courses].map(([value, title]) => ({ value, title }))}
      />
      <DataTable
        key={course}
        rows={displayed}
        search={student =>
          `${student.name} ${student.courses.map(row => row.courseTitle).join(' ')}`
        }
        filterTitle="Tiến độ"
        filterKey={student =>
          student.courses.every(row => row.completedAt)
            ? 'completed'
            : 'incomplete'
        }
        filterOptions={[
          { value: 'completed', title: 'Hoàn thành' },
          { value: 'incomplete', title: 'Chưa hoàn thành' },
        ]}
        columns={[
          ['Học viên', student => student.name || 'Học viên'],
          [
            'Ghi danh',
            student => (
              <details>
                <summary>{student.courses.length} lượt ghi danh</summary>
                <ul>
                  {student.courses.map(row => (
                    <li key={row.id}>
                      <strong>{row.courseTitle}</strong>
                      <p>
                        {row.completedLessons}/{row.totalLessons} bài ·{' '}
                        {row.completedAt ? 'Hoàn thành' : 'Chưa hoàn thành'}
                      </p>
                      <small>
                        Ghi danh {time(row.enrolledAt)} · Hoàn thành{' '}
                        {time(row.completedAt)} · Hoạt động gần nhất{' '}
                        {time(row.lastActivity)}
                      </small>
                      {row.bestQuizPercent != null && (
                        <p>
                          Điểm Quiz cao nhất{' '}
                          {Number(row.bestQuizPercent.toFixed(1))}%
                        </p>
                      )}
                    </li>
                  ))}
                </ul>
              </details>
            ),
          ],
        ]}
      />
    </Card>
  );
}
