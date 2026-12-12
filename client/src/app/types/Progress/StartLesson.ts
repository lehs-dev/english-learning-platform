import type { SessionMode } from '../../../shared/types/SessionMode';

export type StartLesson = (
  enrollmentId: string,
  lessonId: string,
  mode: SessionMode
) => void;
