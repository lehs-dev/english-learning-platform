import type { ActivityResult } from './ActivityResult';

export type QuizAttempt = ActivityResult & {
  submissionId: string;
  attemptNumber: number;
  occurredAt: string;
};
