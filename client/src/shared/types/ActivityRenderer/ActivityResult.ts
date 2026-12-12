import type { QuizReview } from './QuizReview';

export type ActivityResult = {
  correct: boolean | null;
  earnedPoints: number | null;
  maxPoints: number;
  feedback?: string | null;
  quizReview?: QuizReview[] | null;
};
