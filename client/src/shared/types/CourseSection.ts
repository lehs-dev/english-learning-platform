import type { CourseLesson } from './CourseLesson';

export type CourseSection = {
  id: string;
  title: string;
  objective: string | null;
  position: number;
  isDefault: boolean;
  lessons: CourseLesson[];
};
