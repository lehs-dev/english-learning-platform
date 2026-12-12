import type { components } from '../../../../shared/api/generated/schema.d.ts';

export type DraftLesson = components['schemas']['DraftLessonPreviewDto'];

export type PreviewTarget = {
  courseId: string;
  lessonId: string;
  revision: string;
};

export type Simulation = components['schemas']['DraftPreviewResultDto'];
