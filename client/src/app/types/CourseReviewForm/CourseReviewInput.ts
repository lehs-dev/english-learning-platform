// Presentation-only until P-11 approval and the server endpoint are available.
// Mount only for an authorized learner, key by actor/course/revision.
export type CourseReviewInput = {
  rating: number;
  body: string | null;
  revision: string | null;
};
