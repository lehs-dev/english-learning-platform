import type { Rating } from './Rating';

export type ReviewInput = {
  rating: Rating;
  requestKey: string;
  expectedRevision: string;
};
