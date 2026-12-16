import React, { useState } from 'react';
import { useRemote } from '../../../../shared/api/useRemote.js';
import { dateTimeFormatter } from '../../../../shared/formatting/dateTime.js';
import { LoadState } from '../../../../shared/ui/LoadState.jsx';
import { Button } from '../../../../shared/ui/Button.jsx';
import { Card } from '../../../../shared/ui/Card.jsx';
import { Metrics } from '../../../../shared/ui/Metrics.jsx';
import { DataTable } from '../../../../shared/ui/DataTable.jsx';

const states = {
  Active: 'Hoạt động',
  Locked: 'Khóa đăng nhập',
  Disabled: 'Vô hiệu hóa',
  PendingActivation: 'Chờ kích hoạt',
  Learner: 'Học viên',
  Teacher: 'Giảng viên',
  Admin: 'Quản trị viên',
  Draft: 'Nháp',
  InReview: 'Chờ duyệt',
  ChangesRequested: 'Yêu cầu sửa',
  Approved: 'Đã duyệt',
  Published: 'Đã công bố',
  Archived: 'Lưu trữ',
};
const metrics = [
  ['enrollments', 'Ghi danh'],
  ['selfStudyCompletions', 'Hoàn thành tự học'],
  ['guidedCompletions', 'Hoàn thành bài khóa'],
  ['quizAttempts', 'Lượt nộp Quiz'],
  ['discussionReports', 'Báo cáo bình luận'],
];

export function AdminAnalytics({ accountId }) {
  const [days, setDays] = useState('7');
  const [metric, setMetric] = useState('enrollments');
  const remote = useRemote(`/admin/demo/analytics?days=${days}`, accountId);
  const value = remote.value;
  const peak = Math.max(1, ...(value?.timeline ?? []).map(day => day[metric]));
  return (
    <>
      <Card title="Thống kê nền tảng">
        <div className="v6-toolbar">
          <label>
            Khoảng thời gian (UTC+7)
            <select
              value={days}
              onChange={event => setDays(event.target.value)}
            >
              <option value="7">7 ngày</option>
              <option value="30">30 ngày</option>
            </select>
          </label>
        </div>
        <LoadState remote={remote} />
        {value && (
          <Metrics
            items={[
              ['Học viên ghi danh', value.distinctLearners],
              ...metrics.map(([key, label]) => [
                label,
                value.timeline.reduce((sum, row) => sum + row[key], 0),
              ]),
            ]}
          />
        )}
      </Card>
      {value && (
        <>
          <Card title="Hoạt động theo ngày (UTC+7)">
            <label>
              Chỉ số
              <select
                value={metric}
                onChange={event => setMetric(event.target.value)}
              >
                {metrics.map(([key, label]) => (
                  <option
                    key={key}
                    value={key}
                  >
                    {label}
                  </option>
                ))}
              </select>
            </label>
            <ol className="academic-day-chart">
              {value.timeline.map(row => (
                <li key={row.day}>
                  <time dateTime={row.day}>
                    {row.day.split('-').slice(1).reverse().join('/')}
                  </time>
                  <meter
                    min={0}
                    max={peak}
                    value={row[metric]}
                    aria-label={`${row.day} · ${row[metric]}`}
                  />
                  <span>{row[metric]}</span>
                </li>
              ))}
            </ol>
          </Card>
          <Card title="Tài khoản hiện tại theo vai trò và trạng thái">
            <DataTable
              rows={value.accounts}
              columns={[
                ['Vai trò', row => states[row.kind] || row.kind],
                ['Trạng thái', row => states[row.status] || row.status],
                ['Số tài khoản', row => row.count],
              ]}
            />
          </Card>
          <Card title="Phiên bản khóa hiện tại theo trạng thái">
            <DataTable
              rows={value.courses}
              columns={[
                ['Trạng thái', row => states[row.status] || row.status],
                ['Số phiên bản', row => row.count],
              ]}
            />
          </Card>
          <Card title="Khóa học theo giảng viên">
            <DataTable
              rows={value.teacherCourses}
              search={row => row.teacher || ''}
              columns={[
                ['Giảng viên', row => row.teacher || '—'],
                ['Khóa', row => row.courses],
                ['Phiên bản', row => row.versions],
                ['Đang công bố', row => row.published],
              ]}
            />
          </Card>
        </>
      )}
    </>
  );
}

export function AdminAudit({ accountId }) {
  const [page, setPage] = useState(1);
  const [filters, setFilters] = useState({ action: '', target: '', day: '' });
  const query = new URLSearchParams({ page: String(page) });
  if (filters.action) query.set('action', filters.action);
  if (filters.target) query.set('targetId', filters.target);
  if (filters.day) query.set('day', filters.day);
  const remote = useRemote(`/admin/demo/audit?${query}`, accountId);
  return (
    <Card title="Nhật ký quản trị">
      <form
        className="v6-toolbar"
        onSubmit={event => {
          event.preventDefault();
          setPage(1);
          setFilters(Object.fromEntries(new FormData(event.currentTarget)));
        }}
      >
        <label>
          Hành động
          <input
            name="action"
            maxLength={96}
            placeholder="discussions.hide"
          />
        </label>
        <label>
          Mã đối tượng
          <input
            name="target"
            maxLength={36}
            pattern="[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}"
          />
        </label>
        <label>
          Ngày (UTC+7)
          <input
            name="day"
            type="date"
          />
        </label>
        <Button
          type="submit"
          primary
          disabled={remote.loading}
        >
          Lọc nhật ký
        </Button>
      </form>
      <LoadState remote={remote} />
      {remote.value?.items.length === 0 && <p>Chưa có hành động phù hợp.</p>}
      <div className="academic-list">
        {remote.value?.items.map(row => (
          <details key={row.id}>
            <summary>
              {row.action} ·{' '}
              {dateTimeFormatter.format(new Date(row.occurredAt))}
            </summary>
            <p>Người thực hiện · {row.actorId ?? 'Hệ thống'}</p>
            <p>
              Đối tượng · {row.targetType} {row.targetId ?? ''}
            </p>
            <p>
              Kết quả ·{' '}
              {row.outcome === 'Succeeded' ? 'Thành công' : row.outcome}
            </p>
            {row.details && (
              <pre className="academic-comment-text">{row.details}</pre>
            )}
          </details>
        ))}
      </div>
      {(page > 1 || remote.value?.hasMore) && (
        <div className="v6-actions">
          <Button
            disabled={page === 1 || remote.loading}
            onClick={() => setPage(page - 1)}
          >
            Trang trước
          </Button>
          <span>Trang {page}</span>
          <Button
            disabled={!remote.value?.hasMore || remote.loading}
            onClick={() => setPage(page + 1)}
          >
            Trang sau
          </Button>
        </div>
      )}
    </Card>
  );
}
