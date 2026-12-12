import type { ActivityView } from '../../../shared/types/ActivityRenderer/ActivityView';

export type DraftLesson = {
  courseVersionId: string;
  lessonId: string;
  revision: string;
  title: string;
  activities: ActivityView[];
};
