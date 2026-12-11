import React, { useEffect, useState } from 'react';
import { useRemote } from '../academic';
import { AudioButton, Button, Link, Runner } from './Runner.jsx';
import { HistoryPager, StudyHistory } from './StudyHistory.jsx';
import { StudyGlyph, StudyHero } from './StudyUI.jsx';
import { slug, vocabActivity, vocabTopics } from './activities.js';
import { rankWords, searchKey } from './model.js';
import './vocabulary.css';

const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
const topicNames = ['Du lịch', 'Đời sống', 'Ẩm thực', 'Con người', 'Giáo dục', 'Công việc', 'Sức khỏe', 'Thiên nhiên'];
const modes = [['flash', 'Thẻ ghi nhớ'], ['meaning', 'Chọn nghĩa'], ['spell', 'Gõ từ']];
const number = count => (count ?? 0).toLocaleString('vi-VN');
const dueFor = (data, word) => Date.parse(data.srs?.[word.en]?.dueAt) <= Date.parse(data.calculatedAt);

export function VocabularyPage(ctx) {
  return ctx.parts[1] ? <WordBank ctx={ctx}/> : <VocabularyHome ctx={ctx}/>;
}

function Deck({ title, count, band, to, children }) {
  const total = count?.total ?? 0;
  const learned = count?.learned ?? 0;
  return <a className="study-tile vocab-deck" href={'#' + to}>
    <span className="study-tile-icon" aria-hidden="true"><StudyGlyph kind="Vocabulary"/></span>
    <b>{title}</b>
    <p>{children}</p>
    <div className="vocab-deck-count"><strong>{number(total)}</strong> từ <span className="study-tag">{band}</span></div>
    <progress aria-label={'Tiến độ ' + title} value={learned} max={total || 1}/>
    <small>{number(learned)} từ đã học</small>
  </a>;
}

function VocabularyHome({ ctx }) {
  const { data, params } = ctx;
  const mine = params.get('tab') === 'cua-toi';
  const overview = useRemote(mine ? null : '/demo/vocabulary/overview', data.id);
  const summary = overview.value;
  return <>
    <StudyHero kind="Vocabulary" title="Từ vựng" sub="Khám phá bộ từ theo trình độ, luyện từng lượt và ôn những từ sắp quên."/>
    <nav className="vocab-tabs" aria-label="Khu vực từ vựng">
      <a href="#/tu-vung" aria-current={!mine ? 'page' : undefined}>Khám phá</a>
      <a href="#/tu-vung?tab=cua-toi" aria-current={mine ? 'page' : undefined}>Từ vựng của tôi</a>
    </nav>
    {mine ? <PersonalBank ctx={ctx}/> : <>
      <section className="study-card">
        <h2>Bộ từ đề xuất</h2>
        <div className="vocab-featured">
          <a className="study-tile vocab-deck vocab-own-deck" href="#/tu-vung?tab=cua-toi">
            <span className="study-tile-icon" aria-hidden="true"><StudyGlyph kind="Vocabulary"/></span>
            <b>Bộ từ vựng của bạn</b>
            <p>Từ bạn lưu khi tra cứu hoặc làm bài.</p>
            <div className="vocab-deck-count"><strong>{number(data.saved.length)}</strong> từ đã lưu</div>
          </a>
          {summary && <>
            <Deck title="Từ vựng cốt lõi" count={summary.core} band="A1–B1" to="/tu-vung/cot-loi">
              Từ thường gặp trong giao tiếp, học tập và đời sống.
            </Deck>
            <Deck title="Từ vựng mở rộng" count={summary.advanced} band="B2–C1" to="/tu-vung/nang-cao">
              Mở rộng vốn từ cho bài đọc và giao tiếp nâng cao.
            </Deck>
          </>}
        </div>
        {data.dueWords > 0 && <div className="vocab-review-callout">
          <b>{number(data.dueWords)} từ đến hạn ôn</b><Link to="/tu-vung/review">Ôn ngay</Link>
        </div>}
        <RemoteNotice remote={overview} loading="Đang tải các bộ từ…"/>
      </section>
      {summary && <>
        <section className="study-card">
          <h2>Bộ từ theo trình độ</h2>
          <div className="study-feature-grid">{levels.filter(level => summary.levels[level]?.total > 0).map(level =>
            <a className="study-tile study-feature-tile" key={level} href={'#/tu-vung/mo-rong-' + level.toLowerCase()}>
              <span className="study-tile-icon" aria-hidden="true">{level}</span>
              <div><b>Từ vựng {level}</b><small>{number(summary.levels[level].total)} từ</small></div>
              <small>{number(summary.levels[level].learned)} đã học</small>
            </a>)}</div>
        </section>
        <section className="study-card">
          <h2>Học theo chủ đề</h2>
          <div className="study-grid">{vocabTopics.map((topic, index) => summary.topics[topic] && (
            <a className="study-tile" href={'#/tu-vung/chu-de-' + slug(topic)} key={topic}>
              <span className="study-tile-icon" aria-hidden="true"><StudyGlyph kind="Vocabulary"/></span>
              <div><b>{topicNames[index]}</b><small>{number(summary.topics[topic].total)} từ</small></div>
            </a>))}</div>
        </section>
      </>}
      <section className="study-card"><h2>Kho từ EStudy{summary && ' · ' + number(summary.total) + ' từ'}</h2>
        <WordBrowser ctx={ctx}/>
      </section>
    </>}
    <StudyHistory accountId={data.id} module="Vocabulary"/>
  </>;
}

