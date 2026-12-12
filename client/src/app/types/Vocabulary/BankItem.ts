import type { LearnerVocabularyItem as Item } from '../../../shared/types/LearnerVocabularyItem';
import type { VocabularyEntry as Entry } from '../../../shared/types/VocabularyEntry';

export type BankItem = { item: Item; entry: Entry | null };
