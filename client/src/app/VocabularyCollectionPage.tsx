import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { LearningLink } from './LearningLink';
import type { NavigateLearning } from './LearningLink';
import { addVocabularyEntry, api, ApiError } from '../shared/api';
import type {
  CourseTopic,
  VocabularyCollectionDetail,
  VocabularyEntry,
  VocabularyResultPage,
} from '../shared/api';
import type { CollectionResult } from './types/VocabularyCollection/CollectionResult';
import type { StudyMode } from './types/VocabularyCollection/StudyMode';
import { studyModes } from './types/VocabularyCollection/StudyMode';

export const vocabularyCollectionsPath = '/learn/vocabulary/collections';
const collectionApi = '/vocabulary/collections';
const partOfSpeechOptions = [
  'noun',
  'verb',
  'adjective',
  'adverb',
  'adverbial phrase',
];

export function isVocabularyCollectionsPath(path: string) {
  return (
    path === vocabularyCollectionsPath ||
    path.startsWith(vocabularyCollectionsPath + '/') ||
    path.startsWith(vocabularyCollectionsPath + '?')
  );
}

function collectionUrl(route: string, filter: URLSearchParams, page = 1) {
  const params = new URLSearchParams(filter);
  if (page > 1) params.set('page', String(page));
  const suffix = params.toString();
  return suffix ? route + '?' + suffix : route;
}

function collectionError(error: unknown) {
  if (error instanceof ApiError) {
    if (error.status === 403)
      return 'Bạn không có quyền truy cập bộ từ vựng này.';
    if (error.status === 404) return 'Không tìm thấy bộ hoặc nhóm từ vựng.';
    if (error.status === 429)
      return 'Bạn đã gửi nhiều yêu cầu. Hãy thử lại sau.';
  }
  return error instanceof Error ? error.message : 'Không tải được bộ từ vựng.';
}

async function loadCollection(
  route: string,
  signal: AbortSignal
): Promise<CollectionResult> {
  const url = new URL(route, window.location.origin);
  const path = url.pathname.slice(vocabularyCollectionsPath.length);
  const [, slug, groups, groupId, ...rest] = path.split('/');
  const page = url.searchParams.get('page') ?? '1';
  if (!path) {
    const filters = new URLSearchParams();
    for (const name of ['level', 'topic', 'q']) {
      const value = url.searchParams.get(name);
      if (value) filters.set(name, value);
    }
    filters.set('page', page);
    return {
      kind: 'catalog',
      list: await api(collectionApi + '?' + filters, undefined, signal),
    };
  }
  if (
    !slug ||
    (groups !== undefined && (groups !== 'groups' || !groupId || rest.length))
  ) {
    throw new ApiError(404, 'Không tìm thấy bộ hoặc nhóm từ vựng.');
  }
  const endpoint = collectionApi + '/' + slug;
  const details = api<VocabularyCollectionDetail>(endpoint, undefined, signal);
  if (!groupId) return { kind: 'collection', detail: await details };
  const [detail, list] = await Promise.all([
    details,
    api<VocabularyResultPage<VocabularyEntry>>(
      endpoint + '/groups/' + groupId + '?' + new URLSearchParams({ page }),
      undefined,
      signal
    ),
  ]);
  const group = detail.groups.find(
    item => item.id.toLowerCase() === groupId.toLowerCase()
  );
  if (!group) throw new ApiError(404, 'Không tìm thấy bộ hoặc nhóm từ vựng.');
  return { kind: 'group', detail, group, list };
}

