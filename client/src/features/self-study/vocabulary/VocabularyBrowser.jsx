import { useEffect, useState } from 'react';
import { useRemote } from '../../../shared/api/useRemote.js';
import { Link } from '../StudyControls.jsx';
import { HistoryPager } from '../StudyHistory.jsx';
import { rankVocabularyWords } from './rankVocabularyWords.js';
import {
  formatVocabularyCount,
  vocabularyLevels,
  vocabularyPageSize,
} from './vocabularyCatalog.js';
import { VocabularyLoadState } from './VocabularyLoadState.jsx';
import {
  readVocabularyPage,
  vocabularyPagePath,
  vocabularyFlashcardRoute,
} from './vocabularyRoutes.js';
import { VocabularyWordList } from './VocabularyWordList.jsx';

export function VocabularyBrowser({ ctx, bank, local, topic, suffix = '' }) {
  const { data } = ctx;
  const [query, setQuery] = useState('');
  const [debounced, setDebounced] = useState('');
  const [level, setLevel] = useState('');
  const [page, setPage] = useState(() => readVocabularyPage(ctx.params));
  const remote = useRemote(
    local
      ? null
      : vocabularyPagePath({ page, bank, level, topic, query: debounced }),
    data.id,
    debounced || level ? undefined : ctx.studyCache
  );
  useEffect(() => {
    if (local || debounced === query.trim()) return;
    const timer = setTimeout(() => setDebounced(query.trim()), 250);
    return () => clearTimeout(timer);
  }, [local, query, debounced]);

  const eligible = local?.filter(
    word => !level || word.level === level || word.levels?.includes(level)
  );
  const localWords =
    eligible &&
    (query.trim() ? rankVocabularyWords(eligible, query) : eligible);
  const localPages = localWords
    ? Math.max(1, Math.ceil(localWords.length / vocabularyPageSize))
    : 1;
  const actualPage = localWords
    ? Math.min(page, localPages)
    : (remote.value?.page ?? page);
  const words = localWords
    ? localWords.slice(
        (actualPage - 1) * vocabularyPageSize,
        actualPage * vocabularyPageSize
      )
    : (remote.value?.items ?? []);
  const count = localWords?.length ?? remote.value?.count;
  const pages = localWords ? localPages : (remote.value?.pages ?? 1);
  const hasResults =
    Boolean(local || remote.value) &&
    Boolean(local || debounced === query.trim());
  const batchCount = local ? local.length : (remote.value?.bankTotal ?? 0);
  const batchPages = Math.ceil(batchCount / vocabularyPageSize);
  const defaultList = !query.trim() && !level;
  const batchStart = Math.max(1, actualPage - 2);
  const batchEnd = Math.min(batchPages, batchStart + 4);

  return (
    <div className="vocab-browser">
      {bank && batchPages > 0 && (
        <section className="vocab-batch-panel">
          <div className="vocab-panel-heading">
            <div>
              <span className="vocab-kicker">Lộ trình của bộ từ</span>
              <h2>Chọn lượt học</h2>
            </div>
            <span className="vocab-panel-stat">
              {formatVocabularyCount(batchCount)} từ{' '}
              <span aria-hidden="true">·</span>{' '}
              {formatVocabularyCount(batchPages)} lượt
            </span>
          </div>
          <div className="vocab-batch-grid">
            {Array.from({ length: batchEnd - batchStart + 1 }, (_, index) => {
              const batch = batchStart + index;
              const current = batch === actualPage;
              return (
                <Link
                  className={current ? 'vocab-batch is-current' : 'vocab-batch'}
                  to={vocabularyFlashcardRoute(bank, suffix) + '?luot=' + batch}
                  key={batch}
                >
                  <span className="vocab-batch-number">
                    {String(batch).padStart(2, '0')}
                  </span>
                  <span>
                    <b>Lượt {batch}</b>
                    <small>
                      {Math.min(
                        vocabularyPageSize,
                        batchCount - (batch - 1) * vocabularyPageSize
                      )}{' '}
                      từ
                    </small>
                  </span>
                  <span
                    className="vocab-batch-arrow"
                    aria-hidden="true"
                  >
                    ↗
                  </span>
                </Link>
              );
            })}
          </div>
          {batchPages > 1 && (
            <label className="vocab-batch-picker">
              <span>Đi đến lượt</span>
              <select
                aria-label="Đến lượt"
                value={Math.min(actualPage, batchPages)}
                onChange={event => {
                  setQuery('');
                  setDebounced('');
                  setLevel('');
                  setPage(Number(event.target.value));
                }}
              >
                {Array.from({ length: batchPages }, (_, index) => (
                  <option
                    key={index}
                    value={index + 1}
                  >
                    Lượt {index + 1}
                  </option>
                ))}
              </select>
            </label>
          )}
        </section>
      )}
      <section className="vocab-library-panel">
        <div className="vocab-panel-heading vocab-library-heading">
          <div>
            <span className="vocab-kicker">Kho từ</span>
            <h2>{bank ? 'Duyệt từ trong bộ' : 'Tìm từ để bắt đầu'}</h2>
          </div>
          {bank && hasResults && words.length > 0 && defaultList && (
            <Link
              className="btn study-primary"
              to={
                vocabularyFlashcardRoute(bank, suffix) + '?luot=' + actualPage
              }
            >
              Học bằng flashcard <span aria-hidden="true">→</span>
            </Link>
          )}
        </div>
        <div className="vocab-filter">
          <label className="vocab-search">
            <span
              className="vocab-search-icon"
              aria-hidden="true"
            >
              ⌕
            </span>
            <span className="study-sr-only">Tìm học liệu</span>
            <input
              type="search"
              maxLength={160}
              placeholder="Tìm theo từ, nghĩa hoặc chủ đề…"
              value={query}
              onChange={event => {
                setQuery(event.target.value);
                setPage(1);
              }}
            />
            {query && (
              <button
                type="button"
                className="vocab-clear-search"
                aria-label="Xóa tìm kiếm"
                onClick={() => {
                  setQuery('');
                  setPage(1);
                }}
              >
                ×
              </button>
            )}
          </label>
          <label className="vocab-select-wrap">
            <span className="study-sr-only">Trình độ</span>
            <select
              aria-label="Trình độ"
              value={level}
              onChange={event => {
                setLevel(event.target.value);
                setPage(1);
              }}
            >
              <option value="">Mọi trình độ</option>
              {vocabularyLevels.map(item => (
                <option key={item}>{item}</option>
              ))}
            </select>
          </label>
          {hasResults && (
            <span
              className="vocab-result-count"
              aria-live="polite"
            >
              {formatVocabularyCount(count)} từ
            </span>
          )}
        </div>
        <VocabularyLoadState
          remote={remote}
          loading="Đang tải từ vựng…"
        />
        {hasResults && (
          <>
            <VocabularyWordList
              words={words}
              ctx={ctx}
              empty="Không có từ phù hợp."
            />
            <HistoryPager
              page={actualPage}
              hasMore={actualPage < pages}
              onChange={setPage}
            />
          </>
        )}
      </section>
    </div>
  );
}
