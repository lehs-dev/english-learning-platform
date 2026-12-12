import type { AnswerResult } from './AnswerResult';
import type { SessionActivity } from './SessionActivity';

export type Session = {
  id: string;
  enrollmentId: string;
  courseVersionId: string;
  lessonId: string;
  lessonTitle: string;
  lessonInstruction: string;
  mode: string;
  status: string;
  cursor: number;
  effectivePassThreshold: number;
  thresholdSource: string;
  startedAt: string;
  lastActivityAt: string;
  revision: string;
  pausedAt?: string | null;
  activities?: SessionActivity[];
  latestAttempts?: AnswerResult[];
  quizAttempts?: AnswerResult[] | null;
  isCourseLesson?: boolean;
  snapshotVersion?: number | null;
  activityCount?: number;
  currentActivity?: SessionActivity | null;
  modeSettings?: {
    idleTimeoutSeconds: number;
    attemptSelection: string;
  } | null;
};