export function VocabularyCollectionPage({
  accountId,
  route,
  topics,
  onNavigate,
  onUnauthorized,
}: {
  accountId: string;
  route: string;
  topics: CourseTopic[];
  onNavigate: NavigateLearning;
  onUnauthorized: () => void;
}) {
  const [result, setResult] = useState<CollectionResult | null>(null);
  const [error, setError] = useState('');
  const [reload, setReload] = useState(0);
  const heading = useRef<HTMLHeadingElement>(null);
  const unauthorizedRef = useRef(onUnauthorized);
  unauthorizedRef.current = onUnauthorized;
  const params = new URL(route, window.location.origin).searchParams;
  const page = Number(params.get('page') ?? '1');
  const title =
    result?.kind === 'group'
      ? result.group.title
      : result?.kind === 'collection'
        ? result.detail.collection.title
        : 'Bộ từ vựng';

  useEffect(() => {
    heading.current?.focus();
  }, []);
  useEffect(() => {
    const originalTitle = document.title;
    document.title = title + ' | EStudy';
    return () => {
      document.title = originalTitle;
    };
  }, [title]);
  useEffect(() => {
    const request = new AbortController();
    setResult(null);
    setError('');
    void loadCollection(route, request.signal)
      .then(value => {
        if (request.signal.aborted) return;
        const sameAccount =
          (value.kind === 'catalog' || value.kind === 'group'
            ? value.list.accountId === accountId
            : true) &&
          (value.kind === 'collection' || value.kind === 'group'
            ? value.detail.accountId === accountId
            : true);
        if (sameAccount) setResult(value);
        else unauthorizedRef.current();
      })
      .catch(failure => {
        if (request.signal.aborted) return;
        if (failure instanceof ApiError && failure.status === 401)
          unauthorizedRef.current();
        else setError(collectionError(failure));
      });
    return () => request.abort();
  }, [accountId, route, reload]);

  function filter(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const next = new URLSearchParams();
    for (const name of ['q', 'level', 'topic']) {
      const value = String(form.get(name) ?? '').trim();
      if (value) next.set(name, value);
    }
    onNavigate(collectionUrl(vocabularyCollectionsPath, next));
  }

  function movePage(next: number) {
    params.delete('page');
    onNavigate(collectionUrl(route.split('?')[0], params, next));
  }

  const collection = result?.kind === 'group' ? result.detail.collection : null;
  return (
    <section
      className="vocabulary-collections"
      aria-labelledby="vocabulary-collections-title"
    >
      <nav
        className="actions"
        aria-label="Điều hướng bộ từ vựng"
      >
        {route.split('?')[0] !== vocabularyCollectionsPath && (
          <LearningLink
            href={vocabularyCollectionsPath}
            onNavigate={onNavigate}
          >
            Tất cả bộ từ vựng
          </LearningLink>
        )}
        {collection && (
          <LearningLink
            href={
              vocabularyCollectionsPath +
              '/' +
              encodeURIComponent(collection.slug)
            }
            onNavigate={onNavigate}
          >
            {collection.title}
          </LearningLink>
        )}
        <LearningLink
          href="/learn/vocabulary"
          onNavigate={onNavigate}
        >
          Kho từ cá nhân
        </LearningLink>
      </nav>
      <h2
        id="vocabulary-collections-title"
        tabIndex={-1}
        ref={heading}
      >
        {title}
      </h2>
      {route.split('?')[0] === vocabularyCollectionsPath && (
        <form
          className="panel"
          onSubmit={filter}
        >
          <label>
            Tìm bộ từ vựng
            <input
              type="search"
              name="q"
              maxLength={160}
              defaultValue={params.get('q') ?? ''}
            />
          </label>
          <label>
            Trình độ
            <select
              name="level"
              defaultValue={params.get('level')?.toUpperCase() ?? ''}
            >
              <option value="">Tất cả trình độ</option>
              {['A1', 'A2', 'B1', 'B2', 'C1', 'C2'].map(level => (
                <option key={level}>{level}</option>
              ))}
            </select>
          </label>
          <label>
            Chủ đề
            <select
              name="topic"
              defaultValue={params.get('topic')?.toLowerCase() ?? ''}
            >
              <option value="">Tất cả chủ đề</option>
              {topics.map(topic => (
                <option
                  key={topic.slug}
                  value={topic.slug}
                >
                  {topic.name}
                </option>
              ))}
            </select>
          </label>
          <div className="actions">
            <button type="submit">Lọc bộ từ vựng</button>
            {params.size > 0 && (
              <LearningLink
                href={vocabularyCollectionsPath}
                onNavigate={onNavigate}
              >
                Xóa bộ lọc
              </LearningLink>
            )}
          </div>
        </form>
      )}
      {!result && !error && <p role="status">Đang tải bộ từ vựng…</p>}
      {error && (
        <div className="error">
          <p role="alert">{error}</p>
          <button
            type="button"
            className="secondary"
            onClick={() => setReload(value => value + 1)}
          >
            Thử lại
          </button>
        </div>
      )}
      {result?.kind === 'catalog' &&
        (result.list.items.length > 0 ? (
          <ul className="collection-links">
            {result.list.items.map(item => (
              <li key={item.id}>
                <LearningLink
                  href={
                    vocabularyCollectionsPath +
                    '/' +
                    encodeURIComponent(item.slug)
                  }
                  onNavigate={onNavigate}
                >
                  {item.title}
                </LearningLink>
              </li>
            ))}
          </ul>
        ) : (
          <p className="empty">Không có bộ từ vựng phù hợp.</p>
        ))}
      {result?.kind === 'collection' &&
        (result.detail.groups.length > 0 ? (
          <ul className="collection-links">
            {result.detail.groups.map(group => (
              <li key={group.id}>
                <LearningLink
                  href={
                    vocabularyCollectionsPath +
                    '/' +
                    encodeURIComponent(result.detail.collection.slug) +
                    '/groups/' +
                    encodeURIComponent(group.id)
                  }
                  onNavigate={onNavigate}
                >
                  {group.title}
                </LearningLink>
                <span className="muted">
                  {group.level} ·{' '}
                  {topics.find(topic => topic.slug === group.topicSlug)?.name ??
                    group.topicSlug}
                </span>
              </li>
            ))}
          </ul>
        ) : (
          <p className="empty">Bộ này chưa có nhóm từ vựng.</p>
        ))}
      {result?.kind === 'group' && (
        <GroupStudy
          entries={result.list.items}
          onUnauthorized={onUnauthorized}
          accountId={accountId}
        />
      )}
      {result &&
        result.kind !== 'collection' &&
        (page > 1 || result.list.hasMore) && (
          <div className="actions">
            <button
              type="button"
              className="secondary"
              disabled={page <= 1}
              onClick={() => movePage(page - 1)}
            >
              Trang trước
            </button>
            <button
              type="button"
              className="secondary"
              disabled={!result.list.hasMore}
              onClick={() => movePage(page + 1)}
            >
              Trang sau
            </button>
          </div>
        )}
    </section>
  );
}

