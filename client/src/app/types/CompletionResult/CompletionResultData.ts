import type { AnswerResult } from '../../../shared/types/AnswerResult';
import type { QuizReview } from '../../../shared/types/ActivityRenderer/QuizReview';

export type CompletionResultData = Readonly<{
  earnedPoints: number;
  maxPoints: number;
  scorePercent: number | null;
  passed: boolean | null;
  isCourseLesson?: boolean;
  quizAttempts?: AnswerResult[] | null;
  xpAwards?: { kind: string; delta: number }[] | null;
  finalAttempts: {
    exerciseId: string;
    correct: boolean;
    earnedPoints: number;
    maxPoints: number;
    feedback: string | null;
    submittedAnswers?: string[] | null;
    referenceAnswers?: string[] | null;
    quizReview?: QuizReview[] | null;
    typingComparison?: { submitted: string; reference: string } | null;
  }[];
}>;
