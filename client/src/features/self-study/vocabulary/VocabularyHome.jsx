import { useRemote } from '../../../shared/api/useRemote.js';
import { Link } from '../StudyControls.jsx';
import { StudyGlyph } from '../StudyUI.jsx';
import { StudyHistory } from '../StudyHistory.jsx';
import { slug, vocabTopics } from '../activities.js';
import { PersonalVocabulary } from './PersonalVocabulary.jsx';
import { VocabularyBrowser } from './VocabularyBrowser.jsx';
import { VocabularyLoadState } from './VocabularyLoadState.jsx';
import {
  formatVocabularyCount,
  vocabularyLevels,
  vocabularyTopicNames,
} from './vocabularyCatalog.js';

function VocabularyIllustration({ kind = 'book' }) {
  const details =
    {
      personal: {
        accent: '#f4b45e',
        secondary: '#ffdba6',
        path: 'M5 7.5 12 4l7 3.5v9L12 20l-7-3.5v-9Z M5 7.5l7 4 7-4 M12 11.5V20',
      },
      core: {
        accent: '#2e9b83',
        secondary: '#a8e1cf',
        path: 'M6 5h9a3 3 0 0 1 3 3v11H9a3 3 0 0 0-3 3V5Zm0 0a3 3 0 0 0-3 3v11h6 M10 9h5m-5 4h5',
      },
      advanced: {
        accent: '#7661b2',
        secondary: '#d8cef5',
        path: 'M12 3 14.3 9.7 21 12l-6.7 2.3L12 21l-2.3-6.7L3 12l6.7-2.3L12 3Zm7-1 .7 2.3L22 5l-2.3.7L19 8l-.7-2.3L16 5l2.3-.7L19 2Z',
      },
      topic: {
        accent: '#267866',
        secondary: '#b9e8d6',
        path: 'M4 6.5h16v11H4z M8 10h8m-8 3h5 M7 4v2.5m10-2.5v2.5',
      },
    }[kind] || null;
  return (
    <span
      className="vocab-illustration"
      style={{
        '--illustration-accent': details.accent,
        '--illustration-secondary': details.secondary,
      }}
      aria-hidden="true"
    >
      <span className="vocab-illustration-orbit" />
      <svg
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.45"
        strokeLinecap="round"
        strokeLinejoin="round"
      >
        <path d={details.path} />
      </svg>
    </span>
  );
}

function VocabularyDeck({ title, count, band, to, tone, description, action }) {
  const total = count?.total ?? 0;
  const learned = count?.learned ?? 0;
  const progress = total
    ? Math.min(100, Math.round((learned / total) * 100))
    : 0;
  return (
    <a
      className="vocab-deck"
      data-tone={tone}
      href={'#' + to}
    >
      <div className="vocab-deck-heading">
        <span className="study-tag">{band}</span>
        <VocabularyIllustration
          kind={tone === 'core' || tone === 'advanced' ? tone : 'personal'}
        />
      </div>
      <div className="vocab-deck-copy">
        <h3>{title}</h3>
        <p>{description}</p>
      </div>
      <div className="vocab-deck-footer">
        <span>
          {count && (
            <>
              <strong>{formatVocabularyCount(total)}</strong> từ
            </>
          )}
        </span>
        <span className="vocab-deck-action">
          {action || 'Mở bộ'} <span aria-hidden="true">↗</span>
        </span>
      </div>
      {count ? (
        <>
          <div className="vocab-deck-progress">
            <span>{formatVocabularyCount(learned)} đã học</span>
            <span>{progress}%</span>
          </div>
          <progress
            aria-label={'Tiến độ ' + title}
            value={learned}
            max={total || 1}
          />
        </>
      ) : (
        <span
          className="vocab-pending-count"
          aria-hidden="true"
        />
      )}
    </a>
  );
}

