import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { PublishedPage } from './types/AdminTakedown/PublishedPage';
import type { Selection } from './types/AdminTakedown/Selection';

export function AdminTakedownPage({
  accountId,
  refreshKey,
  onDenied,
}: {
  accountId: string;
  refreshKey: number;
  onDenied: () => void;
}) {
  const [page, setPage] = useState(1);
  const [reload, setReload] = useState(0);
  const [rows, setRows] = useState<PublishedPage | null>(null);
  const [selection, setSelection] = useState<Selection | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const mutation = useRef<AbortController | null>(null);

  useEffect(() => {
    const request = new AbortController();
    setRows(null);
    setSelection(null);
    setError('');
    void api<PublishedPage>(
      `/admin/courses/published?page=${page}`,
      undefined,
      request.signal
    )
      .then(result => {
        if (request.signal.aborted) return;
        if (result.accountId !== accountId) {
          onDenied();
          return;
        }
        setRows(result);
      })
      .catch((failure: unknown) => {
        if (request.signal.aborted) return;
        if (
          failure instanceof ApiError &&
          (failure.status === 401 || failure.status === 403)
        )
          onDenied();
        setError('Không tải được phiên bản đã xuất bản.');
      });
    return () => request.abort();
  }, [accountId, onDenied, page, refreshKey, reload]);

  useEffect(() => () => mutation.current?.abort(), [accountId]);

  async function takeDown(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!selection || mutation.current) return;
    const reason = String(
      new FormData(event.currentTarget).get('reason') ?? ''
    ).trim();
    if (!reason) {
      setError('Nhập lý do gỡ phiên bản.');
      return;
    }
    const { version, requestKey } = selection;
    const request = new AbortController();
    mutation.current = request;
    setBusy(true);
    setError('');
    setNotice('');
    try {
      await api(
        `/admin/courses/${version.id}/takedown`,
        {
          expectedAccountId: accountId,
          revision: version.revision,
          reason,
          requestKey,
        },
        request.signal
      );
      if (request.signal.aborted) return;
      setNotice(`Đã gỡ ${version.title}, phiên bản ${version.number}.`);
      setReload(value => value + 1);
    } catch (failure) {
      if (request.signal.aborted) return;
      if (
        failure instanceof ApiError &&
        (failure.status === 401 || failure.status === 403)
      ) {
        setRows(null);
        setSelection(null);
        onDenied();
      }
      setError(
        failure instanceof ApiError && failure.status === 409
          ? 'Phiên bản hoặc tài khoản đã thay đổi. Làm mới danh sách trước khi thử lại.'
          : 'Không gỡ được phiên bản. Vui lòng thử lại.'
      );
    } finally {
      mutation.current = null;
      if (!request.signal.aborted) setBusy(false);
    }
  }

  return (
    <section aria-labelledby="admin-takedown-title">
      <h1 id="admin-takedown-title">Gỡ phiên bản đã xuất bản</h1>
      {error && (
        <p
          role="alert"
          className="error"
        >
          {error}
        </p>
      )}
      {notice && <p role="status">{notice}</p>}
      {!rows && !error && <p role="status">Đang tải các phiên bản…</p>}
      {!rows && error && (
        <button
          className="secondary"
          onClick={() => setReload(value => value + 1)}
        >
          Thử lại
        </button>
      )}
      {rows && rows.items.length === 0 && (
        <p>Chưa có phiên bản nào ở trang này.</p>
      )}
      {rows?.items.map(version => (
        <article
          className="panel"
          key={version.id}
        >
          <h2>{version.title}</h2>
          <p>
            Phiên bản {version.number} ·{' '}
            {version.isBlocked ? 'Đã chặn học' : 'Đã xuất bản'}
          </p>
          {!version.isBlocked && selection?.version.id !== version.id && (
            <button
              type="button"
              className="secondary"
              disabled={busy}
              onClick={() => {
                setSelection({ version, requestKey: crypto.randomUUID() });
                setError('');
                setNotice('');
              }}
            >
              Gỡ phiên bản
            </button>
          )}
          {selection?.version.id === version.id && (
            <form onSubmit={event => void takeDown(event)}>
              <p>
                Learner sẽ mất quyền học trên phiên bản này. Kết quả và lịch sử
                được giữ lại.
              </p>
              <label>
                Lý do gỡ
                <textarea
                  name="reason"
                  rows={3}
                  maxLength={1000}
                  autoFocus
                  required
                  disabled={busy}
                />
              </label>
              <div className="actions">
                <button disabled={busy}>Xác nhận gỡ phiên bản</button>
                <button
                  type="button"
                  className="secondary"
                  disabled={busy}
                  onClick={() => {
                    setSelection(null);
                    setError('');
                  }}
                >
                  Hủy
                </button>
              </div>
            </form>
          )}
        </article>
      ))}
      {rows && (page > 1 || rows.hasMore) && (
        <nav
          className="actions"
          aria-label="Phân trang phiên bản"
        >
          <button
            className="secondary"
            disabled={busy || page === 1}
            onClick={() => setPage(value => value - 1)}
          >
            Trang trước
          </button>
          <span>Trang {rows.page}</span>
          <button
            className="secondary"
            disabled={busy || !rows.hasMore}
            onClick={() => setPage(value => value + 1)}
          >
            Trang sau
          </button>
        </nav>
      )}
    </section>
  );
}
