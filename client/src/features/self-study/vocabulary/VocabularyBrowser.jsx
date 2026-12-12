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
  vocabularyFlashcardRoute,
} from './vocabularyRoutes.js';
import { VocabularyWordList } from './VocabularyWordList.jsx';

export function VocabularyBrowser({ ctx, bank, local, topic, suffix = '' }) {
  const { data } = ctx;
  const [query, setQuery] = useState('');
  const [debounced, setDebounced] = useState('');
  const [level, setLevel] = useState('');
  const [page, setPage] = useState(() => readVocabularyPage(ctx.params));
  const params = new URLSearchParams({ page: String(page) });
  if (bank) params.set('bank', bank);
  if (level) params.set('level', level);
  if (topic) params.set('topic', topic);
  if (debounced) params.set('q', debounced);
  const remote = useRemote(
    local ? null : '/demo/vocabulary?' + params,
    data.id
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
    <>
      {bank && batchPages > 0 && (
        <section className="study-card vocab-batches">
          <div className="study-between">
            <h2>Chọn lượt học</h2>
            <span className="study-tag">
              {formatVocabularyCount(batchCount)} từ ·{' '}
              {formatVocabularyCount(batchPages)} lượt
            </span>
          </div>
          <div className="vocab-batch-grid">
            {Array.from({ length: batchEnd - batchStart + 1 }, (_, index) => {
              const batch = batchStart + index;
              return (
                <Link
                  to={vocabularyFlashcardRoute(bank, suffix) + '?luot=' + batch}
                  key={batch}
                >
                  <b>Lượt {batch}</b>
                  <small>
                    {Math.min(
                      vocabularyPageSize,
                      batchCount - (batch - 1) * vocabularyPageSize
                    )}{' '}
                    từ
                  </small>
                </Link>
              );
            })}
          </div>
          {batchPages > 1 && (
            <label className="vocab-batch-picker">
              Đến lượt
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
                    {index + 1}
                  </option>
                ))}
              </select>
            </label>
          )}
        </section>
      )}
      <div className="study-filter">
        <label className="study-search">
          <span className="study-sr-only">Tìm học liệu</span>
          <input
            type="search"
            maxLength={160}
            placeholder="Nhập từ hoặc nghĩa…"
            value={query}
            onChange={event => {
              setQuery(event.target.value);
              setPage(1);
            }}
          />
        </label>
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
        {hasResults && (
          <small aria-live="polite">{formatVocabularyCount(count)} từ</small>
        )}
      </div>
      <div className={bank ? 'study-card' : undefined}>
        {bank && (
          <div className="study-between">
            <h2>Từ trong bộ</h2>
            {hasResults && words.length > 0 && defaultList && (
              <Link
                to={
                  vocabularyFlashcardRoute(bank, suffix) + '?luot=' + actualPage
                }
              >
                Học bằng flashcard
              </Link>
            )}
          </div>
        )}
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
      </div>
    </>
  );
}