function PersonalDeck({ count }) {
  return (
    <a
      className="vocab-deck vocab-deck-personal"
      href="#/tu-vung?tab=cua-toi"
    >
      <div className="vocab-deck-heading">
        <span className="study-tag">Cá nhân</span>
        <VocabularyIllustration kind="personal" />
      </div>
      <div className="vocab-deck-copy">
        <h3>Từ vựng của bạn</h3>
        <p>Tập hợp những từ bạn đã lưu và các bộ từ tự tạo.</p>
      </div>
      <div className="vocab-deck-footer">
        <span>
          <strong>{formatVocabularyCount(count)}</strong> từ đã lưu
        </span>
        <span className="vocab-deck-action">
          Quản lý <span aria-hidden="true">↗</span>
        </span>
      </div>
      <div className="vocab-deck-progress vocab-deck-progress-muted">
        <span>Tiến độ cá nhân</span>
        <span aria-hidden="true">—</span>
      </div>
    </a>
  );
}

export function VocabularyHome({ ctx }) {
  const { data, params } = ctx;
  const mine = params.get('tab') === 'cua-toi';
  const overview = useRemote(
    mine ? null : '/demo/vocabulary/overview',
    data.id,
    ctx.studyCache
  );
  const summary = overview.value;
  return (
    <>
      <section className="vocab-home-hero">
        <div className="vocab-home-hero-copy">
          <span className="vocab-eyebrow">
            <StudyGlyph kind="Vocabulary" /> Learning studio · Từ vựng
          </span>
          <h1>
            Nhớ lâu hơn,
            <br />
            <em>nói tự tin hơn.</em>
          </h1>
          <p>
            Khám phá bộ từ phù hợp với mục tiêu của bạn, học theo lượt ngắn và
            quay lại ôn đúng lúc.
          </p>
          <div
            className="vocab-hero-facts"
            aria-label="Tổng quan học tập"
          >
            <span>
              <strong>{formatVocabularyCount(data.saved.length)}</strong> từ đã
              lưu
            </span>
            <span>
              <strong>{formatVocabularyCount(data.dueWords)}</strong> từ cần ôn
            </span>
          </div>
        </div>
        <div
          className="vocab-home-hero-art"
          aria-hidden="true"
        >
          <span className="vocab-hero-spark spark-one">✦</span>
          <span className="vocab-hero-spark spark-two">✧</span>
          <span className="vocab-hero-book">
            <VocabularyIllustration kind="core" />
          </span>
          <span className="vocab-hero-orbit orbit-one" />
          <span className="vocab-hero-orbit orbit-two" />
        </div>
      </section>
      <nav
        className="vocab-tabs"
        aria-label="Khu vực từ vựng"
      >
        <a
          href="#/tu-vung"
          aria-current={!mine ? 'page' : undefined}
        >
          Khám phá <small>Kho từ theo mục tiêu</small>
        </a>
        <a
          href="#/tu-vung?tab=cua-toi"
          aria-current={mine ? 'page' : undefined}
        >
          Từ vựng của tôi{' '}
          <small>{formatVocabularyCount(data.saved.length)} từ đã lưu</small>
        </a>
      </nav>
      {mine ? (
        <PersonalVocabulary ctx={ctx} />
      ) : (
        <>
          <section className="vocab-feature-section">
            <div className="vocab-section-heading">
              <div>
                <span className="vocab-kicker">Bắt đầu từ đây</span>
                <h2>Chọn bộ từ cho phiên học hôm nay</h2>
              </div>
              <span className="vocab-section-note">Học ngắn · nhớ sâu</span>
            </div>
            <div className="vocab-featured">
              <PersonalDeck count={data.saved.length} />
              <VocabularyDeck
                title="Từ vựng cốt lõi"
                count={summary?.core}
                band="A1–B1"
                to="/tu-vung/cot-loi"
                tone="core"
                description="Những từ thường gặp trong giao tiếp, học tập và đời sống."
                action="Học bộ"
              />
              <VocabularyDeck
                title="Từ vựng mở rộng"
                count={summary?.advanced}
                band="B2–C1"
                to="/tu-vung/nang-cao"
                tone="advanced"
                description="Mở rộng vốn từ cho bài đọc và giao tiếp nâng cao."
                action="Học bộ"
              />
            </div>
            {data.dueWords > 0 && (
              <div className="vocab-review-callout">
                <span
                  className="vocab-review-icon"
                  aria-hidden="true"
                >
                  ↻
                </span>
                <div>
                  <strong>
                    {formatVocabularyCount(data.dueWords)} từ đang chờ bạn ôn
                    lại
                  </strong>
                  <small>Ôn hôm nay để giữ nhịp ghi nhớ ổn định.</small>
                </div>
                <Link
                  className="btn study-primary"
                  to="/tu-vung/review"
                >
                  Ôn ngay <span aria-hidden="true">→</span>
                </Link>
              </div>
            )}
            <VocabularyLoadState
              remote={overview}
              loading="Đang tải các bộ từ…"
            />
          </section>
          {summary && (
            <section className="vocab-topic-section">
              <div className="vocab-section-heading">
                <div>
                  <span className="vocab-kicker">Học theo ngữ cảnh</span>
                  <h2>Chủ đề gần với cuộc sống của bạn</h2>
                </div>
                <span className="vocab-section-note">8 chủ đề</span>
              </div>
              <div className="vocab-topic-grid">
                {vocabTopics.map((topic, index) => {
                  const progress = summary.topics[topic];
                  return (
                    progress && (
                      <a
                        className="vocab-topic-tile"
                        data-topic-index={index}
                        href={'#/tu-vung/chu-de-' + slug(topic)}
                        key={topic}
                      >
                        <span
                          className="vocab-topic-art"
                          aria-hidden="true"
                        >
                          <VocabularyIllustration kind="topic" />
                        </span>
                        <span className="vocab-topic-body">
                          <b>{vocabularyTopicNames[index]}</b>
                          <span>
                            {formatVocabularyCount(progress.total)} từ ·{' '}
                            {formatVocabularyCount(progress.learned)} đã học
                          </span>
                          <progress
                            aria-label={
                              'Tiến độ ' + vocabularyTopicNames[index]
                            }
                            value={progress.learned}
                            max={progress.total || 1}
                          />
                        </span>
                        <span
                          className="vocab-topic-arrow"
                          aria-hidden="true"
                        >
                          ↗
                        </span>
                      </a>
                    )
                  );
                })}
              </div>
            </section>
          )}
          {summary && (
            <section className="vocab-level-section">
              <div className="vocab-section-heading">
                <div>
                  <span className="vocab-kicker">Theo trình độ</span>
                  <h2>Chọn đúng độ khó</h2>
                </div>
                <span className="vocab-section-note">CEFR</span>
              </div>
              <div className="vocab-level-grid">
                {vocabularyLevels
                  .filter(level => summary.levels[level]?.total > 0)
                  .map(level => (
                    <a
                      className="vocab-level-tile"
                      key={level}
                      href={'#/tu-vung/mo-rong-' + level.toLowerCase()}
                      aria-label={'Từ vựng ' + level}
                    >
                      <strong>{level}</strong>
                      <span>
                        {formatVocabularyCount(summary.levels[level].total)} từ
                      </span>
                      <span aria-hidden="true">→</span>
                    </a>
                  ))}
              </div>
            </section>
          )}
          <section className="vocab-library-section">
            <div className="vocab-section-heading">
              <div>
                <span className="vocab-kicker">Tìm chính xác từ bạn cần</span>
                <h2>
                  Kho từ EStudy
                  {summary && (
                    <small> · {formatVocabularyCount(summary.total)} từ</small>
                  )}
                </h2>
              </div>
            </div>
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
