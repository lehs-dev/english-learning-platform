export type Queue = {
  accountId: string;
  page: number;
  hasMore: boolean;
  items: { id: string; submittedAt: string }[];
};
