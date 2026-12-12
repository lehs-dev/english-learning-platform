import type { PublishedVersion } from './PublishedVersion';

export type PublishedPage = {
  accountId: string;
  items: PublishedVersion[];
  page: number;
  hasMore: boolean;
};
