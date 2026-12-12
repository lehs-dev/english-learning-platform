import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { useRemote } from '../../shared/api/useRemote.js';
import { SearchIcon } from '../../shared/ui/SearchIcon.jsx';
import { AudioButton } from '../self-study/StudyControls.jsx';

export default function OwlAssistant({
  data,
  patch,
  notify,
  lookup,
  onLookup,
  closeLookup,
  onTasks,
  onReport,
  onTour,
}) {
  const [open, O] = useState(false);
  const trigger = useRef(null),
    menu = useRef(null);
  useEffect(() => {
    if (lookup !== null) O(false);
  }, [lookup]);
  useEffect(() => {
    if (!open) return;
    const outside = e => {
      if (
        !menu.current?.contains(e.target) &&
        !trigger.current?.contains(e.target)
      )
        O(false);
    };
    const esc = e => {
      if (e.key === 'Escape') {
        O(false);
        trigger.current?.focus();
      }
    };
    document.addEventListener('pointerdown', outside);
    document.addEventListener('keydown', esc);
    return () => {
      document.removeEventListener('pointerdown', outside);
      document.removeEventListener('keydown', esc);
    };
  }, [open]);
  const action = fn => {
    O(false);
    fn();
  };
  return (
    <>
      <div className="utility owl61">
        {open && (
          <div
            className="owl-menu"
            id="owl-quick-menu"
            ref={menu}
          >
            <header>
              <b>Cú EStudy</b>
              <small>Trợ lý học tập của bạn</small>
            </header>
            {[
              ['📖', 'Tra từ nhanh', () => onLookup('')],
              ['✓', 'Nhiệm vụ ngày', onTasks],
              ['⚑', 'Báo lỗi', onReport],
              ['✦', 'Hướng dẫn giao diện', onTour],
            ].map(([icon, title, fn]) => (
              <button
                key={title}
                type="button"
                onClick={() => action(fn)}
              >
                <span className="owl-menu-icon">{icon}</span>
                {title}
                <span className="owl-arrow">›</span>
              </button>
            ))}
          </div>
        )}
        <button
          ref={trigger}
          type="button"
          data-tour="learner-help"
          aria-label="Trợ lý học tập EStudy"
          aria-controls={open ? 'owl-quick-menu' : undefined}
          aria-expanded={open}
          className="owl-trigger"
          onClick={() => O(!open)}
        >
          <img
            src="/owl-estudy.svg"
            alt=""
          />
          <span className="owl-dot" />
        </button>
      </div>
      {lookup !== null && (
        <DictionaryDrawer
          key={lookup.key}
          initial={lookup.query}
          {...{ data, patch, notify }}
          close={() => {
            closeLookup();
            requestAnimationFrame(() => trigger.current?.focus());
          }}
        />
      )}
    </>
  );
}
function DictionaryDrawer({ initial, data, patch, notify, close }) {
  const [query, setQuery] = useState(initial?.trim() || '');
  const [term, setTerm] = useState(query);
  const [language, setLanguage] = useState('');
  const [submitted, setSubmitted] = useState(Boolean(query));
  const [picked, setPicked] = useState(null);
  const recorded = useRef('');
  const input = useRef(null);
  const dialog = useRef(null);
  const params = new URLSearchParams({ q: term });
  if (language) params.set('language', language);
  const remote = useRemote('/demo/vocabulary?' + params, data.id);
  const waiting = term !== query.trim() || remote.loading;
  const matches = waiting ? [] : (remote.value?.items ?? []);
  const word = picked || (submitted ? matches[0] : null);

  useEffect(() => {
    if (term === query.trim()) return;
    const timer = setTimeout(() => setTerm(query.trim()), 250);
    return () => clearTimeout(timer);
  }, [query, term]);

  useEffect(() => {
    const previous = document.activeElement;
    const oldOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    input.current?.focus();
    function keys(event) {
      if (event.key === 'Escape') {
        event.preventDefault();
        close();
      }
      if (event.key !== 'Tab' || !dialog.current) return;
      const elements = [
        ...dialog.current.querySelectorAll(
          'button:not(:disabled),input,select,a[href]'
        ),
      ];
      if (event.shiftKey && document.activeElement === elements[0]) {
        event.preventDefault();
        elements.at(-1)?.focus();
      } else if (
        !event.shiftKey &&
        document.activeElement === elements.at(-1)
      ) {
        event.preventDefault();
        elements[0]?.focus();
      }
    }
    document.addEventListener('keydown', keys);
    return () => {
      document.body.style.overflow = oldOverflow;
      document.removeEventListener('keydown', keys);
      if (previous instanceof HTMLElement && document.contains(previous))
        previous.focus();
    };
  }, []);

  useEffect(() => {
    if (!word || recorded.current === word.en) return;
    recorded.current = word.en;
    if (data.dictionaryHistory?.[0] === word.en) return;
    patch(previous => ({
      dictionaryHistory: [
        word.en,
        ...(previous.dictionaryHistory || []).filter(term => term !== word.en),
      ].slice(0, 20),
    })).catch(() => {});
  }, [word?.en]);

  function edit(value) {
    setQuery(value);
    setPicked(null);
    setSubmitted(false);
    recorded.current = '';
  }

  function lookupTerm(value) {
    edit(value);
    setLanguage('');
    setTerm(value.trim());
    setSubmitted(true);
  }

  function submit(event) {
    event.preventDefault();
    setPicked(null);
    setTerm(query.trim());
    setSubmitted(true);
  }

  return createPortal(
    <div
      className="owl-scrim"
      onClick={close}
    >
      <section
        ref={dialog}
        role="dialog"
        aria-modal="true"
        aria-labelledby="owl-dict-title"
        className="owl-drawer"
        onClick={event => event.stopPropagation()}
      >
        <header className="owl-drawer-head">
          <div className="owl-avatar">
            <img
              src="/owl-estudy.svg"
              alt=""
            />
          </div>
          <div>
            <small>CÚ ESTUDY · HỌC CÙNG BẠN</small>
            <h2 id="owl-dict-title">Tra từ nhanh</h2>
          </div>
          <button
            type="button"
            className="owl-close"
            aria-label="Đóng tra từ"
            onClick={close}
          >
            ×
          </button>
        </header>
        <div className="owl-drawer-content">
          <form
            className="owl-search"
            onSubmit={submit}
          >
            <SearchIcon />
            <input
              ref={input}
              aria-label="Từ tiếng Anh hoặc nghĩa tiếng Việt"
              placeholder="Nhập từ hoặc nghĩa…"
              maxLength={160}
              value={query}
              onChange={event => edit(event.target.value)}
            />
            <button
              type="submit"
              disabled={!query.trim()}
            >
              Tra từ
            </button>
          </form>
          <label>
            Ngôn ngữ tra cứu
            <select
              value={language}
              onChange={event => {
                setLanguage(event.target.value);
                setPicked(null);
                setSubmitted(false);
                recorded.current = '';
              }}
            >
              <option value="">Tiếng Anh và tiếng Việt</option>
              <option value="en">Tiếng Anh</option>
              <option value="vi">Tiếng Việt</option>
            </select>
          </label>
          <p className="owl-muted">
            Kho từ nội bộ EStudy
            {remote.value &&
              ' · ' + remote.value.total.toLocaleString('vi-VN') + ' từ'}
          </p>
          {word && (
            <WordDefinition
              word={word}
              {...{ data, patch, notify }}
            />
          )}
          {!word && waiting && <p role="status">Đang tra từ…</p>}
          {!word && !waiting && remote.error && (
            <p role="alert">
              {remote.error}{' '}
              <button
                type="button"
                onClick={() => remote.reload().catch(() => {})}
              >
                Thử lại
              </button>
            </p>
          )}
          {!word &&
            !waiting &&
            !remote.error &&
            query.trim() &&
            (matches.length > 0 ? (
              <div
                className="owl-suggestions"
                aria-label="Kết quả gợi ý"
              >
                {matches.slice(0, 12).map(match => (
                  <button
                    type="button"
                    key={match.id}
                    onClick={() => setPicked(match)}
                  >
                    <b>{match.en}</b>
                    <small>{match.vi}</small>
                  </button>
                ))}
              </div>
            ) : (
              <div className="owl-empty">
                <b>Chưa tìm thấy từ này</b>
                <p>Thử từ ngắn hơn hoặc đổi ngôn ngữ tra cứu.</p>
                {remote.value?.suggestions.length > 0 && (
                  <div className="owl-related">
                    <small>CÓ PHẢI BẠN MUỐN TRA?</small>
                    <div>
                      {remote.value.suggestions.map(match => (
                        <button
                          key={match.id}
                          type="button"
                          onClick={() => lookupTerm(match.en)}
                        >
                          {match.en}
                        </button>
                      ))}
                    </div>
                  </div>
                )}
              </div>
            ))}
          {!word && !query.trim() && !waiting && !remote.error && (
            <>
              <div className="owl-empty">
                <img
                  src="/owl-estudy.svg"
                  alt=""
                />
                <b>Cần tra một từ?</b>
                <p>
                  Tìm nghĩa, nghe phát âm và lưu vào bộ từ mà không cần rời bài
                  học.
                </p>
              </div>
              {data.dictionaryHistory?.length > 0 && (
                <div className="owl-related">
                  <div className="study-between">
                    <small>TRA GẦN ĐÂY</small>
                    <button
                      type="button"
                      onClick={() =>
                        patch({ dictionaryHistory: [] }).catch(() => {})
                      }
                    >
                      Xóa lịch sử
                    </button>
                  </div>
                  <div>
                    {data.dictionaryHistory.map(term => (
                      <button
                        key={term}
                        type="button"
                        onClick={() => lookupTerm(term)}
                      >
                        {term}
                      </button>
                    ))}
                  </div>
                </div>
              )}
              {matches.length > 0 && (
                <div className="owl-related">
                  <small>GỢI Ý TỪ VỰNG</small>
                  <div>
                    {matches.slice(0, 6).map(match => (
                      <button
                        key={match.id}
                        type="button"
                        onClick={() => lookupTerm(match.en)}
                      >
                        {match.en}
                      </button>
                    ))}
                  </div>
                </div>
              )}
            </>
          )}
          {word && matches.some(match => match.id !== word.id) && (
            <div className="owl-related">
              <small>KẾT QUẢ KHÁC</small>
              <div>
                {matches
                  .filter(match => match.id !== word.id)
                  .slice(0, 6)
                  .map(match => (
                    <button
                      key={match.id}
                      type="button"
                      onClick={() => setPicked(match)}
                    >
                      {match.en}
                    </button>
                  ))}
              </div>
            </div>
          )}
        </div>
        <footer className="owl-drawer-foot">
          <a
            href="#/tu-vung?tab=cua-toi"
            onClick={close}
          >
            ☆ Từ vựng của tôi ({data.saved.length}) →
          </a>
        </footer>
      </section>
    </div>,
    document.body
  );
}

