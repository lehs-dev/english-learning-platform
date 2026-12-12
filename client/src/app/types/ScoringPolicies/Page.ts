import type { Policy } from './Policy';

export type Page = {
  active: Policy;
  items: Policy[];
  page: number;
  hasMore: boolean;
};