function GroupStudy({
  entries,
  accountId,
  onUnauthorized,
}: {
  entries: VocabularyEntry[];
  accountId: string;
  onUnauthorized: () => void;
}) {
  const [selectedId, setSelectedId] = useState(entries[0]?.id);
  const [mode, setMode] = useState<StudyMode>('flashcard');
  const index = entries.findIndex(entry => entry.id === selectedId);
  const selected = entries[index];
  if (!selected)
    return <p className="empty">Nhóm này chưa có mục từ khả dụng.</p>;

  return (
    <div className="collection-study">
      <div>
        <h3>Mục từ trong nhóm</h3>
        {mode === 'recall' ? (
          <>
            <p>
              {index + 1} / {entries.length}
            </p>
            <div className="actions">
              <button
                type="button"
                className="secondary"
                disabled={index === 0}
                onClick={() => setSelectedId(entries[index - 1].id)}
              >
                Mục từ trước
              </button>
              <button
                type="button"
                className="secondary"
                disabled={index === entries.length - 1}
                onClick={() => setSelectedId(entries[index + 1].id)}
              >
                Mục từ sau
              </button>
            </div>
          </>
        ) : (
          <ul className="collection-terms">
            {entries.map(entry => (
              <li key={entry.id}>
                <button
                  type="button"
                  className="secondary"
                  aria-pressed={selected.id === entry.id}
                  onClick={() => setSelectedId(entry.id)}
                >
                  <span lang={entry.languageCode}>{entry.displayTerm}</span>
                  {entries.some(
                    other =>
                      other.id !== entry.id &&
                      other.displayTerm === entry.displayTerm
                  ) && <> · {entry.meaning}</>}
                </button>
              </li>
            ))}
          </ul>
        )}
      </div>
      <div className="panel collection-exercise">
        <div
          className="actions"
          role="group"
          aria-label="Chế độ học từ vựng"
        >
          {studyModes.map(({ id, label }) => (
            <button
              type="button"
              key={id}
              className="secondary"
              aria-pressed={mode === id}
              onClick={() => setMode(id)}
            >
              {label}
            </button>
          ))}
        </div>
        <StudyEntry
          key={selected.id + ':' + mode}
          entry={selected}
          mode={mode}
          accountId={accountId}
          onUnauthorized={onUnauthorized}
        />
      </div>
    </div>
  );
}

