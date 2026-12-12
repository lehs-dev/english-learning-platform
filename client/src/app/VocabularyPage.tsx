import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { addVocabularyEntry, api, ApiError } from '../shared/api';
import type {
  VocabularyEntry as Entry,
  VocabularyResultPage as Page,
} from '../shared/api';
import type { BankItem } from './types/Vocabulary/BankItem';

export function VocabularyPage({
  accountId,
  onUnauthorized,
}: {
  accountId: string;
  onUnauthorized: () => void;
}) {
  const [query, setQuery] = useState('');
  const [prefix, setPrefix] = useState('');
  const [page, setPage] = useState(1);
  const [bankPage, setBankPage] = useState(1);
  const [entries, setEntries] = useState<Page<Entry> | null>(null);
  const [bank, setBank] = useState<Page<BankItem> | null>(null);
  const [selected, setSelected] = useState<Entry | null>(null);
  const [recall, setRecall] = useState(false);
  const [audioError, setAudioError] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const [reload, setReload] = useState(0);
  const active = useRef(false);
  const savingRef = useRef(false);
  const unauthorizedRef = useRef(onUnauthorized);
  unauthorizedRef.current = onUnauthorized;
  useEffect(() => {
    active.current = true;
    return () => {
      active.current = false;
    };
  }, []);
  const fail = (e: unknown) => {
    if (e instanceof ApiError && e.status === 401) unauthorizedRef.current();
    else setError(e instanceof Error ? e.message : 'Không tải được từ vựng.');
  };
  useEffect(() => {
    const abort = new AbortController();
    setEntries(null);
    setError('');
    void api<Page<Entry>>(
      '/vocabulary/entries?q=' + encodeURIComponent(prefix) + '&page=' + page,
      undefined,
      abort.signal
    )
      .then(value => {
        if (!abort.signal.aborted) {
          if (value.accountId === accountId) setEntries(value);
          else unauthorizedRef.current();
        }
      })
      .catch(e => {
        if (!abort.signal.aborted) fail(e);
      });
    return () => abort.abort();
  }, [accountId, prefix, page, reload]);
  useEffect(() => {
    const abort = new AbortController();
    setBank(null);
    void api<Page<BankItem>>(
      '/vocabulary?page=' + bankPage,
      undefined,
      abort.signal
    )
      .then(value => {
        if (!abort.signal.aborted) {
          if (value.accountId === accountId) setBank(value);
          else unauthorizedRef.current();
        }
      })
      .catch(e => {
        if (!abort.signal.aborted) fail(e);
      });
    return () => abort.abort();
  }, [accountId, bankPage, reload]);

  const choose = (entry: Entry) => {
    setSelected(entry);
    setRecall(false);
    setAudioError(false);
    setNotice('');
  };
  const search = (e: FormEvent) => {
    e.preventDefault();
    setPage(1);
    setPrefix(query.trim());
    setSelected(null);
    setRecall(false);
    setReload(x => x + 1);
  };
  const add = async () => {
    if (!selected || savingRef.current) return;
    savingRef.current = true;
    setSaving(true);
    setError('');
    setNotice('');
    try {
      await addVocabularyEntry(selected.id, accountId);
      if (!active.current) return;
      setNotice('Đã lưu đúng nghĩa này vào kho cá nhân.');
      setBankPage(1);
      setReload(x => x + 1);
    } catch (e) {
      if (active.current) fail(e);
    } finally {
      savingRef.current = false;
      if (active.current) setSaving(false);
    }
  };

  return (
    <section aria-label="Học từ vựng">
      <h2>Học từ vựng</h2>
      {error && (
        <p
          role="alert"
          className="error"
        >
          {error}{' '}
          <button
            type="button"
            className="secondary"
            onClick={() => setReload(x => x + 1)}
          >
            Thử lại
          </button>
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
      <form
        className="panel"
        onSubmit={search}
      >
        <label>
          Tìm từ
          <input
            type="search"
            maxLength={200}
            value={query}
            onChange={e => setQuery(e.target.value)}
          />
        </label>
        <button disabled={saving}>Tìm</button>
      </form>
      {!entries && !error && <p role="status">Đang tải mục từ…</p>}
      {entries && !entries.items.length && <p>Không có mục từ phù hợp.</p>}
      {entries && !recall && (
        <>
          <ul>
            {entries.items.map(e => (
              <li key={e.id}>
                <button
                  type="button"
                  className="secondary"
                  disabled={saving}
                  onClick={() => choose(e)}
                >
                  {e.displayTerm} · {e.partOfSpeech ?? e.senseKey} · {e.meaning}
                </button>
              </li>
            ))}
          </ul>
          <div className="actions">
            <button
              className="secondary"
              disabled={saving || page === 1}
              onClick={() => {
                setPage(p => p - 1);
                setSelected(null);
              }}
            >
              Trang trước
            </button>
            <button
              className="secondary"
              disabled={saving || !entries.hasMore}
              onClick={() => {
                setPage(p => p + 1);
                setSelected(null);
              }}
            >
              Trang sau
            </button>
          </div>
        </>
      )}
      {selected && (
        <article
          className="panel"
          aria-label="Chi tiết mục từ"
        >
          <h3>
            {selected.displayTerm} ·{' '}
            {selected.partOfSpeech ?? selected.senseKey}
          </h3>
          <button
            type="button"
            className="secondary"
            onClick={() => setRecall(r => !r)}
          >
            {recall ? 'Hiện nghĩa' : 'Ẩn nghĩa để recall'}
          </button>
          {recall ? (
            <p>Hãy tự nhớ nghĩa trước khi hiện đáp án.</p>
          ) : (
            <>
              <p>{selected.meaning}</p>
              <p>IPA: {selected.ipa ?? 'Chưa có phiên âm'}</p>
              {selected.example && <p>{selected.example}</p>}
              {selected.audioUrl &&
              /^\/api\/v1\/media\/[0-9a-f-]{36}$/i.test(selected.audioUrl) &&
              !audioError ? (
                <audio
                  key={selected.id}
                  controls
                  preload="none"
                  src={selected.audioUrl}
                  onError={() => setAudioError(true)}
                  aria-label={'Phát âm ' + selected.displayTerm}
                />
              ) : (
                <p>Chưa có audio khả dụng.</p>
              )}
              {selected.audioUrl && (
                <p className="muted">
                  Audio {selected.audioAccent ?? ''}:{' '}
                  {selected.audioAttribution} · {selected.audioLicenseCode} ·{' '}
                  {selected.audioSource}
                </p>
              )}
              <p className="muted">
                Nguồn: {selected.source} · {selected.licenseCode} ·{' '}
                {selected.attribution}
              </p>
            </>
          )}
          <button
            type="button"
            disabled={saving}
            onClick={() => void add()}
          >
            {saving ? 'Đang lưu…' : 'Thêm vào kho cá nhân'}
          </button>
        </article>
      )}
      <h2>Kho từ cá nhân</h2>
      {!bank && !error && <p role="status">Đang tải kho…</p>}
      {bank && !bank.items.length && <p>Kho từ đang trống.</p>}
      {bank && !recall && (
        <>
          <ul>
            {bank.items.map(({ item, entry }) => (
              <li key={item.id}>
                {entry ? (
                  <button
                    type="button"
                    className="secondary"
                    disabled={saving}
                    onClick={() => choose(entry)}
                  >
                    {entry.displayTerm} · {entry.meaning}
                  </button>
                ) : (
                  <span>Mục từ không còn khả dụng</span>
                )}
                <p>
                  Stage {item.stage} · Đến hạn{' '}
                  {new Date(item.dueAt).toLocaleString('vi-VN')}
                </p>
              </li>
            ))}
          </ul>
          <div className="actions">
            <button
              className="secondary"
              disabled={saving || bankPage === 1}
              onClick={() => setBankPage(p => p - 1)}
            >
              Kho: trang trước
            </button>
            <button
              className="secondary"
              disabled={saving || !bank.hasMore}
              onClick={() => setBankPage(p => p + 1)}
            >
              Kho: trang sau
            </button>
          </div>
        </>
      )}
    </section>
  );
}
