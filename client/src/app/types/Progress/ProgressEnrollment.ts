export type ProgressEnrollment = {
  enrollmentId: string;
  courseId: string;
  courseVersionId: string;
  versionNumber: number;
  courseTitle: string;
  totalLessons: number;
  completedLessons: number;
  passedLessons: number;
  completionPercent: number;
  enrolledAt: string;
};
