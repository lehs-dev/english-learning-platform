export type ProgressPage<T> = {
  accountId: string;
  page: number;
  pageSize: number;
  hasMore: boolean;
  items: T[];
};
