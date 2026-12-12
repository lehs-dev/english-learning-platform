import type { CourseReviewInput } from '../CourseReviewForm/CourseReviewInput';
import type { Rating } from './Rating';

export type Own = {
  courseId: string;
  canReview: boolean;
  review: CourseReviewInput | null;
  rating: Rating;
};
