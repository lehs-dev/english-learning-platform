export type QuizQuestion = {
  id: string;
  prompt: string;
  options: { id: string; text: string }[];
  passage?: string | null;
  hasAudio?: boolean;
};
