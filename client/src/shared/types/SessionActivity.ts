import type { QuizQuestion } from './ActivityRenderer/QuizQuestion';

export type SessionActivity = {
  blockId: string | null;
  exerciseId: string | null;
  position: number;
  type: 'Instruction' | 'Exercise';
  schemaVersion: string;
  evaluatorVersion: string | null;
  payload: {
    hasVideo?: boolean;
    text?: string;
    prompt?: string;
    options?: { id: string; text: string }[];
    questions?: QuizQuestion[];
  };
  required: boolean;
  maxPoints: number;
  acknowledgedAt?: string | null;
  canRequestHint?: boolean;
  canReveal?: boolean;
  hint?: string[] | null;
  revealedAnswer?: string[] | null;
};
