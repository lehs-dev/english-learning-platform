import { partLabel } from './partLabel';
import { useEffect, useId, useRef, useState } from 'react';
import { useQuery } from '../../shared/api/useQuery';
import type { Schema } from '../../shared/api/v2';
import { go } from '../../shared/navigation/useHashRoute';
import { Remote } from '../../shared/ui/Remote';
import { Pronunciations } from './Pronunciations';
import { SaveWord } from './SaveWord';

type SearchProps = {
  direction: Schema['Direction'];
  onSearch: (value: string) => void;
  onPick?: (wordId: string) => void;
  initial?: string;
};

export function WordSearch({
  direction,
  onSearch,
  onPick,
  initial = '',
}: SearchProps) {
  const id = useId();
  const [text, edit] = useState(initial);
  const [term, query] = useState('');
  const [open, toggle] = useState(false);
  const [index, select] = useState(-1);
  const typed = text.trim();
  useEffect(() => {
    if (!open || !typed) return;
    const timer = setTimeout(() => query(typed), 220);
    return () => clearTimeout(timer);
  }, [typed, open]);
  const matches = useQuery(
    'searchDictionary',
    open && term && term === typed
      ? { query: { q: term, direction, limit: 6 } }
      : null
  );
  const words = matches.value?.items ?? [];
  const active = words[index];
  function close() {
    toggle(false);
    select(-1);
    query('');
  }
  function choose(w: Schema['WordSummary']) {
    close();
    edit(w.headword);
    if (onPick) onPick(w.wordId);
    else {
      onSearch('');
      go('/dictionary/' + w.wordId);
    }
  }
  return (
    <form
      className="bar word-search"
      role="search"
      onBlur={e => {
        if (!e.currentTarget.contains(e.relatedTarget)) close();
      }}
      onSubmit={e => {
        e.preventDefault();
        if (active) choose(active);
        else if (typed) {
          close();
          onSearch(typed);
        }
      }}
    >
      <input
        type="search"
        aria-label="Nhập từ cần tra"
        placeholder={
          direction === 'EnVi'
            ? 'Tra từ tiếng Anh…'
            : 'Tìm theo nghĩa tiếng Việt…'
        }
        required
        autoComplete="off"
        aria-autocomplete="list"
        aria-controls={open ? id : undefined}
        aria-activedescendant={active ? id + '-' + index : undefined}
        value={text}
        onChange={e => {
          edit(e.target.value);
          select(-1);
          toggle(!!e.target.value.trim());
        }}
        onKeyDown={e => {
          if (e.nativeEvent.isComposing) return;
          if (e.key === 'Escape' && open) {
            e.preventDefault();
            e.stopPropagation();
            close();
          }
          if (e.key === 'ArrowDown' || e.key === 'ArrowUp') {
            e.preventDefault();
            toggle(!!typed);
            if (words.length)
              select(
                e.key === 'ArrowDown'
                  ? (index + 1) % words.length
                  : index <= 0
                    ? words.length - 1
                    : index - 1
              );
          }
        }}
      />
      <button disabled={!typed}>Tìm</button>
      {open && (
        <div
          className="word-menu"
          id={id}
          role="listbox"
          aria-label="Từ gợi ý"
        >
          {matches.error ? (
            <p>Không tải được gợi ý. Nhấn Tìm để thử lại.</p>
          ) : !matches.value ? (
            <p>Đang tra từ…</p>
          ) : !words.length ? (
            <p>Chưa có từ phù hợp.</p>
          ) : (
            words.map((w, i) => (
              <button
                type="button"
                tabIndex={-1}
                key={w.wordId}
                role="option"
                id={id + '-' + i}
                aria-selected={index === i}
                onMouseDown={e => e.preventDefault()}
                onClick={() => choose(w)}
              >
                <b>{w.headword}</b> {w.shortMeaningVi}
              </button>
            ))
          )}
        </div>
      )}
    </form>
  );
}

// The lookup only receives explicitly selected, visible words. Never pass the exercise draft.
export function LessonLookup({
  term,
  close,
}: {
  term: string;
  close: () => void;
}) {
  const dialog = useRef<HTMLDialogElement>(null);
  const [q, search] = useState(term);
  const [id, pick] = useState('');
  const results = useQuery(
    'searchDictionary',
    q && !id ? { query: { q, direction: 'EnVi', limit: 8 } } : null
  );
  const items = results.value?.items ?? [];
  const wordId =
    id || items.find(w => w.headword.toLowerCase() === q.toLowerCase())?.wordId;
  const data = useQuery('getWord', wordId ? { path: { wordId } } : null);
  useEffect(() => {
    dialog.current?.showModal();
  }, []);
  return (
    <dialog
      ref={dialog}
      className="word-dialog"
      aria-label="Tra từ trong bài"
      onClose={close}
      onKeyDown={e => {
        if (e.key === 'Escape' && !e.nativeEvent.isComposing) {
          e.preventDefault();
          e.currentTarget.close();
        }
      }}
    >
      <div className="bar">
        <h2>Tra từ trong bài</h2>
        <button onClick={() => dialog.current?.close()}>Đóng</button>
      </div>
      <WordSearch
        initial={term}
        direction="EnVi"
        onSearch={t => {
          pick('');
          search(t);
        }}
        onPick={pick}
      />
      {wordId ? (
        <Remote data={data}>
          {w => (
            <div className="stack">
              <div>
                <h2 lang="en">{w.headword}</h2>
                <p>{w.shortMeaningVi}</p>
              </div>
              <Pronunciations word={w} />
              {w.groups.map((group, i) => (
                <div key={i}>
                  <b>{partLabel(group.partOfSpeech)}</b>
                  {group.senses.slice(0, 2).map(s => (
                    <div key={s.senseId}>
                      <p>{s.meaningVi}</p>
                      {s.examples.slice(0, 1).map((ex, i) => (
                        <blockquote key={i}>
                          {ex.textEn}
                          <br />
                          {ex.textVi}
                        </blockquote>
                      ))}
                    </div>
                  ))}
                </div>
              ))}
              <SaveWord wordId={w.wordId} />
            </div>
          )}
        </Remote>
      ) : (
        q && (
          <Remote data={results}>
            {() =>
              items.length ? (
                <div className="stack">
                  {items.map(w => (
                    <button
                      key={w.wordId}
                      onClick={() => pick(w.wordId)}
                    >
                      {w.headword} · {w.shortMeaningVi}
                    </button>
                  ))}
                </div>
              ) : (
                <p>Chưa tìm thấy từ này. Thử dạng nguyên thể.</p>
              )
            }
          </Remote>
        )
      )}
    </dialog>
  );
}

export function WordTokens({
  text,
  lookup,
}: {
  text: string;
  lookup: (term: string) => void;
}) {
  return (
    <>
      {text.split(/([A-Za-z]+(?:[-'’][A-Za-z]+)*)/g).map((s, i) =>
        i % 2 ? (
          <button
            type="button"
            className="word-token"
            key={i}
            onClick={() => lookup(s)}
          >
            {s}
          </button>
        ) : (
          s
        )
      )}
    </>
  );
}
