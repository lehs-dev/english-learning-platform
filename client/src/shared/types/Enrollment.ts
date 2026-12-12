export type Enrollment = {
  id: string;
  courseVersionId: string;
  courseId: string;
  title: string;
  level: string;
  status: string;
  enrolledAt: string;
  isCompleted?: boolean | null;
};
