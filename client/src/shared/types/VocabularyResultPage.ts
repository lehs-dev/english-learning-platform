export type VocabularyResultPage<T> = {
  accountId: string;
  items: T[];
  hasMore: boolean;
};
