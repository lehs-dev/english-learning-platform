export type Item = {
  id: string;
  kind: string;
  courseId: string;
  stage: string;
  assignedToMe: boolean;
  revision: string;
  createdAt: string;
  resolvedAt: string | null;
};
