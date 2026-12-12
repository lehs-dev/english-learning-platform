import { useState } from 'react';
import { useRemote } from '../../../shared/api/useRemote.js';
import { dateTimeFormatter } from '../../../shared/formatting/dateTime.js';
import { studyModuleLabel } from '../../../shared/formatting/studyModuleLabel.js';
import { LoadState } from '../../../shared/ui/LoadState.jsx';
import { Button } from '../../../shared/ui/Button.jsx';
import { Card } from '../../../shared/ui/Card.jsx';
import { FilterSelect } from '../../../shared/ui/FilterSelect.jsx';
import { DataTable } from '../../../shared/ui/DataTable.jsx';
import { staffStatusLabel } from '../staffStatusLabels.js';

const enrollmentSources = {
  SelfEnrollment: 'Tự ghi danh',
  DemoSeed: 'Dữ liệu mẫu',
  Unknown: 'Chưa ghi nhận nguồn',
};
const courseDateKinds = {
  Created: 'Tạo bản nháp',
  Submitted: 'Gửi duyệt lần đầu',
  Published: 'Xuất bản',
  Unknown: '',
};

export function AdminRecords({ tab, accountId }) {
  const courseMode = tab === 'courses';
  const [draft, setDraft] = useState({
    q: '',
    status: '',
    source: '',
    start: '',
    end: '',
    sort: 'latest',
  });
  const [filter, setFilter] = useState(draft);
  const [page, setPage] = useState(1);
  const query = new URLSearchParams({
    page: String(page),
    ...Object.fromEntries(Object.entries(filter).filter(([, value]) => value)),
  });
  const remote = useRemote('/admin/demo/' + tab + '?' + query, accountId);
  const results = remote.value;
  const change = (field, value) =>
    setDraft(current => ({ ...current, [field]: value }));
  const options = values =>
    values.map(value => ({ value, title: staffStatusLabel(value) }));
  const date = value =>
    value ? dateTimeFormatter.format(new Date(value)) : '—';
  return (
    <Card
      title={courseMode ? 'Tất cả phiên bản khóa' : 'Lượt ghi danh'}
      extra={courseMode && <a href="#/review">Mở hàng chờ duyệt →</a>}
    >
      <form
        className="v6-toolbar"
        onSubmit={event => {
          event.preventDefault();
          setPage(1);
          setFilter(draft);
        }}
      >
        <label>
          Tìm theo tên hoặc mã
          <input
            type="search"
            maxLength={160}
            value={draft.q}
            onChange={event => change('q', event.target.value)}
          />
        </label>
        <FilterSelect
          title="Trạng thái"
          value={draft.status}
          onChange={value => change('status', value)}
          items={options(
            courseMode
              ? [
                  'Draft',
                  'InReview',
                  'ChangesRequested',
                  'Approved',
                  'Published',
                  'Hidden',
                  'Archived',
                  'Superseded',
                ]
              : ['Active', 'Completed', 'Withdrawn']
          )}
        />
        {!courseMode && (
          <FilterSelect
            title="Nguồn ghi danh"
            value={draft.source}
            onChange={value => change('source', value)}
            items={Object.entries(enrollmentSources).map(([value, title]) => ({
              value,
              title,
            }))}
          />
        )}
        <label>
          Từ ngày (UTC+7)
          <input
            type="date"
            value={draft.start}
            onChange={event => change('start', event.target.value)}
          />
        </label>
        <label>
          Đến ngày (UTC+7)
          <input
            type="date"
            value={draft.end}
            onChange={event => change('end', event.target.value)}
          />
        </label>
        <label>
          Sắp xếp
          <select
            value={draft.sort}
            onChange={event => change('sort', event.target.value)}
          >
            <option value="latest">Mới nhất</option>
            <option value="earliest">Cũ nhất</option>
            <option value="title">Tên khóa</option>
          </select>
        </label>
        <Button
          primary
          type="submit"
          disabled={remote.loading}
        >
          Áp dụng
        </Button>
      </form>
      <LoadState remote={remote} />
      {results?.total === 0 && <p>Không tìm thấy kết quả.</p>}
      {results?.total > 0 && (
        <>
          <div className="ws-table-wrap">
            <table className="ws-table">
              <thead>
                <tr>
                  {(courseMode
                    ? [
                        'Khóa học',
                        'Giảng viên',
                        'Trình độ',
                        'Phiên bản',
                        'Trạng thái',
                        'Ngày hồ sơ',
                      ]
                    : [
                        'Học viên',
                        'Khóa học',
                        'Giảng viên',
                        'Trạng thái',
                        'Nguồn ghi danh',
                        'Ngày ghi danh',
                      ]
                  ).map(label => (
                    <th
                      key={label}
                      scope="col"
                    >
                      {label}
                    </th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {results.items.map(row =>
                  courseMode ? (
                    <tr key={row.id}>
                      <td>
                        {row.status === 'Published' ? (
                          <a href={'/#/khoa-hoc/' + row.id}>{row.title}</a>
                        ) : (
                          row.title
                        )}
                      </td>
                      <td>{row.author || '—'}</td>
                      <td>{row.level}</td>
                      <td>
                        <details>
                          <summary>v{row.number}</summary>
                          <small>{row.id}</small>
                        </details>
                      </td>
                      <td>{staffStatusLabel(row.status)}</td>
                      <td>
                        {date(row.recordedAt)}
                        {row.recordedAt && (
                          <small>{courseDateKinds[row.dateKind]}</small>
                        )}
                      </td>
                    </tr>
                  ) : (
                    <tr key={row.id}>
                      <td>{row.name || '—'}</td>
                      <td>{row.course}</td>
                      <td>{row.teacher || '—'}</td>
                      <td>{staffStatusLabel(row.status)}</td>
                      <td>{enrollmentSources[row.source]}</td>
                      <td>{date(row.enrolledAt)}</td>
                    </tr>
                  )
                )}
              </tbody>
            </table>
          </div>
          <div className="v6-table-footer">
            <span>{results.total} mục</span>
            <div className="v6-pagination">
              <Button
                aria-label="Trang trước"
                disabled={results.page <= 1}
                onClick={() => setPage(results.page - 1)}
              >
                ‹
              </Button>
              <span>
                Trang {results.page}/{results.totalPages}
              </span>
              <Button
                aria-label="Trang sau"
                disabled={results.page >= results.totalPages}
                onClick={() => setPage(results.page + 1)}
              >
                ›
              </Button>
            </div>
          </div>
        </>
      )}
    </Card>
  );
}

export function AdminResults({ data }) {
  return (
    <Card title="Kết quả gần đây · 30 ngày">
      <DataTable
        rows={data.results}
        search={row => `${row.name || ''} ${row.title}`}
        filterTitle="Học liệu"
        filterKey={row => row.module}
        filterOptions={[...new Set(data.results.map(row => row.module))].map(
          value => ({
            value,
            title: studyModuleLabel(value),
          })
        )}
        columns={[
          ['Học viên', row => row.name || '—'],
          ['Bài học', row => row.title],
          ['Học liệu', row => studyModuleLabel(row.module)],
          [
            'Hoàn thành',
            row => dateTimeFormatter.format(new Date(row.completedAt)),
          ],
          [
            'Điểm',
            row =>
              row.percent == null
                ? 'Tự xác nhận'
                : `${Number(row.percent.toFixed(1))}%`,
          ],
        ]}
      />
    </Card>
  );
}
