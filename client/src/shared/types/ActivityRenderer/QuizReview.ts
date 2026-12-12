export type QuizReview = {
  prompt: string;
  submitted: string;
  reference: string;
  explanation?: string | null;
  correct: boolean;
};
