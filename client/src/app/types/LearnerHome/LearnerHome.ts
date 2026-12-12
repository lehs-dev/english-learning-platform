import type { ProgressEnrollment } from '../Progress/ProgressEnrollment';

export type LearnerHome = {
  accountId: string;
  openSession: {
    sessionId: string;
    lessonTitle: string;
    status: 'Active' | 'Paused';
  } | null;
  dueVocabularyCount: number;
  pathSelection: { curriculumVersionId: string } | null;
  recentEnrollments: ProgressEnrollment[];
  totalXp: number;
  studyDay: {
    date: string;
    goalMinutes: number;
    activeSeconds: number;
    goalReached: boolean;
    streakDays: number;
    checkedInAt: string | null;
  };
};