function describeBank(bank, data) {
  if (bank === 'review') return { title: 'Ôn từ đến hạn', words: (data.savedWords || []).filter(word => dueFor(data, word)) };
  if (bank === 'saved') return { title: 'Từ đã lưu', words: data.savedWords || [] };
  if (bank.startsWith('set-')) {
    const set = data.customSets?.find(item => item.id === bank.slice(4));
    return set && { title: set.name, words: (data.savedWords || []).filter(word => set.words.includes(word.en)) };
  }
  if (bank.startsWith('ca-nhan-')) return { title: data.sets?.[Number(bank.slice(8))] || 'Bộ từ cũ', words: [] };
  if (bank === 'cot-loi' || bank === 'oxford-3000') return { title: 'Từ vựng cốt lõi' };
  if (bank === 'nang-cao' || bank === 'oxford-5000') return { title: 'Từ vựng mở rộng' };
  if (bank.startsWith('chu-de-')) {
    const index = vocabTopics.findIndex(topic => slug(topic) === bank.slice(7));
    return index >= 0 ? { title: topicNames[index] } : null;
  }
  if (/^(ielts|toeic|mo-rong)-(a1|a2|b1|b2|c1|c2)$/.test(bank)) return { title: 'Từ vựng ' + bank.split('-').at(-1).toUpperCase() };
  return null;
}

function WordBank({ ctx }) {
  const { data, parts } = ctx;
  const bank = parts[1];
  const details = describeBank(bank, data);
  if (!details) return <section className="study-card"><h1>Không tìm thấy bộ từ</h1><Link to="/tu-vung">Về Từ vựng</Link></section>;
  const personal = Boolean(details.words);
  const back = personal ? '/tu-vung?tab=cua-toi' : '/tu-vung';
  const legacySuffix = parts[2] === 'hoc' ? '' : parts[2] || '';
  const legacyTopic = !personal && /^vset-\d$/.test(legacySuffix) ? vocabTopics[Number(legacySuffix.slice(5))] : null;
  return <>
    <StudyHero kind="Vocabulary" title={details.title} back={back}
      sub={bank === 'review' ? number(details.words.length) + ' từ cần ôn' : undefined}/>
    <WordBrowser {...{ctx, bank, back}} local={details.words} title={details.title} topic={legacyTopic} suffix={legacySuffix}/>
  </>;
}

