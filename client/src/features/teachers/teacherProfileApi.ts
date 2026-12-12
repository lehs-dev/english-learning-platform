import { ApiError } from '../../shared/api/client.ts';

export const cefrLevels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

export const teacherProfilePath = '/teacher/public-profile';

export const profileApprovalPath = '/admin/teacher-profiles';

export const publicTeacherProfilePath = '/catalog/teachers';

export const statusLabels: Record<string, string> = {
  Draft: 'Bản nháp',
  Pending: 'Chờ duyệt',
  Approved: 'Đã duyệt',
  Rejected: 'Từ chối',
  Returned: 'Yêu cầu sửa',
};

export function teacherProfileError(error: unknown, academic = false) {
  if (error instanceof ApiError && error.status === 403)
    return academic
      ? 'Tài khoản hiện không có quyền thao tác hồ sơ.'
      : 'Cần quyền phù hợp và xác thực Admin nếu thao tác yêu cầu.';
  if (error instanceof ApiError && error.status === 409)
    return 'Dữ liệu đã thay đổi. Tải lại trước khi thử lại.';
  if (error instanceof ApiError && error.code === 'teacher_profile.invalid')
    return 'Điền đầy đủ các trường và chọn ít nhất một trình độ CEFR.';
  return error instanceof Error
    ? error.message
    : 'Không thực hiện được yêu cầu.';
}
