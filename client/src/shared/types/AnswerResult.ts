import type { QuizReview } from './ActivityRenderer/QuizReview';

export type AnswerResult = {
  submissionId: string;
  exerciseId: string;
  attemptNumber: number;
  revision: string;
  occurredAt: string;
  evaluatorVersion: string;
  correct: boolean | null;
  earnedPoints: number | null;
  maxPoints: number;
  feedback: string | null;
  quizReview?: QuizReview[] | null;
};
