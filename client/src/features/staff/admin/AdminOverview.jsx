import { Card } from '../../../shared/ui/Card.jsx';
import { Metrics } from '../../../shared/ui/Metrics.jsx';
import { StaffActivity } from '../StaffActivity.jsx';

export function AdminOverview({ data, link }) {
  const go = key => {
    location.hash = link(key);
  };
  const metrics = [
    ['Tài khoản', data.accounts.length, () => go('users')],
    ['Phiên bản khóa', data.courses, () => go('courses')],
    ['Đã xuất bản', data.published],
    ['Chờ duyệt', data.pending, () => go('review')],
    ['Lượt ghi danh', data.enrollments, () => go('enrollments')],
    [
      'Phiên học',
      data.studySessions + data.courseSessions,
      () => go('reports'),
    ],
  ];
  return (
    <>
      <Card title="Công việc quản trị">
        <p>
          Kiểm duyệt khóa do giảng viên gửi. Mở Học liệu tự học để biên soạn nội
          dung học viên dùng trực tiếp.
        </p>
        <div className="v6-actions">
          <a
            className="btn dark"
            href={link('review')}
          >
            Mở hàng chờ duyệt
          </a>
          <a
            className="btn"
            href={link('resources')}
          >
            Soạn học liệu tự học
          </a>
          <a
            className="btn"
            href={link('users')}
          >
            Mở danh sách tài khoản
          </a>
        </div>
      </Card>
      <Card title="Tình hình nền tảng">
        <Metrics items={metrics} />
      </Card>
      <StaffActivity
        data={data}
        admin
      />
    </>
  );
}
