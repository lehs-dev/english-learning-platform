import { Link } from '../StudyControls.jsx';
import { StudyHero } from '../StudyUI.jsx';
import { vocabTopics } from '../activities.js';
import { VocabularyBrowser } from './VocabularyBrowser.jsx';
import { VocabularyPractice } from './VocabularyPractice.jsx';
import { describeVocabularyBank } from './vocabularyCatalog.js';
import { isVocabularyFocus } from './vocabularyRoutes.js';

export function VocabularyBank({ ctx }) {
  const { data, parts } = ctx;
  const bank = parts[1];
  const details = describeVocabularyBank(bank, data);
  if (!details)
    return (
      <section className="study-card">
        <h1>Không tìm thấy bộ từ</h1>
        <Link to="/tu-vung">Về Từ vựng</Link>
      </section>
    );
  const personal = Boolean(details.words);
  const back = personal ? '/tu-vung?tab=cua-toi' : '/tu-vung';
  const legacySuffix = parts[2] === 'hoc' ? '' : parts[2] || '';
  const legacyTopic =
    !personal && /^vset-\d$/.test(legacySuffix)
      ? vocabTopics[Number(legacySuffix.slice(5))]
      : null;
  if (isVocabularyFocus(parts))
    return (
      <VocabularyPractice
        ctx={ctx}
        bank={bank}
        details={details}
        topic={legacyTopic}
        suffix={legacySuffix}
        back={back}
      />
    );
  return (
    <>
      <StudyHero
        kind="Vocabulary"
        title={details.title}
        back={back}
        sub="Chọn lượt học rồi lật thẻ để ghi nhớ từng từ."
      />
      <VocabularyBrowser
        {...{ ctx, bank }}
        local={details.words}
        topic={legacyTopic}
        suffix={legacySuffix}
      />
    </>
  );
}
