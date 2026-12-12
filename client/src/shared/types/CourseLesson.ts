import type { CourseBlock } from './CourseBlock';

export type CourseLesson = {
  id: string;
  sectionId: string;
  title: string;
  position: number;
  blocks: CourseBlock[];
  passThresholdOverride?: number | null;
};