function WordDefinition({ word, data, patch, notify }) {
  const saved = data.saved.includes(word.en);
  function toggleSaved() {
    patch(previous => ({
      saved: previous.saved.includes(word.en)
        ? previous.saved.filter(term => term !== word.en)
        : [...previous.saved, word.en],
    }))
      .then(() => notify(saved ? 'Đã bỏ lưu từ' : 'Đã lưu vào từ vựng của tôi'))
      .catch(() => {});
  }

  function addToSet(event) {
    const id = event.target.value;
    if (!id) return;
    patch(previous => ({
      saved: [...new Set([...previous.saved, word.en])],
      customSets: previous.customSets.map(set =>
        set.id === id
          ? { ...set, words: [...new Set([...set.words, word.en])] }
          : set
      ),
    }))
      .then(() => notify('Đã thêm vào bộ từ'))
      .catch(() => {});
  }

  return (
    <article className="owl-word">
      <div className="owl-word-top">
        <div>
          <h3>{word.en}</h3>
          <p>
            {[word.ipa, word.type, word.levels?.join(' · ') || word.level]
              .filter(Boolean)
              .join(' · ')}
          </p>
          {word.ipaUS && word.ipaUS !== word.ipa && <p>US {word.ipaUS}</p>}
        </div>
        <button
          type="button"
          aria-pressed={saved}
          className="owl-save"
          onClick={toggleSaved}
        >
          {saved ? '★ Đã lưu' : '☆ Lưu từ'}
        </button>
      </div>
      <div className="owl-sound">
        <AudioButton
          text={word.en}
          data={{ accent: 'Anh-Anh' }}
        >
          🔊 UK
        </AudioButton>
        <AudioButton
          text={word.en}
          data={{ accent: 'Anh-Mỹ' }}
        >
          🔊 US
        </AudioButton>
      </div>
      <div className="owl-meaning">
        <small>NGHĨA TIẾNG VIỆT</small>
        <h3>{word.vi}</h3>
      </div>
      {word.example && (
        <div className="owl-example">
          <small>VÍ DỤ TRONG NGỮ CẢNH</small>
          <p>{word.example}</p>
          {word.trans && <p className="owl-muted">{word.trans}</p>}
          <AudioButton
            text={word.example}
            data={data}
          >
            🔊 Nghe ví dụ
          </AudioButton>
        </div>
      )}
      {word.senses?.length > 1 && (
        <section className="owl-example">
          <small>CÁC NGHĨA THEO TỪ LOẠI</small>
          <ol>
            {word.senses.map((sense, index) => (
              <li key={sense.id || index}>
                <b>{sense.vi}</b>
                <p className="owl-muted">
                  {[sense.type, sense.level, sense.context]
                    .filter(Boolean)
                    .join(' · ')}
                </p>
                {sense.example && <p>{sense.example}</p>}
                {sense.trans && <p className="owl-muted">{sense.trans}</p>}
              </li>
            ))}
          </ol>
        </section>
      )}
      {word.collocation && (
        <section className="owl-example">
          <small>CỤM TỪ THÔNG DỤNG</small>
          <p>{word.collocation}</p>
          <AudioButton
            text={word.collocation}
            data={data}
          >
            🔊 Nghe cụm từ
          </AudioButton>
        </section>
      )}
      {word.forms?.length > 0 && (
        <section className="owl-example">
          <small>DẠNG TỪ</small>
          <p>{word.forms.join(' · ')}</p>
        </section>
      )}
      {word.synonyms?.length > 0 && (
        <section className="owl-example">
          <small>TỪ GẦN NGHĨA (TÙY NGỮ CẢNH)</small>
          <p>{word.synonyms.join(' · ')}</p>
        </section>
      )}
      {data.customSets?.length > 0 && (
        <label>
          Thêm vào bộ từ
          <select
            value=""
            onChange={addToSet}
          >
            <option value="">Chọn bộ…</option>
            {data.customSets.map(set => (
              <option
                value={set.id}
                key={set.id}
              >
                {set.name}
              </option>
            ))}
          </select>
        </label>
      )}
      {word.source && (
        <p className="owl-muted">
          {word.source} · {word.attribution}
        </p>
      )}
    </article>
  );
}
