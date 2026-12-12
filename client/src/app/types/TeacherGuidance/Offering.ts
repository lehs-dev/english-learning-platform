export type Offering = {
  id: string;
  courseId: string;
  title: string;
  level: string;
  revision: string;
  open: boolean;
  capacity: number | null;
  activeRelationships: number;
  activeVersionId: string | null;
};
