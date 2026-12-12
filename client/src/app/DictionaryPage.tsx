import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { addVocabularyEntry, api, ApiError } from '../shared/api';
import type { Actor } from '../shared/api';
import type { SearchPage } from './types/Dictionary/SearchPage';
import type { Sense } from './types/Dictionary/Sense';

export function DictionaryPage({
  accountId,
  onUnauthorized,
}: {
  accountId: string;
  onUnauthorized: () => void;
}) {
  const [query, setQuery] = useState('');
  const [result, setResult] = useState<SearchPage | null>(null);
  const [detail, setDetail] = useState<Sense | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [audioError, setAudioError] = useState(false);
  const request = useRef<AbortController | null>(null);
  const writing = useRef(false);
  async function load<T>(
    read: (signal: AbortSignal) => Promise<T>,
    accept: (value: T) => void
  ) {
    request.current?.abort();
    const controller = new AbortController();
    request.current = controller;
    setBusy(true);
    setError('');
    setNotice('');
    try {
      const value = await read(controller.signal);
      const actor = await api<Actor>('/auth/me', undefined, controller.signal);
      if (controller.signal.aborted) return;
      if (actor.id !== accountId) {
        onUnauthorized();
        return;
      }
      accept(value);
    } catch (e) {
      if (!controller.signal.aborted) {
        if (e instanceof ApiError && e.status === 401) onUnauthorized();
        else {
          if (e instanceof ApiError && e.code === 'retention.account_changed') {
            setDetail(null);
            setResult(null);
          }
          setError(e instanceof Error ? e.message : 'Không tải được từ điển.');
        }
      }
    } finally {
      if (!controller.signal.aborted) setBusy(false);
    }
  }

  const lookup = (term: string, signal: AbortSignal) =>
    api<SearchPage>(
      '/dictionary?' + new URLSearchParams({ q: term, limit: '20' }),
      undefined,
      signal
    );
  const readSense = (id: string, signal: AbortSignal) =>
    api<Sense>('/dictionary/' + encodeURIComponent(id), undefined, signal);

  const acceptResults = (value: SearchPage) => {
    if (value.accountId !== accountId)
      throw new Error('Tài khoản đã thay đổi. Hãy tải lại.');
    setResult(value);
  };
  const acceptSense = (id: string, value: Sense) => {
    if (value.id !== id) throw new Error('Phản hồi không đúng mục từ.');
    setDetail(value);
  };

  useEffect(() => {
    const restore = () => {
      if (window.location.pathname !== '/learn/dictionary') return;
      const params = new URLSearchParams(window.location.search);
      const term = params.get('q') ?? '';
      const id = params.get('sense');
      setQuery(term);
      setResult(null);
      setDetail(null);
      setAudioError(false);
      setNotice('');
      setError('');
      if (!term && !id) {
        request.current?.abort();
        setBusy(false);
        return;
      }
      void load(
        signal =>
          Promise.all([
            term ? lookup(term, signal) : null,
            id ? readSense(id, signal) : null,
          ]),
        ([results, sense]) => {
          if (results) acceptResults(results);
          if (sense && id) acceptSense(id, sense);
        }
      );
    };
    restore();
    window.addEventListener('popstate', restore);
    return () => {
      request.current?.abort();
      window.removeEventListener('popstate', restore);
    };
  }, [accountId, onUnauthorized]);

  function navigate(term: string, id?: string) {
    const params = new URLSearchParams();
    if (term) params.set('q', term);
    if (id) params.set('sense', id);
    const suffix = params.size > 0 ? '?' + params : '';
    if (suffix !== window.location.search)
      window.history.pushState(null, '', window.location.pathname + suffix);
  }

  function search(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (writing.current) return;
    setResult(null);
    setDetail(null);
    navigate(query);
    void load(signal => lookup(query, signal), acceptResults);
  }

  function open(id: string) {
    if (writing.current) return;
    setDetail(null);
    setAudioError(false);
    navigate(new URLSearchParams(window.location.search).get('q') ?? '', id);
    void load(
      signal => readSense(id, signal),
      value => acceptSense(id, value)
    );
  }

  async function save() {
    if (!detail || writing.current || busy) return;
    const id = detail.id;
    writing.current = true;
    try {
      await load(
        signal => addVocabularyEntry(id, accountId, signal),
        () => {
          setNotice('Đã lưu đúng nghĩa này vào kho cá nhân.');
        }
      );
    } finally {
      writing.current = false;
    }
  }

  return (
    <section
      className="dictionary"
      aria-label="Từ điển"
    >
      <h2>Từ điển</h2>
      <form
        className="panel"
        onSubmit={search}
      >
        <label>
          Tra từ
          <input
            type="search"
            value={query}
            onChange={e => setQuery(e.target.value)}
            required
            maxLength={200}
          />
        </label>
        <button disabled={busy}>Tra cứu</button>
      </form>
      {busy && <p role="status">Đang xử lý…</p>}
      {error && (
        <p
          role="alert"
          className="error"
        >
          {error}
        </p>
      )}
      {notice && (
        <p
          role="status"
          className="notice"
        >
          {notice}
        </p>
      )}
      {result && result.items.length === 0 && (
        <p role="status">Không tìm thấy từ phù hợp.</p>
      )}
      <div className="dictionary-layout">
        {result && result.items.length > 0 && (
          <div className="dictionary-results">
            <ul className="dictionary-senses">
              {result.items.map(item => (
                <li key={item.id}>
                  <button
                    type="button"
                    className="secondary"
                    disabled={busy}
                    aria-pressed={detail?.id === item.id}
                    onClick={() => open(item.id)}
                  >
                    {item.displayTerm} — {item.meaning}
                  </button>
                </li>
              ))}
            </ul>
            {result.hasMore && (
              <p>Chỉ hiển thị tối đa 20 nghĩa. Hãy thu hẹp từ khóa.</p>
            )}
          </div>
        )}
        {detail && (
          <article className="panel dictionary-detail">
            <h3>{detail.displayTerm}</h3>
            {detail.partOfSpeech && (
              <span
                className="tag"
                lang="en"
              >
                {detail.partOfSpeech}
              </span>
            )}
            <p>{detail.meaning}</p>
            {detail.ipa && <p>IPA: {detail.ipa}</p>}
            {detail.example && (
              <blockquote lang="en">{detail.example}</blockquote>
            )}
            {detail.audioUrl && !audioError ? (
              <>
                <audio
                  key={detail.id}
                  controls
                  preload="none"
                  src={detail.audioUrl}
                  onError={() => setAudioError(true)}
                  aria-label="Phát âm"
                />
                <p>
                  {detail.audioAccent} · {detail.audioAttribution} ·{' '}
                  {detail.audioLicenseCode} · {detail.audioSource}
                </p>
              </>
            ) : (
              <p className="muted">
                Chưa có audio.{' '}
                {detail.ipa ? 'Bạn có thể xem IPA ở trên.' : 'Chưa có IPA.'}
              </p>
            )}
            <p className="muted">
              Nguồn: {detail.source} · {detail.licenseCode} ·{' '}
              {detail.attribution}
            </p>
            <button
              type="button"
              disabled={busy}
              onClick={() => void save()}
            >
              Lưu vào kho từ
            </button>
          </article>
        )}
      </div>
    </section>
  );
}
