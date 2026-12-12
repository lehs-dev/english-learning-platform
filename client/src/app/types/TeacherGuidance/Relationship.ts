export type Relationship = {
  id: string;
  enrollmentId: string;
  courseVersionId: string;
  courseTitle: string;
  teacherName: string;
  alias: string;
  sharingPolicyVersion: string;
  activatedAt: string;
  revision: string;
  status: string;
  endedAt: string | null;
  endReason: string | null;
  lessons: { id: string; title: string }[];
};
