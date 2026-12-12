import { NavIcon } from '../../../shared/ui/NavIcon.jsx';
import { StaffActivity } from '../StaffActivity.jsx';

export function TeacherOverview({ data, link }) {
  const average =
    data.averageScore != null
      ? Number(data.averageScore.toFixed(1)) + '%'
      : '—';
  const metrics = [
    {
      title: 'Khóa đang công bố',
      value: data.publishedCourseCount,
      detail: `${data.courseCount} phiên bản khóa`,
      path: data.canCreateCourses ? link('courses') : undefined,
    },
    {
      title: 'Học viên ghi danh',
      value: data.learnerCount,
      detail: `${data.enrollmentCount} lượt ghi danh · ${data.completedCourseEnrollments} lượt hoàn thành`,
      path: link('students'),
    },
    {
      title: 'Lượt hoàn thành khóa',
      value: data.completedCourseEnrollments,
      detail: 'Học viên đã hoàn thành tất cả bài',
      path: link('reports'),
    },
    {
      title: 'Điểm trung bình',
      value: average,
      detail: `${data.scoredSessions} lượt học có điểm trong 30 ngày`,
      path: link('reports'),
    },
  ];
  return (
    <>
      <div className="teacher-overview-actions">
        <section className="teacher-course-flow">
          <h2>Soạn khóa học và gửi duyệt</h2>
          {data.canCreateCourses ? (
            <>
              <ol>
                <li>
                  <strong>Tạo bản nháp</strong>
                  <span>Đặt tên và chọn trình độ.</span>
                </li>
                <li>
                  <strong>Thêm bài học</strong>
                  <span>Tải video, audio và tạo bài tập.</span>
                </li>
                <li>
                  <strong>Gửi duyệt</strong>
                  <span>Admin duyệt và xuất bản.</span>
                </li>
              </ol>
              <a
                href={link('courses')}
                className="btn dark"
              >
                Mở trình soạn khóa <span aria-hidden="true">→</span>
              </a>
            </>
          ) : (
            <p>Quản trị viên có thể cấp quyền soạn khóa cho tài khoản này.</p>
          )}
        </section>
        <nav
          className="teacher-overview-shortcuts"
          aria-label="Công việc giảng viên"
        >
          <a href={link('bank')}>
            <NavIcon id="bank" />
            <div>
              <strong>Ngân hàng câu hỏi</strong>
              <span>Soạn câu hỏi dùng lại trong trắc nghiệm.</span>
            </div>
            <span aria-hidden="true">→</span>
          </a>
          <a href={link('students')}>
            <NavIcon id="students" />
            <div>
              <strong>Theo dõi học viên</strong>
              <span>Xem tiến độ và điểm trắc nghiệm theo khóa.</span>
            </div>
            <span aria-hidden="true">→</span>
          </a>
        </nav>
      </div>
      <section className="teacher-overview-summary">
        <h2>Hoạt động giảng dạy</h2>
        <div className="teacher-overview-metrics">
          {metrics.map(({ title, value, detail, path }) => {
            const contents = (
              <>
                <span>{title}</span>
                <strong>{value}</strong>
                <small>{detail}</small>
              </>
            );
            return path ? (
              <a
                href={path}
                key={title}
              >
                {contents}
              </a>
            ) : (
              <div key={title}>{contents}</div>
            );
          })}
        </div>
      </section>
      <StaffActivity
        data={data}
        admin={false}
      />
    </>
  );
}
