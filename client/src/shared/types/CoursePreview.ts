import type { LessonContentCounts } from './LessonContentCounts';

export type CoursePreview = LessonContentCounts & {
  id: string;
  courseId: string;
  title: string;
  level: string;
  publishedAt: string | null;
  lessonCount: number;
  lessons: ({
    id: string;
    title: string;
    position: number;
  } & LessonContentCounts)[];
};
