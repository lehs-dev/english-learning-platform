import type { CourseReviewInput } from './CourseReviewInput';

export type Props = {
  review: CourseReviewInput | null;
  busy: boolean;
  onSubmit: (input: CourseReviewInput) => void;
};