function StudyEntry({
  entry,
  mode,
  accountId,
  onUnauthorized,
}: {
  entry: VocabularyEntry;
  mode: StudyMode;
  accountId: string;
  onUnauthorized: () => void;
}) {
  const [revealed, setRevealed] = useState(false);
  const [correct, setCorrect] = useState<boolean | null>(null);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const request = useRef<AbortController | null>(null);
  useEffect(() => () => request.current?.abort(), []);
  const options = entry.partOfSpeech
    ? [...new Set([...partOfSpeechOptions, entry.partOfSpeech])].sort()
    : [];
  const showSense = mode === 'flashcard' && revealed;
  const showAnswer = mode === 'recall' && correct !== null;

  function checkRecall(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const answer = String(
      new FormData(event.currentTarget).get('answer') ?? ''
    );
    setCorrect(
      answer.normalize('NFC').trim().replace(/ +/g, ' ').toLowerCase() ===
        entry.normalizedTerm
    );
  }

  async function save() {
    if (request.current) return;
    const controller = new AbortController();
    request.current = controller;
    setSaving(true);
    setNotice('');
    setError('');
    try {
      await addVocabularyEntry(entry.id, accountId, controller.signal);
      if (!controller.signal.aborted)
        setNotice('Đã lưu đúng nghĩa này vào kho cá nhân.');
    } catch (failure) {
      if (controller.signal.aborted) return;
      if (
        failure instanceof ApiError &&
        (failure.status === 401 || failure.code === 'retention.account_changed')
      )
        onUnauthorized();
      else setError(collectionError(failure));
    } finally {
      if (!controller.signal.aborted) {
        request.current = null;
        setSaving(false);
      }
    }
  }

  return (
    <article>
      {mode !== 'recall' && (
        <h3 lang={entry.languageCode}>{entry.displayTerm}</h3>
      )}
      {mode === 'flashcard' && (
        <button
          type="button"
          className="secondary"
          aria-expanded={revealed}
          onClick={() => setRevealed(value => !value)}
        >
          {revealed ? 'Ẩn nghĩa' : 'Hiện nghĩa'}
        </button>
      )}
      {mode === 'recognition' &&
        (options.length > 0 ? (
          <div
            role="group"
            aria-label="Chọn từ loại"
          >
            <p>Chọn từ loại của mục từ.</p>
            <div className="actions">
              {options.map(option => (
                <button
                  type="button"
                  key={option}
                  className="secondary"
                  lang="en"
                  onClick={() => setCorrect(option === entry.partOfSpeech)}
                >
                  {option}
                </button>
              ))}
            </div>
          </div>
        ) : (
          <p>Mục từ này chưa có từ loại để luyện nhận diện.</p>
        ))}
      {mode === 'recall' && (
        <>
          <h3>Nhập từ theo nghĩa</h3>
          <p>{entry.meaning}</p>
          <form onSubmit={checkRecall}>
            <label>
              Đáp án
              <input
                name="answer"
                required
                maxLength={200}
                autoComplete="off"
                spellCheck={false}
              />
            </label>
            <button
              type="submit"
              className="secondary"
            >
              Kiểm tra đáp án
            </button>
          </form>
        </>
      )}
      {correct !== null && (
        <p role="status">
          {correct ? 'Đúng rồi.' : 'Chưa đúng.'}
          {showAnswer && !correct && (
            <>
              {' '}
              Đáp án là{' '}
              <span lang={entry.languageCode}>{entry.displayTerm}</span>.
            </>
          )}
        </p>
      )}
      {showSense && (
        <>
          <p>{entry.meaning}</p>
          {entry.partOfSpeech && (
            <span
              className="tag"
              lang="en"
            >
              {entry.partOfSpeech}
            </span>
          )}
          {entry.ipa && <p>IPA {entry.ipa}</p>}
          {entry.example && (
            <blockquote lang={entry.languageCode}>{entry.example}</blockquote>
          )}
        </>
      )}
      <p className="muted">
        {entry.source} · {entry.licenseCode} · {entry.attribution}
      </p>
      <button
        type="button"
        disabled={saving}
        onClick={() => void save()}
      >
        {saving ? 'Đang lưu…' : 'Thêm vào kho cá nhân'}
      </button>
      {error && (
        <p
          className="error"
          role="alert"
        >
          {error}
        </p>
      )}
      {notice && (
        <p
          className="notice"
          role="status"
        >
          {notice}
        </p>
      )}
    </article>
  );
}
