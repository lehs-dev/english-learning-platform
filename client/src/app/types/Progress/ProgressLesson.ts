export type ProgressLesson = {
  lessonId: string;
  lessonTitle: string;
  sectionPosition: number;
  lessonPosition: number;
  isCompleted: boolean;
  hasPassed: boolean;
  bestScore: number | null;
  lastSessionId: string | null;
  firstCompletedAt: string | null;
  openSessionId: string | null;
};
