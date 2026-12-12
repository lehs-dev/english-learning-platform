import { useRemote } from '../../../shared/api/useRemote.js';
import { Link } from '../StudyControls.jsx';
import { StudyHistory } from '../StudyHistory.jsx';
import { StudyGlyph, StudyHero } from '../StudyUI.jsx';
import { slug, vocabTopics } from '../activities.js';
import { PersonalVocabulary } from './PersonalVocabulary.jsx';
import { VocabularyBrowser } from './VocabularyBrowser.jsx';
import { VocabularyLoadState } from './VocabularyLoadState.jsx';
import {
  formatVocabularyCount,
  vocabularyLevels,
  vocabularyTopicNames,
} from './vocabularyCatalog.js';

function VocabularyDeck({ title, count, band, to, tone, children }) {
  const total = count?.total ?? 0;
  const learned = count?.learned ?? 0;
  return (
    <a
      className="study-tile vocab-deck"
      data-tone={tone}
      href={'#' + to}
    >
      <div className="vocab-deck-heading">
        <div>
          <span className="study-tag">{band}</span>
          <b>{title}</b>
          <p>{children}</p>
        </div>
        <VocabularyDeckCover />
      </div>
      <div className="vocab-deck-progress">
        <div className="vocab-deck-count">
          <strong>{formatVocabularyCount(total)}</strong> từ
          <small>{formatVocabularyCount(learned)} đã học</small>
        </div>
        <progress
          aria-label={'Tiến độ ' + title}
          value={learned}
          max={total || 1}
        />
      </div>
    </a>
  );
}

function VocabularyDeckCover() {
  return (
    <span
      className="vocab-deck-cover"
      aria-hidden="true"
    >
      <StudyGlyph kind="Vocabulary" />
    </span>
  );
}

export function VocabularyHome({ ctx }) {
  const { data, params } = ctx;
  const mine = params.get('tab') === 'cua-toi';
  const overview = useRemote(
    mine ? null : '/demo/vocabulary/overview',
    data.id
  );
  const summary = overview.value;
  return (
    <>
      <StudyHero
        kind="Vocabulary"
        title="Từ vựng"
        sub="Khám phá bộ từ theo trình độ, luyện từng lượt và ôn những từ sắp quên."
      />
      <nav
        className="vocab-tabs"
        aria-label="Khu vực từ vựng"
      >
        <a
          href="#/tu-vung"
          aria-current={!mine ? 'page' : undefined}
        >
          Khám phá
        </a>
        <a
          href="#/tu-vung?tab=cua-toi"
          aria-current={mine ? 'page' : undefined}
        >
          Từ vựng của tôi
        </a>
      </nav>
      {mine ? (
        <PersonalVocabulary ctx={ctx} />
      ) : (
        <>
          <section className="study-card vocab-shelf">
            <h2>Bộ từ đề xuất</h2>
            <div className="vocab-featured">
              <a
                className="study-tile vocab-deck vocab-own-deck"
                href="#/tu-vung?tab=cua-toi"
              >
                <div className="vocab-deck-heading">
                  <div>
                    <b>Bộ từ vựng của bạn</b>
                    <p>Từ đã lưu và các bộ từ bạn tự tạo.</p>
                  </div>
                  <VocabularyDeckCover />
                </div>
                <div className="vocab-deck-count">
                  <strong>{formatVocabularyCount(data.saved.length)}</strong> từ
                  đã lưu
                </div>
              </a>
              {summary && (
                <>
                  <VocabularyDeck
                    title="Từ vựng cốt lõi"
                    count={summary.core}
                    band="A1–B1"
                    to="/tu-vung/cot-loi"
                    tone="core"
                  >
                    Từ thường gặp trong giao tiếp, học tập và đời sống.
                  </VocabularyDeck>
                  <VocabularyDeck
                    title="Từ vựng mở rộng"
                    count={summary.advanced}
                    band="B2–C1"
                    to="/tu-vung/nang-cao"
                    tone="advanced"
                  >
                    Mở rộng vốn từ cho bài đọc và giao tiếp nâng cao.
                  </VocabularyDeck>
                </>
              )}
            </div>
            {data.dueWords > 0 && (
              <div className="vocab-review-callout">
                <b>{formatVocabularyCount(data.dueWords)} từ đến hạn ôn</b>
                <Link to="/tu-vung/review">Ôn ngay</Link>
              </div>
            )}
            {summary && (
              <section className="vocab-topics">
                <h2>Học theo chủ đề</h2>
                <div className="vocab-topic-grid">
                  {vocabTopics.map((topic, index) => {
                    const progress = summary.topics[topic];
                    return (
                      progress && (
                        <a
                          className="study-tile vocab-topic-tile"
                          href={'#/tu-vung/chu-de-' + slug(topic)}
                          key={topic}
                        >
                          <b>{vocabularyTopicNames[index]}</b>
                          <span className="vocab-topic-count">
                            <span>
                              {formatVocabularyCount(progress.learned)} đã học
                            </span>
                            <strong>
                              {formatVocabularyCount(progress.total)} từ
                            </strong>
                          </span>
                          <progress
                            aria-label={
                              'Tiến độ ' + vocabularyTopicNames[index]
                            }
                            value={progress.learned}
                            max={progress.total || 1}
                          />
                        </a>
                      )
                    );
                  })}
                </div>
              </section>
            )}
            <VocabularyLoadState
              remote={overview}
              loading="Đang tải các bộ từ…"
            />
          </section>
          {summary && (
            <section className="study-card vocab-levels">
              <h2>Bộ từ theo trình độ</h2>
              <div className="vocab-level-grid">
                {vocabularyLevels
                  .filter(level => summary.levels[level]?.total > 0)
                  .map(level => (
                    <a
                      className="study-tile vocab-level-tile"
                      key={level}
                      href={'#/tu-vung/mo-rong-' + level.toLowerCase()}
                      aria-label={'Từ vựng ' + level}
                    >
                      <b>{level}</b>
                      <small>
                        {formatVocabularyCount(summary.levels[level].total)} từ
                      </small>
                    </a>
                  ))}
              </div>
            </section>
          )}
          <section className="study-card">
            <h2>
              Kho từ EStudy
              {summary && ' · ' + formatVocabularyCount(summary.total) + ' từ'}
            </h2>
            <VocabularyBrowser ctx={ctx} />
          </section>
        </>
      )}
      <StudyHistory
        accountId={data.id}
        module="Vocabulary"
      />
    </>
  );
}
