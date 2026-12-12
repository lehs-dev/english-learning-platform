export const statusLabels = {
  InReview: 'Chờ duyệt',
  Approved: 'Đã duyệt · chờ xuất bản',
  ChangesRequested: 'Yêu cầu sửa',
};

export type QueueItem = {
  courseVersionId: string;
  courseId: string;
  versionNumber: number;
  title: string;
  level: string;
  status: keyof typeof statusLabels;
  revision: string;
  reviewRequestId: string | null;
  round: number | null;
  provenance: string;
};
