import '../../styles/vocabulary.css';
import { VocabularyBank } from './vocabulary/VocabularyBank.jsx';
import { VocabularyHome } from './vocabulary/VocabularyHome.jsx';

export function VocabularyPage(ctx) {
  return ctx.parts[1] ? (
    <VocabularyBank ctx={ctx} />
  ) : (
    <VocabularyHome ctx={ctx} />
  );
}
