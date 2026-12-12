import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type { DuePage } from './types/DueReview/DuePage';
import type { PendingReview } from './types/DueReview/PendingReview';
import type { Rating } from './types/DueReview/Rating';

const labels: Record<Rating, string> = {
  Again: 'Again — Quên',
  Hard: 'Hard — Khó',
  Good: 'Good — Nhớ',
  Easy: 'Easy — Dễ',
};
const pageSize = 20;

// Parent keys by actor.id so pending requests and queue state cannot cross accounts.
export function DueReviewPage({
  accountId,
  onUnauthorized,
}: {
  accountId: string;
  onUnauthorized: () => void;
}) {
  const [page, setPage] = useState(1);
  const [epoch, setEpoch] = useState(0);
  const [data, setData] = useState<DuePage | null>(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [revealed, setRevealed] = useState<string | null>(null);
  const [pending, setPending] = useState<PendingReview | null>(null);
  const lock = useRef(false);
  const alive = useRef(false);

  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    setData(null);
    setRevealed(null);
    api<DuePage>(
      `/vocabulary/due?page=${page}&pageSize=${pageSize}`,
      undefined,
      controller.signal
    )
      .then(value => {
        if (controller.signal.aborted) return;
        if (value.accountId !== accountId) {
          onUnauthorized();
          return;
        }
        if (!value.items.length && page > 1) {
          setPage(1);
          return;
        }
        setData(value);
      })
      .catch((e: unknown) => {
        if (controller.signal.aborted) return;
        if (e instanceof ApiError && e.status === 401) {
          onUnauthorized();
          return;
        }
        setError(
          e instanceof Error ? e.message : 'Không tải được danh sách ôn.'
        );
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [accountId, page, epoch]);

  const reload = () => {
    setError('');
    setData(null);
    setLoading(true);
    setEpoch(value => value + 1);
  };

  const submit = async (request: PendingReview) => {
    if (lock.current) return;
    lock.current = true;
    setBusy(true);
    setPending(request);
    setError('');
    try {
      await api<unknown>(
        `/vocabulary/${encodeURIComponent(request.id)}/review`,
        request.input
      );
      if (!alive.current) return;
      setPending(null);
      setRevealed(null);
      reload();
    } catch (e) {
      if (!alive.current) return;
      if (e instanceof ApiError && e.status === 401) {
        setData(null);
        setPending(null);
        onUnauthorized();
        return;
      }
      if (
        e instanceof ApiError &&
        e.status >= 400 &&
        e.status < 500 &&
        e.status !== 408 &&
        e.status !== 429
      ) {
        setPending(null);
        setData(null);
        setLoading(true);
        setEpoch(value => value + 1);
      }
      setError(
        e instanceof Error
          ? e.message
          : 'Chưa xác nhận được kết quả. Thử lại cùng yêu cầu.'
      );
    } finally {
      lock.current = false;
      if (alive.current) setBusy(false);
    }
  };

  const item = data?.items[0];
  const rate = (rating: Rating) => {
    if (!item || pending || loading || busy || lock.current) return;
    void submit({
      id: item.id,
      input: {
        rating,
        requestKey: crypto.randomUUID(),
        expectedRevision: item.revision,
      },
    });
  };

  return (
    <section aria-label="Ôn từ đến hạn">
      <h2>Ôn từ đến hạn</h2>
      {error && <p role="alert">{error}</p>}
      {pending && !busy && (
        <button
          type="button"
          onClick={() => void submit(pending)}
        >
          Thử lại đánh giá
        </button>
      )}
      {!pending && (
        <button
          type="button"
          className="secondary"
          disabled={loading || busy}
          onClick={reload}
        >
          Tải lại danh sách
        </button>
      )}
      {loading && <p role="status">Đang tải từ đến hạn…</p>}
      {!loading && data && (
        <>
          <p aria-live="polite">{data.total} từ đến hạn</p>
          {!item ? (
            <p>Không có từ đến hạn.</p>
          ) : (
            <article>
              <h3>{item.displayTerm}</h3>
              {item.ipa && <p>{item.ipa}</p>}
              <p>Stage {item.stage}</p>
              {revealed === item.id ? (
                <>
                  <p>{item.meaning}</p>
                  <div className="actions">
                    {(Object.keys(labels) as Rating[]).map(rating => (
                      <button
                        key={rating}
                        type="button"
                        disabled={busy || !!pending}
                        onClick={() => rate(rating)}
                      >
                        {labels[rating]}
                      </button>
                    ))}
                  </div>
                </>
              ) : (
                <button
                  type="button"
                  disabled={busy || !!pending}
                  onClick={() => setRevealed(item.id)}
                >
                  Hiện nghĩa
                </button>
              )}
            </article>
          )}
          <div className="actions">
            <button
              type="button"
              className="secondary"
              disabled={page === 1 || busy || !!pending}
              onClick={() => setPage(p => p - 1)}
            >
              Trang trước
            </button>
            <span>Trang {page}</span>
            <button
              type="button"
              className="secondary"
              disabled={page * pageSize >= data.total || busy || !!pending}
              onClick={() => setPage(p => p + 1)}
            >
              Trang sau
            </button>
          </div>
        </>
      )}
      {busy && <p role="status">Đang lưu đánh giá…</p>}
    </section>
  );
}
