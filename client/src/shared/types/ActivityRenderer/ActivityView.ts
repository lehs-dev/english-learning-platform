import type { QuizQuestion } from './QuizQuestion';

export type ActivityView = {
  id: string;
  position: number;
  type: string;
  schemaVersion: string;
  exerciseId?: string | null;
  evaluatorVersion?: string | null;
  text?: string | null;
  options?: { id: string; text: string }[] | null;
  blankCount?: number | null;
  questions?: QuizQuestion[] | null;
  media?: {
    videoAssetId: string;
    captionsAssetId?: string | null;
    transcriptAssetId?: string | null;
    kind?: 'video' | 'audio';
  } | null;
  maxPoints?: number | null;
  required?: boolean | null;
  error?: string | null;
};
