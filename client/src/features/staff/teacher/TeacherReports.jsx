import { useEffect, useState } from 'react';
import { useRemote } from '../../../shared/api/useRemote.js';
import { LoadState } from '../../../shared/ui/LoadState.jsx';
import { Button } from '../../../shared/ui/Button.jsx';
import { Card } from '../../../shared/ui/Card.jsx';
import { FilterSelect } from '../../../shared/ui/FilterSelect.jsx';
import { Metrics } from '../../../shared/ui/Metrics.jsx';
import { DataTable } from '../../../shared/ui/DataTable.jsx';
import { staffStatusLabel } from '../staffStatusLabels.js';

export function TeacherReports({ accountId }) {
  const [filter, setFilter] = useState({});
  const [draft, setDraft] = useState({});
  const query = new URLSearchParams(
    Object.entries(filter).filter(([, value]) => value)
  );
  const report = useRemote('/teacher/demo/report?' + query, accountId);
  const [previous, setPrevious] = useState(null);
  useEffect(() => {
    if (report.value) setPrevious(report.value);
  }, [report.value]);
  const options = report.value ?? previous;
  const courses = new Map(options?.courses.map(course => [course.id, course]));
  function update(field, value) {
    setDraft(current => ({
      ...current,
      [field]: value,
      ...(field === 'courseVersionId' ? { lessonId: '' } : {}),
      ...(field === 'courseStatus'
        ? { courseVersionId: '', lessonId: '' }
        : {}),
    }));
  }
  const percent = (completed, total) =>
    total ? `${Math.round((completed * 100) / total)}%` : '—';
  return (
    <>
      <Card title="Báo cáo giảng dạy">
        {options && (
          <form
            className="v6-toolbar"
            onSubmit={event => {
              event.preventDefault();
              setFilter(draft);
            }}
          >
            <label>
              Từ ngày
              <input
                type="date"
                value={draft.start ?? options.first}
                onChange={event => update('start', event.target.value)}
              />
            </label>
            <label>
              Đến ngày
              <input
                type="date"
                value={draft.end ?? options.last}
                onChange={event => update('end', event.target.value)}
              />
            </label>
            <FilterSelect
              title="Trạng thái khóa"
              value={draft.courseStatus ?? ''}
              onChange={value => update('courseStatus', value)}
              items={[
                ...new Set(options.courses.map(course => course.status)),
              ].map(value => ({
                value,
                title: staffStatusLabel(value),
              }))}
            />
            <FilterSelect
              title="Phiên bản khóa"
              value={draft.courseVersionId ?? ''}
              onChange={value => update('courseVersionId', value)}
              items={options.courses
                .filter(
                  course =>
                    !draft.courseStatus || course.status === draft.courseStatus
                )
                .map(course => ({
                  value: course.id,
                  title: `${course.title} · v${course.number}`,
                }))}
            />
            <FilterSelect
              title="Bài học"
              value={draft.lessonId ?? ''}
              onChange={value => update('lessonId', value)}
              items={options.lessons
                .filter(
                  lesson =>
                    (!draft.courseVersionId ||
                      lesson.versionId === draft.courseVersionId) &&
                    (!draft.courseStatus ||
                      courses.get(lesson.versionId)?.status ===
                        draft.courseStatus)
                )
                .map(lesson => ({ value: lesson.id, title: lesson.title }))}
            />
            <Button
              primary
              type="submit"
              disabled={report.loading}
            >
              Áp dụng
            </Button>
          </form>
        )}
        <LoadState remote={report} />
        {report.value && (
          <Metrics
            items={[
              ['Phiên bản khóa trong phạm vi', report.value.courseRows.length],
              ['Học viên ghi danh trong kỳ', report.value.learners],
              ['Lượt ghi danh trong kỳ', report.value.enrollments],
              [
                'Câu hỏi chưa phản hồi',
                report.value.rows.reduce(
                  (total, row) => total + row.unanswered,
                  0
                ),
              ],
            ]}
          />
        )}
      </Card>
      {report.value && (
        <Card title="Hoàn thành theo khóa">
          <DataTable
            rows={report.value.courseRows}
            search={row => row.title}
            columns={[
              [
                'Phiên bản khóa',
                row => (
                  <a href={`#/teacher/courses/${row.id}`}>
                    {row.title} · v{row.number}
                  </a>
                ),
              ],
              ['Kiểm duyệt', row => staffStatusLabel(row.status)],
              ['Lượt ghi danh đến cuối kỳ', row => row.enrollments],
              ['Hoàn thành trong kỳ', row => row.completed],
              ['Tỷ lệ', row => percent(row.completed, row.enrollments)],
            ]}
          />
        </Card>
      )}
      {report.value && (
        <Card title="Tiến độ theo bài học">
          <DataTable
            rows={report.value.rows}
            search={row => row.title}
            columns={[
              [
                'Bài học',
                row => (
                  <>
                    <b>{row.title}</b>
                    <small>{courses.get(row.versionId)?.title}</small>
                  </>
                ),
              ],
              [
                'Kiểm duyệt',
                row => staffStatusLabel(courses.get(row.versionId)?.status),
              ],
              ['Lượt ghi danh đã hoàn thành', row => row.completed],
              [
                'Tỷ lệ hoàn thành',
                row => percent(row.completed, row.enrollments),
              ],
              ['Lượt nộp Quiz', row => row.quizAttempts],
              [
                'Điểm Quiz trung bình',
                row =>
                  row.averageQuiz == null
                    ? '—'
                    : `${Number(row.averageQuiz.toFixed(1))}%`,
              ],
              [
                'Bình luận chờ phản hồi',
                row =>
                  row.unanswered ? (
                    <a href={`#/teacher/discussion/${row.versionId}/${row.id}`}>
                      {row.unanswered}
                    </a>
                  ) : (
                    0
                  ),
              ],
            ]}
          />
        </Card>
      )}
    </>
  );
}
