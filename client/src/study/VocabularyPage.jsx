import React, { useEffect, useState } from 'react';
import { useRemote } from '../academic';
import { ConfirmAction, Modal } from '../v6/ui';
import { AudioButton, Button, Link } from './StudyControls.jsx';
import { Runner } from './Runner.jsx';
import { HistoryPager, StudyHistory } from './StudyHistory.jsx';
import { StudyGlyph, StudyHero } from './StudyUI.jsx';
import { slug, vocabActivity, vocabTopics } from './activities.js';
import { rankWords, searchKey } from './model.js';
import './vocabulary.css';

const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
const topicNames = [
  'Du lịch',
  'Đời sống',
  'Ẩm thực',
  'Con người',
  'Giáo dục',
  'Công việc',
  'Sức khỏe',
  'Thiên nhiên',
];
const number = count => (count ?? 0).toLocaleString('vi-VN');
const dueFor = (data, word) =>
  Date.parse(data.srs?.[word.en]?.dueAt) <= Date.parse(data.calculatedAt);

export function isVocabularyFocus(parts) {
  return (
    parts[0] === 'tu-vung' &&
    (parts[1] === 'review' || (parts.length >= 3 && parts.at(-1) === 'hoc')) &&
    !parts[1]?.startsWith('giao-trinh-')
  );
}

export function VocabularyPage(ctx) {
  return ctx.parts[1] ? <WordBank ctx={ctx} /> : <VocabularyHome ctx={ctx} />;
}

