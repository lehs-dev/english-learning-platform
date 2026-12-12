import type { Course } from '../../../shared/types/Course';
import type { QueueItem } from './QueueItem';

export type Detail = {
  item: QueueItem;
  content: Course;
  reviewerId: string | null;
  activePublicationVersionId: string | null;
};
