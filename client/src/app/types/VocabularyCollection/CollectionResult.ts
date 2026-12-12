import type { VocabularyCollectionDetail } from '../../../shared/types/VocabularyCollectionDetail';
import type { VocabularyCollectionGroup } from '../../../shared/types/VocabularyCollectionGroup';
import type { VocabularyCollection } from '../../../shared/types/VocabularyCollection';
import type { VocabularyEntry } from '../../../shared/types/VocabularyEntry';
import type { VocabularyResultPage } from '../../../shared/types/VocabularyResultPage';

export type CollectionResult =
  | { kind: 'catalog'; list: VocabularyResultPage<VocabularyCollection> }
  | { kind: 'collection'; detail: VocabularyCollectionDetail }
  | {
      kind: 'group';
      detail: VocabularyCollectionDetail;
      group: VocabularyCollectionGroup;
      list: VocabularyResultPage<VocabularyEntry>;
    };