function Deck({ title, count, band, to, tone, children }) {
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
        <DeckCover />
      </div>
      <div className="vocab-deck-progress">
        <div className="vocab-deck-count">
          <strong>{number(total)}</strong> từ
          <small>{number(learned)} đã học</small>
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

function DeckCover() {
  return (
    <span
      className="vocab-deck-cover"
      aria-hidden="true"
    >
      <StudyGlyph kind="Vocabulary" />
    </span>
  );
}

function VocabularyHome({ ctx }) {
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
        <PersonalBank ctx={ctx} />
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
                  <DeckCover />
                </div>
                <div className="vocab-deck-count">
                  <strong>{number(data.saved.length)}</strong> từ đã lưu
                </div>
              </a>
              {summary && (
                <>
                  <Deck
                    title="Từ vựng cốt lõi"
                    count={summary.core}
                    band="A1–B1"
                    to="/tu-vung/cot-loi"
                    tone="core"
                  >
                    Từ thường gặp trong giao tiếp, học tập và đời sống.
                  </Deck>
                  <Deck
                    title="Từ vựng mở rộng"
                    count={summary.advanced}
                    band="B2–C1"
                    to="/tu-vung/nang-cao"
                    tone="advanced"
                  >
                    Mở rộng vốn từ cho bài đọc và giao tiếp nâng cao.
                  </Deck>
                </>
              )}
            </div>
            {data.dueWords > 0 && (
              <div className="vocab-review-callout">
                <b>{number(data.dueWords)} từ đến hạn ôn</b>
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
                          <b>{topicNames[index]}</b>
                          <span className="vocab-topic-count">
                            <span>{number(progress.learned)} đã học</span>
                            <strong>{number(progress.total)} từ</strong>
                          </span>
                          <progress
                            aria-label={'Tiến độ ' + topicNames[index]}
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
            <RemoteNotice
              remote={overview}
              loading="Đang tải các bộ từ…"
            />
          </section>
          {summary && (
            <section className="study-card vocab-levels">
              <h2>Bộ từ theo trình độ</h2>
              <div className="vocab-level-grid">
                {levels
                  .filter(level => summary.levels[level]?.total > 0)
                  .map(level => (
                    <a
                      className="study-tile vocab-level-tile"
                      key={level}
                      href={'#/tu-vung/mo-rong-' + level.toLowerCase()}
                      aria-label={'Từ vựng ' + level}
                    >
                      <b>{level}</b>
                      <small>{number(summary.levels[level].total)} từ</small>
                    </a>
                  ))}
              </div>
            </section>
          )}
          <section className="study-card">
            <h2>
              Kho từ EStudy{summary && ' · ' + number(summary.total) + ' từ'}
            </h2>
            <WordBrowser ctx={ctx} />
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

function describeBank(bank, data) {
  if (bank === 'review')
    return {
      title: 'Ôn từ đến hạn',
      words: (data.savedWords || []).filter(word => dueFor(data, word)),
    };
  if (bank === 'saved')
    return { title: 'Từ đã lưu', words: data.savedWords || [] };
  if (bank.startsWith('set-')) {
    const set = data.customSets?.find(item => item.id === bank.slice(4));
    return (
      set && {
        title: set.name,
        words: (data.savedWords || []).filter(word =>
          set.words.includes(word.en)
        ),
      }
    );
  }
  if (bank.startsWith('ca-nhan-'))
    return {
      title: data.sets?.[Number(bank.slice(8))] || 'Bộ từ cũ',
      words: [],
    };
  if (bank === 'cot-loi' || bank === 'oxford-3000')
    return { title: 'Từ vựng cốt lõi' };
  if (bank === 'nang-cao' || bank === 'oxford-5000')
    return { title: 'Từ vựng mở rộng' };
  if (bank.startsWith('chu-de-')) {
    const index = vocabTopics.findIndex(topic => slug(topic) === bank.slice(7));
    return index >= 0 ? { title: topicNames[index] } : null;
  }
  if (/^(ielts|toeic|mo-rong)-(a1|a2|b1|b2|c1|c2)$/.test(bank))
    return { title: 'Từ vựng ' + bank.split('-').at(-1).toUpperCase() };
  return null;
}

function WordBank({ ctx }) {
  const { data, parts } = ctx;
  const bank = parts[1];
  const details = describeBank(bank, data);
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
      <FocusedWordBank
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
      <WordBrowser
        {...{ ctx, bank }}
        local={details.words}
        topic={legacyTopic}
        suffix={legacySuffix}
      />
    </>
  );
}

function flashRoute(bank, suffix) {
  return ['/tu-vung', bank, suffix, 'hoc'].filter(Boolean).join('/');
}

const pageSize = 20;
function readPage(params) {
  const page = Number(params.get('luot'));
  return Number.isSafeInteger(page) && page > 0 ? page : 1;
}

function FocusedWordBank({ ctx, bank, details, suffix, topic, back }) {
  const { data, params } = ctx;
  const review = bank === 'review';
  const page = review ? 1 : readPage(params);
  const query = new URLSearchParams({ bank, page: String(page) });
  if (topic) query.set('topic', topic);
  const remote = useRemote(
    details.words ? null : '/demo/vocabulary?' + query,
    data.id
  );
  const words =
    details.words?.slice((page - 1) * pageSize, page * pageSize) ??
    remote.value?.items ??
    [];
  const actualPage = remote.value?.page ?? page;
  const completionSource = [
    'tu-vung',
    bank,
    suffix,
    actualPage > 1 ? 'luot-' + actualPage : '',
  ]
    .filter(Boolean)
    .join('/');
  const activity = vocabActivity(
    words,
    words,
    completionSource,
    details.title,
    review ? 'review' : 'flash'
  );
  const library = ['/tu-vung', bank, suffix].filter(Boolean).join('/');
  const returnTo = review
    ? back
    : library + (actualPage > 1 ? '?luot=' + actualPage : '');
  if (!details.words && !remote.value)
    return (
      <section className="study-card vocab-focus-loading">
        <Link to={returnTo}>← Về bộ từ</Link>
        <RemoteNotice
          remote={remote}
          loading="Đang tải flashcard…"
        />
      </section>
    );
  return (
    <Runner
      key={activity.id}
      activity={activity}
      ctx={ctx}
      back={returnTo}
      flashCards={{
        label: review ? 'Ôn đến hạn' : 'Lượt ' + actualPage,
        words: [...(data.savedWords || []), ...words],
        next:
          !review &&
          (remote.value?.pages ??
            Math.ceil((details.words?.length ?? 0) / pageSize)) > actualPage
            ? flashRoute(bank, suffix) + '?luot=' + (actualPage + 1)
            : null,
      }}
    />
  );
}

function WordBrowser({ ctx, bank, local, topic, suffix = '' }) {
  const { data } = ctx;
  const [query, setQuery] = useState('');
  const [debounced, setDebounced] = useState('');
  const [level, setLevel] = useState('');
  const [page, setPage] = useState(() => readPage(ctx.params));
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
    eligible && (query.trim() ? rankWords(eligible, query) : eligible);
  const localPages = localWords
    ? Math.max(1, Math.ceil(localWords.length / pageSize))
    : 1;
  const actualPage = localWords
    ? Math.min(page, localPages)
    : (remote.value?.page ?? page);
  const words = localWords
    ? localWords.slice((actualPage - 1) * pageSize, actualPage * pageSize)
    : (remote.value?.items ?? []);
  const count = localWords?.length ?? remote.value?.count;
  const pages = localWords ? localPages : (remote.value?.pages ?? 1);
  const hasResults =
    Boolean(local || remote.value) &&
    Boolean(local || debounced === query.trim());
  const batchCount = local ? local.length : (remote.value?.bankTotal ?? 0);
  const batchPages = Math.ceil(batchCount / pageSize);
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
              {number(batchCount)} từ · {number(batchPages)} lượt
            </span>
          </div>
          <div className="vocab-batch-grid">
            {Array.from({ length: batchEnd - batchStart + 1 }, (_, index) => {
              const batch = batchStart + index;
              return (
                <Link
                  to={flashRoute(bank, suffix) + '?luot=' + batch}
                  key={batch}
                >
                  <b>Lượt {batch}</b>
                  <small>
                    {Math.min(pageSize, batchCount - (batch - 1) * pageSize)} từ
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
          {levels.map(item => (
            <option key={item}>{item}</option>
          ))}
        </select>
        {hasResults && <small aria-live="polite">{number(count)} từ</small>}
      </div>
      <div className={bank ? 'study-card' : undefined}>
        {bank && (
          <div className="study-between">
            <h2>Từ trong bộ</h2>
            {hasResults && words.length > 0 && defaultList && (
              <Link to={flashRoute(bank, suffix) + '?luot=' + actualPage}>
                Học bằng flashcard
              </Link>
            )}
          </div>
        )}
        <RemoteNotice
          remote={remote}
          loading="Đang tải từ vựng…"
        />
        {hasResults && (
          <>
            <WordRows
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

function RemoteNotice({ remote, loading }) {
  return (
    <>
      {remote.loading && <p role="status">{loading}</p>}
      {remote.error && (
        <p role="alert">
          {remote.error}{' '}
          <Button onClick={() => remote.reload().catch(() => {})}>
            Thử lại
          </Button>
        </p>
      )}
    </>
  );
}

function WordRows({ words, ctx, empty, manage = false }) {
  const { data, patch, notify, openDictionary } = ctx;
  const [selected, setSelected] = useState('');
  const sets = data.customSets || [];
  if (!words.length) return <p className="muted">{empty}</p>;
  return (
    <>
      {manage && sets.length > 0 && (
        <select
          aria-label="Chọn bộ từ"
          value={selected}
          onChange={event => setSelected(event.target.value)}
        >
          <option value="">Chọn bộ để thêm từ</option>
          {sets.map(set => (
            <option
              key={set.id}
              value={set.id}
            >
              {set.name}
            </option>
          ))}
        </select>
      )}
      <div className="study-wordlist">
        {words.map(word => {
          const saved = data.saved.includes(word.en);
          const due = data.srs?.[word.en]?.due;
          return (
            <div key={word.id}>
              <button
                type="button"
                className="study-word"
                onClick={() => openDictionary(word.en)}
              >
                <b>{word.en}</b>
                <small>
                  {[
                    word.ipaUS || word.ipa,
                    word.vi,
                    manage && due && 'Ôn ' + due,
                  ]
                    .filter(Boolean)
                    .join(' · ')}
                </small>
              </button>
              {word.level && <span className="study-tag">{word.level}</span>}
              <AudioButton
                text={word.en}
                {...{ data, notify }}
              >
                🔊 Nghe
              </AudioButton>
              {manage && sets.some(set => set.id === selected) && (
                <Button
                  onClick={() =>
                    patch(previous => ({
                      customSets: previous.customSets.map(set =>
                        set.id === selected
                          ? {
                              ...set,
                              words: [...new Set([...set.words, word.en])],
                            }
                          : set
                      ),
                    })).catch(() => {})
                  }
                >
                  Thêm vào bộ
                </Button>
              )}
              {manage ? (
                <Button
                  onClick={() =>
                    patch(previous => ({
                      saved: previous.saved.filter(term => term !== word.en),
                    })).catch(() => {})
                  }
                >
                  Bỏ lưu
                </Button>
              ) : (
                <Button
                  disabled={saved}
                  onClick={() =>
                    patch(previous => ({
                      saved: [...new Set([...previous.saved, word.en])],
                    })).catch(() => {})
                  }
                >
                  {saved ? '✓ Đã lưu' : '☆ Lưu'}
                </Button>
              )}
            </div>
          );
        })}
      </div>
    </>
  );
}

function PersonalBank({ ctx }) {
  const { data, patch, notify, openDictionary } = ctx;
  const sets = data.customSets || [];
  const [name, setName] = useState('');
  const [edit, setEdit] = useState(null);
  const [draft, setDraft] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  function setNameAvailable(value, items, except) {
    return (
      value.length >= 1 &&
      value.length <= 50 &&
      !items.some(
        set => set.id !== except && searchKey(set.name) === searchKey(value)
      )
    );
  }

  function updateSets(update) {
    return patch(previous => ({
      customSets: update(previous.customSets || []),
    }));
  }

  function create(event) {
    event.preventDefault();
    const value = name.trim();
    if (!setNameAvailable(value, sets)) {
      notify('Tên bộ từ phải riêng và dài từ 1 đến 50 ký tự.');
      return;
    }
    updateSets(items => [
      ...items,
      { id: crypto.randomUUID(), name: value, words: [] },
    ])
      .then(() => {
        setName('');
        notify('Đã tạo bộ từ.');
      })
      .catch(() => {});
  }

  function openEdit(set, action) {
    setEdit({ set, action });
    setDraft(set.name);
    setError('');
  }

  function closeEdit() {
    if (!busy) setEdit(null);
  }

  async function saveEdit() {
    if (busy || !edit) return;
    const { set, action } = edit;
    const value = draft.trim();
    setBusy(true);
    setError('');
    try {
      await updateSets(items => {
        if (action === 'remove')
          return items.filter(item => item.id !== set.id);
        if (!setNameAvailable(value, items, set.id))
          throw new Error('Tên bộ từ phải riêng và dài từ 1 đến 50 ký tự.');
        return items.map(item =>
          item.id === set.id ? { ...item, name: value } : item
        );
      });
      setEdit(null);
    } catch (failure) {
      setError(failure.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <>
      <div className="study-grid study-quick-links">
        <a
          className="study-tile"
          href="#/tu-vung/review"
        >
          <div>
            <b>Ôn từ đến hạn</b>
            <small>{number(data.dueWords)} từ cần ôn</small>
          </div>
        </a>
        <a
          className="study-tile"
          href="#/tu-vung/saved"
        >
          <div>
            <b>Tất cả từ đã lưu</b>
            <small>{number(data.saved.length)} từ</small>
          </div>
        </a>
      </div>
      <section className="study-card">
        <h2>Bộ từ cá nhân</h2>
        <form
          onSubmit={create}
          className="study-actions"
        >
          <input
            aria-label="Tên bộ từ mới"
            placeholder="Tên bộ từ mới"
            maxLength={50}
            value={name}
            required
            onChange={event => setName(event.target.value)}
          />
          <button
            type="submit"
            className="btn study-primary"
          >
            Tạo bộ
          </button>
        </form>
        {sets.map(set => (
          <div
            key={set.id}
            className="study-set"
          >
            <div className="study-between">
              <b>
                {set.name} · {number(set.words.length)} từ
              </b>
              <div className="study-actions">
                <Link to={'/tu-vung/set-' + set.id}>Học bộ</Link>
                <Button onClick={() => openEdit(set, 'rename')}>Đổi tên</Button>
                <Button onClick={() => openEdit(set, 'remove')}>Xóa bộ</Button>
              </div>
            </div>
            <div className="study-actions">
              {set.words.map(term => (
                <Button
                  key={term}
                  onClick={() =>
                    updateSets(items =>
                      items.map(item =>
                        item.id === set.id
                          ? {
                              ...item,
                              words: item.words.filter(word => word !== term),
                            }
                          : item
                      )
                    ).catch(() => {})
                  }
                >
                  {term} ×
                </Button>
              ))}
            </div>
          </div>
        ))}
        {data.sets?.length > 0 && (
          <p className="muted">Tên bộ cũ V4: {data.sets.join(', ')}.</p>
        )}
      </section>
      <section className="study-card">
        <h2>Từ đã lưu</h2>
        <WordRows
          words={data.savedWords || []}
          ctx={ctx}
          empty="Chưa có từ đã lưu."
          manage
        />
        {!data.saved.length && (
          <Button onClick={() => openDictionary('')}>Tra từ ngay</Button>
        )}
      </section>
      {edit?.action === 'rename' && (
        <Modal
          title="Đổi tên bộ từ"
          close={closeEdit}
        >
          <form
            className="academic-form"
            onSubmit={event => {
              event.preventDefault();
              saveEdit();
            }}
          >
            <label>
              Tên bộ từ
              <input
                value={draft}
                onChange={event => setDraft(event.target.value)}
                required
                maxLength={50}
                disabled={busy}
              />
            </label>
            {error && (
              <p
                className="v6-error"
                role="alert"
              >
                {error}
              </p>
            )}
            <div className="v6-actions">
              <Button
                onClick={closeEdit}
                disabled={busy}
              >
                Hủy
              </Button>
              <button
                className="btn study-primary"
                type="submit"
                disabled={busy || !draft.trim()}
              >
                {busy ? 'Đang lưu…' : 'Lưu tên'}
              </button>
            </div>
          </form>
        </Modal>
      )}
      {edit?.action === 'remove' && (
        <ConfirmAction
          title="Xóa bộ từ"
          danger
          confirmLabel="Xóa bộ"
          message={`Xóa bộ “${edit.set.name}”? Từ đã lưu và lịch ôn vẫn được giữ.`}
          close={closeEdit}
          onConfirm={saveEdit}
          busy={busy}
          error={error}
        />
      )}
    </>
  );
}
