export type Report = {
  id: string;
  kind: string;
  courseId: string;
  stage: string;
  revision: string;
  createdAt: string;
  resolvedAt: string | null;
};
