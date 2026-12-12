import type { Page } from './Page';
import type { ScopedLessonProgress } from './ScopedLessonProgress';

export type ScopedProgress = {
  relationshipId: string;
  alias: string;
  courseTitle: string;
  lessons: Page<ScopedLessonProgress>;
};
