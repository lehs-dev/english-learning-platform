import type { Entry } from './Entry';

export type Ranking = {
  accountId: string;
  page: number;
  items: Entry[];
  you: Entry | null;
  hasMore: boolean;
};
