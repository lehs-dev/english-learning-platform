import type { VocabularyCollectionGroup } from './VocabularyCollectionGroup';
import type { VocabularyCollection } from './VocabularyCollection';

export type VocabularyCollectionDetail = {
  accountId: string;
  collection: VocabularyCollection;
  groups: VocabularyCollectionGroup[];
};