function WordBrowser({ ctx, bank, local, title, topic, suffix = '', back }) {
  const { data } = ctx;
  const [query, setQuery] = useState('');
  const [debounced, setDebounced] = useState('');
  const [level, setLevel] = useState('');
  const [page, setPage] = useState(1);
  const modeKey = 'estudy:study-mode:' + data.id + ':' + ctx.parts.join('/');
  const [mode, setMode] = useState(() => sessionStorage.getItem(modeKey) || 'flash');
  const review = bank === 'review';
  const params = new URLSearchParams({page: String(page)});
  if (bank) params.set('bank', bank);
  if (level) params.set('level', level);
  if (topic) params.set('topic', topic);
  if (debounced) params.set('q', debounced);
  const remote = useRemote(local ? null : '/demo/vocabulary?' + params, data.id);
  useEffect(() => {
    if (local || debounced === query.trim()) return;
    const timer = setTimeout(() => setDebounced(query.trim()), 250);
    return () => clearTimeout(timer);
  }, [local, query, debounced]);

  const eligible = local?.filter(word => !level || word.level === level || word.levels?.includes(level));
  const localWords = eligible && (query.trim() ? rankWords(eligible, query) : eligible);
  const localPages = localWords ? Math.max(1, Math.ceil(localWords.length / 20)) : 1;
  const actualPage = localWords ? Math.min(page, localPages) : remote.value?.page ?? page;
  const words = localWords ? localWords.slice((actualPage - 1) * 20, actualPage * 20) : remote.value?.items ?? [];
  const count = localWords?.length ?? remote.value?.count;
  const pages = localWords ? localPages : remote.value?.pages ?? 1;
  const hasResults = Boolean(local || remote.value) && Boolean(local || debounced === query.trim());
  const activityId = ['tu-vung', bank, suffix, actualPage > 1 ? 'luot-' + actualPage : ''].filter(Boolean).join('/');
  const practiceMode = review ? 'review' : mode;

  function chooseMode(value) {
    sessionStorage.setItem(modeKey, value);
    setMode(value);
  }

  return <>
    {bank && !review && <div className="study-modes" role="group" aria-label="Chế độ luyện">
      {modes.map(([value, label]) => <button type="button" key={value} onClick={() => chooseMode(value)}
        aria-pressed={mode === value}>{label}</button>)}
    </div>}
    <div className="study-filter">
      <label className="study-search">
        <span className="study-sr-only">Tìm học liệu</span>
        <input type="search" maxLength={160} placeholder="Nhập từ hoặc nghĩa…" value={query}
          onChange={event => { setQuery(event.target.value); setPage(1); }}/>
      </label>
      <select aria-label="Trình độ" value={level} onChange={event => { setLevel(event.target.value); setPage(1); }}>
        <option value="">Mọi trình độ</option>{levels.map(item => <option key={item}>{item}</option>)}
      </select>
      {hasResults && <small aria-live="polite">{number(count)} từ</small>}
    </div>
    {bank && hasResults && <>
      {count > 20 && <p className="study-note">Lượt này luyện {words.length} từ trong trang {actualPage}.</p>}
      <Runner key={activityId + ':' + practiceMode}
        activity={vocabActivity(words, words, activityId, title, practiceMode)} ctx={ctx} back={back}/>
    </>}
    <div className={bank ? 'study-card' : undefined}>
      {bank && <h2>Từ trong bộ</h2>}
      <RemoteNotice remote={remote} loading="Đang tải từ vựng…"/>
      {hasResults && <>
        <WordRows words={words} ctx={ctx} empty={review ? 'Không có từ đến hạn trong bộ lọc.' : 'Không có từ phù hợp.'}/>
        <HistoryPager page={actualPage} hasMore={actualPage < pages} onChange={setPage}/>
      </>}
    </div>
  </>;
}

function RemoteNotice({ remote, loading }) {
  return <>
    {remote.loading && <p role="status">{loading}</p>}
    {remote.error && <p role="alert">{remote.error}{' '}<Button onClick={() => remote.reload().catch(() => {})}>Thử lại</Button></p>}
  </>;
}

function WordRows({ words, ctx, empty, manage = false }) {
  const { data, patch, notify, openDictionary } = ctx;
  const [selected, setSelected] = useState('');
  const sets = data.customSets || [];
  if (!words.length) return <p className="muted">{empty}</p>;
  return <>
    {manage && sets.length > 0 && <select aria-label="Chọn bộ từ" value={selected} onChange={event => setSelected(event.target.value)}>
      <option value="">Chọn bộ để thêm từ</option>{sets.map(set => <option key={set.id} value={set.id}>{set.name}</option>)}
    </select>}
    <div className="study-wordlist">{words.map(word => {
      const saved = data.saved.includes(word.en);
      const due = data.srs?.[word.en]?.due;
      return <div key={word.id}>
        <button type="button" className="study-word" onClick={() => openDictionary(word.en)}>
          <b>{word.en}</b><small>{[word.ipaUS || word.ipa, word.vi, manage && due && 'Ôn ' + due].filter(Boolean).join(' · ')}</small>
        </button>
        {word.level && <span className="study-tag">{word.level}</span>}
        <AudioButton text={word.en} {...{data,notify}}>🔊 Nghe</AudioButton>
        {manage && sets.some(set => set.id === selected) && <Button onClick={() => patch(previous => ({
          customSets: previous.customSets.map(set => set.id === selected ? { ...set, words: [...new Set([...set.words, word.en])] } : set),
        })).catch(() => {})}>Thêm vào bộ</Button>}
        {manage ? <Button onClick={() => patch(previous => ({ saved: previous.saved.filter(term => term !== word.en) })).catch(() => {})}>
          Bỏ lưu
        </Button> : <Button disabled={saved} onClick={() => patch(previous => ({
          saved: [...new Set([...previous.saved, word.en])],
        })).catch(() => {})}>{saved ? '✓ Đã lưu' : '☆ Lưu'}</Button>}
      </div>;
    })}</div>
  </>;
}

