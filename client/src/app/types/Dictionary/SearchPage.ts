import type { Sense } from './Sense';

export type SearchPage = {
  accountId: string;
  items: Sense[];
  hasMore: boolean;
};
