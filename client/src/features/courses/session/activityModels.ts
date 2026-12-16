import type { AnswerResult } from '../../../shared/api/courseContracts.ts';
import type { components } from '../../../shared/api/generated/schema.d.ts';

// Values produced by the renderer for the API's JSON answer payload.
// Local input state remains separate from the generated response contracts.
export type ActivityAnswer =
  | { selectedOptionIds: string[] }
  | { answers: string[] }
  | { text: string };

export type ActivityResult = Pick<
  AnswerResult,
  'correct' | 'earnedPoints' | 'maxPoints' | 'feedback' | 'quizReview'
>;

export type ActivityView = components['schemas']['ActivityViewDto'];

export type AnswerDraft = {
  text?: string;
  selected?: string[];
  answers?: string[];
  quizSelection?: Record<string, string>;
};

export type CompletionResultData = components['schemas']['CompletionResultDto'];

export type QuizAttempt = Pick<
  AnswerResult,
  keyof ActivityResult | 'submissionId' | 'attemptNumber' | 'occurredAt'
>;
