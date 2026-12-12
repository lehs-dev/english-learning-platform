import type { CourseLesson } from './CourseLesson';
import type { CourseSection } from './CourseSection';
import type { CourseTopic } from './CourseTopic';

export type Course = {
  id: string;
  courseId: string;
  title: string;
  level: string;
  status: string;
  revision: string;
  reviewNote: string | null;
  summary: string | null;
  objective: string | null;
  topics: CourseTopic[];
  lessons: CourseLesson[];
  sections: CourseSection[];
  versionNumber?: number;
  basedOnVersionId?: string | null;
  passThresholdOverride?: number | null;
};
