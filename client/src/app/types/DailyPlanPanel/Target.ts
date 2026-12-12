export type Target = {
  kind:
    | 'Resume'
    | 'Assignment'
    | 'DueReview'
    | 'CurriculumLesson'
    | 'EnrollmentLesson'
    | 'NewVocabulary';
  title: string;
  seconds: number;
  targetId: string;
  enrollmentId: string | null;
  lessonId: string | null;
  courseVersionId: string | null;
  cycleRevision: string | null;
};
