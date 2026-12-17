import { StudyGlyph } from '../StudyUI.jsx';
import { Link } from '../StudyControls.jsx';
import { vocabTopics } from '../activities.js';
import { VocabularyBrowser } from './VocabularyBrowser.jsx';
import { VocabularyPractice } from './VocabularyPractice.jsx';
import {
  describeVocabularyBank,
  vocabularyPageSize,
} from './vocabularyCatalog.js';
import { isVocabularyFocus } from './vocabularyRoutes.js';

export function VocabularyBank({ ctx }) {
  const { data, parts } = ctx;
  const bank = parts[1];
  const details = describeVocabularyBank(bank, data);
  if (!details)
    return (
      <section className="study-card vocab-not-found">
        <span className="vocab-kicker">404 · Vocabulary</span>
        <h1>Không tìm thấy bộ từ</h1>
        <p>Bộ từ này có thể đã được đổi tên hoặc không còn khả dụng.</p>
        <Link
          className="btn study-primary"
          to="/tu-vung"
        >
          Về Từ vựng <span aria-hidden="true">→</span>
        </Link>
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
      <header className="vocab-bank-head">
        <div className="vocab-bank-back">
          <a href={'#' + back}>← Quay lại kho từ</a>
          <span aria-hidden="true">/</span>
          <span>{personal ? 'Cá nhân' : 'Thư viện EStudy'}</span>
        </div>
        <div className="vocab-bank-main">
          <span
            className="vocab-bank-glyph"
            aria-hidden="true"
          >
            <StudyGlyph kind="Vocabulary" />
          </span>
          <div>
            <span className="vocab-kicker">Bộ học tập</span>
            <h1>{details.title}</h1>
            <p>
              {personal
                ? 'Những từ đã chọn, sẵn sàng để ôn tập theo nhịp của bạn.'
                : 'Chọn một lượt học, xem nhanh các từ và bắt đầu khi bạn đã sẵn sàng.'}
            </p>
          </div>
        </div>
        <div className="vocab-bank-meta">
          {personal && (
            <span>
              <strong>{details.words.length}</strong>
              <small>từ trong bộ</small>
            </span>
          )}
          <span>
            <strong>{vocabularyPageSize}</strong>
            <small>từ mỗi lượt</small>
          </span>
        </div>
      </header>
      <VocabularyBrowser
        {...{ ctx, bank }}
        local={details.words}
        topic={legacyTopic}
        suffix={legacySuffix}
      />
    </>
  );
}
