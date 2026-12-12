const labels = {
  InReview: 'Chờ duyệt',
  Approved: 'Đã duyệt',
  Published: 'Đã xuất bản',
  Draft: 'Bản nháp',
  ChangesRequested: 'Yêu cầu sửa',
  Active: 'Hoạt động',
  Completed: 'Hoàn thành',
  InProgress: 'Đang học',
  Paused: 'Tạm dừng',
  Abandoned: 'Đã dừng',
  Withdrawn: 'Đã rút',
  Archived: 'Lưu trữ',
  Unlisted: 'Đã gỡ công bố',
  Hidden: 'Đã ẩn',
  Superseded: 'Đã thay thế',
  Pending: 'Chờ xét duyệt',
  Rejected: 'Từ chối',
  Learner: 'Học viên',
  Teacher: 'Giảng viên',
  Admin: 'Quản trị viên',
};

export const staffStatusLabel = value => labels[value] || value;
