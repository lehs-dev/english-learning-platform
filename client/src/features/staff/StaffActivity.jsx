import { dateTimeFormatter } from '../../shared/formatting/dateTime.js';
import { studyModuleLabel } from '../../shared/formatting/studyModuleLabel.js';
import { CountBars } from '../../shared/ui/CountBars.jsx';
import { Card } from '../../shared/ui/Card.jsx';
import { staffStatusLabel } from './staffStatusLabels.js';

export function StaffActivity({ data, admin }) {
  return (
    <>
      <div className="academic-staff-charts">
        {admin ? (
          <>
            <Card title="Vai trò tài khoản">
              <CountBars
                items={data.accountKinds.map(row => [
                  staffStatusLabel(row.kind),
                  row.count,
                ])}
              />
            </Card>
            <Card title="Trạng thái khóa học">
              <CountBars
                items={data.courseStatuses.map(row => [
                  staffStatusLabel(row.status),
                  row.count,
                ])}
              />
            </Card>
            <Card title="Hồ sơ ứng tuyển giảng viên">
              <CountBars
                items={data.applicationStatuses.map(row => [
                  staffStatusLabel(row.status),
                  row.count,
                ])}
              />
            </Card>
            <Card title="Sử dụng học liệu · 30 ngày">
              <CountBars
                items={data.moduleUsage.map(row => [
                  studyModuleLabel(row.module),
                  row.count,
                ])}
              />
            </Card>
          </>
        ) : (
          <>
            <Card title="Tình trạng ghi danh">
              <CountBars
                items={data.enrollmentStatuses.map(row => [
                  staffStatusLabel(row.status),
                  row.count,
                ])}
              />
            </Card>
            <Card title="Trình độ học viên">
              <CountBars
                items={data.levels.map(row => [row.level, row.count])}
              />
            </Card>
          </>
        )}
      </div>
      <Card
        title="Hoạt động gần đây"
        extra={
          admin ? null : (
            <small>{data.scoredSessions} phiên có điểm trong 30 ngày</small>
          )
        }
      >
        {data.recentActivity.length === 0 && (
          <p className="muted">Chưa có hoạt động trong 30 ngày qua.</p>
        )}
        <ul className="academic-activity-list">
          {data.recentActivity.map(row => (
            <li key={row.id}>
              <div>
                <b>{row.title}</b>
                <small>
                  {row.name || 'Học viên'} · {studyModuleLabel(row.module)} ·{' '}
                  {dateTimeFormatter.format(new Date(row.updatedAt))}
                </small>
              </div>
              <span className="study-tag">
                {row.percent == null
                  ? row.status === 'Completed'
                    ? 'Tự xác nhận'
                    : staffStatusLabel(row.status)
                  : `${Number(row.percent.toFixed(1))}%`}
              </span>
            </li>
          ))}
        </ul>
      </Card>
    </>
  );
}