function PersonalBank({ ctx }) {
  const { data, patch, notify, openDictionary } = ctx;
  const sets = data.customSets || [];
  const [name, setName] = useState('');

  function setNameAvailable(value, except) {
    return value.length >= 1 && value.length <= 50 && !sets.some(set => set.id !== except && searchKey(set.name) === searchKey(value));
  }

  function updateSets(update) {
    return patch(previous => ({ customSets: update(previous.customSets || []) }));
  }

  function create(event) {
    event.preventDefault();
    const value = name.trim();
    if (!setNameAvailable(value)) {
      notify('Tên bộ từ phải riêng và dài từ 1 đến 50 ký tự.');
      return;
    }
    updateSets(items => [...items, { id: crypto.randomUUID(), name: value, words: [] }])
      .then(() => { setName(''); notify('Đã tạo bộ từ.'); }).catch(() => {});
  }

  function rename(set) {
    const answer = prompt('Tên bộ từ mới', set.name);
    if (answer === null) return;
    const value = answer.trim();
    if (!setNameAvailable(value, set.id)) {
      notify('Tên bộ từ phải riêng và dài từ 1 đến 50 ký tự.');
      return;
    }
    updateSets(items => items.map(item => item.id === set.id ? { ...item, name: value } : item)).catch(() => {});
  }

  return <>
    <div className="study-grid study-quick-links">
      <a className="study-tile" href="#/tu-vung/review"><div><b>Ôn từ đến hạn</b><small>{number(data.dueWords)} từ cần ôn</small></div></a>
      <a className="study-tile" href="#/tu-vung/saved"><div><b>Tất cả từ đã lưu</b><small>{number(data.saved.length)} từ</small></div></a>
    </div>
    <section className="study-card">
      <h2>Bộ từ cá nhân</h2>
      <form onSubmit={create} className="study-actions">
        <input aria-label="Tên bộ từ mới" placeholder="Tên bộ từ mới" maxLength={50} value={name} required
          onChange={event => setName(event.target.value)}/>
        <button type="submit" className="btn study-primary">Tạo bộ</button>
      </form>
      {sets.map(set => <div key={set.id} className="study-set">
        <div className="study-between"><b>{set.name} · {number(set.words.length)} từ</b><div className="study-actions">
          <Link to={'/tu-vung/set-' + set.id}>Học bộ</Link><Button onClick={() => rename(set)}>Đổi tên</Button>
          <Button onClick={() => {
            if (confirm('Xóa bộ từ này? Các từ đã lưu vẫn có trong kho cá nhân.'))
              updateSets(items => items.filter(item => item.id !== set.id)).catch(() => {});
          }}>Xóa bộ</Button>
        </div></div>
        <div className="study-actions">{set.words.map(term => <Button key={term} onClick={() =>
          updateSets(items => items.map(item => item.id === set.id
            ? { ...item, words: item.words.filter(word => word !== term) } : item)).catch(() => {})}>{term} ×</Button>)}</div>
      </div>)}
      {data.sets?.length > 0 && <p className="muted">Tên bộ cũ V4: {data.sets.join(', ')}.</p>}
    </section>
    <section className="study-card"><h2>Từ đã lưu</h2>
      <WordRows words={data.savedWords || []} ctx={ctx} empty="Chưa có từ đã lưu." manage/>
      {!data.saved.length && <Button onClick={() => openDictionary('')}>Tra từ ngay</Button>}
    </section>
  </>;
}
