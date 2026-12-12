import type { DueItem } from './DueItem';

export type DuePage = {
  accountId: string;
  items: DueItem[];
  total: number;
  page: number;
  pageSize: number;
};
