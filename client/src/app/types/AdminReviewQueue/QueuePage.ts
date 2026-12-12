import type { QueueItem } from './QueueItem';

export type QueuePage = {
  items: QueueItem[];
  total: number;
  page: number;
  pageSize: number;
  totalPages: number;
};
