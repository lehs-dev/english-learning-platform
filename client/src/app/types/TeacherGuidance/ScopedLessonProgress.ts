export type ScopedLessonProgress = {
  lessonId: string;
  title: string;
  completed: boolean;
  passed: boolean | null;
  bestScorePercent: number | null;
  lastStudiedAt: string | null;
  activeSeconds: number;
};
