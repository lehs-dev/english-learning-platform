export type ProgressActivity = {
  sessionId: string;
  courseVersionId: string;
  lessonId: string;
  lessonTitle: string;
  mode: string;
  earnedPoints: number;
  maxPoints: number;
  scorePercent: number | null;
  passed: boolean | null;
  effectivePassThreshold: number;
  completedAt: string;
};
