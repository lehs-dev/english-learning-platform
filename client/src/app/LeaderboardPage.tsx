import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type { NavigateLearning } from './LearningLink';
import type { Ranking } from './types/Leaderboard/Ranking';

export const leaderboardPath = '/learn/leaderboard';
const periods = [
  { key: 'daily', label: 'Hôm nay' },
  { key: 'weekly', label: 'Tuần này' },
  { key: 'monthly', label: 'Tháng này' },
  { key: 'all-time', label: 'Tất cả' },
] as const;

export function LeaderboardPage({
  accountId,
  route,
  refreshKey,
  onNavigate,
  onUnauthorized,
}: {
  accountId: string;
  route: string;
  refreshKey: number;
  onNavigate: NavigateLearning;
  onUnauthorized: () => void;
}) {
  const [data, setData] = useState<Ranking | null>(null);
  const [error, setError] = useState(false);
  const [retry, setRetry] = useState(0);
  const heading = useRef<HTMLHeadingElement>(null);
  const deny = useRef(onUnauthorized);
  deny.current = onUnauthorized;
  const query = new URLSearchParams(route.split('?')[1]);
  const selected =
    periods.find(period => period.key === query.get('period')) ?? periods[0];
  const requestedPage = Number(query.get('page'));
  const page =
    Number.isInteger(requestedPage) &&
    requestedPage >= 1 &&
    requestedPage <= 1000
      ? requestedPage
      : 1;

  useEffect(() => {
    heading.current?.focus();
  }, []);
  useEffect(() => {
    const request = new AbortController();
    setData(null);
    setError(false);
    void api<Ranking>(
      `/leaderboard?period=${selected.key}&page=${page}`,
      undefined,
      request.signal
    )
      .then(response => {
        if (request.signal.aborted) return;
        if (response.accountId !== accountId) {
          deny.current();
          return;
        }
        setData(response);
      })
      .catch((failure: unknown) => {
        if (request.signal.aborted) return;
        if (failure instanceof ApiError && failure.status === 401)
          deny.current();
        else setError(true);
      });
    return () => request.abort();
  }, [accountId, page, refreshKey, retry, selected.key]);

  function change(period: string, nextPage: number) {
    setData(null);
    setError(false);
    onNavigate(`${leaderboardPath}?period=${period}&page=${nextPage}`);
  }

  return (
    <section
      className="leaderboard"
      aria-labelledby="leaderboard-title"
    >
      <h1
        id="leaderboard-title"
        ref={heading}
        tabIndex={-1}
      >
        Bảng xếp hạng
      </h1>
      <nav
        className="actions"
        aria-label="Kỳ xếp hạng"
      >
        {periods.map(period => (
          <button
            key={period.key}
            aria-pressed={selected.key === period.key}
            className={selected.key === period.key ? '' : 'secondary'}
            onClick={() => {
              if (selected.key !== period.key || page !== 1)
                change(period.key, 1);
            }}
          >
            {period.label}
          </button>
        ))}
      </nav>
      {selected.key !== 'all-time' && (
        <p className="muted">Kỳ xếp hạng theo giờ Việt Nam.</p>
      )}
      {error && (
        <div className="panel">
          <p role="alert">Không tải được bảng xếp hạng.</p>
          <button
            className="secondary"
            onClick={() => setRetry(value => value + 1)}
          >
            Thử lại
          </button>
        </div>
      )}
      {!data && !error && <p role="status">Đang tải bảng xếp hạng…</p>}
      {data && (
        <>
          <article
            className="panel"
            aria-label="Xếp hạng của bạn"
          >
            <h2>Xếp hạng của bạn</h2>
            {data.you ? (
              <p>
                Hạng {data.you.rank} · {data.you.xp.toLocaleString('vi-VN')} XP
              </p>
            ) : (
              <p>Chưa có XP trong kỳ này.</p>
            )}
          </article>
          {data.items.length === 0 ? (
            <p>Trang này chưa có người được xếp hạng.</p>
          ) : (
            <ol
              className="panel leaderboard-rows"
              role="list"
              aria-label="Thứ hạng theo XP"
            >
              {data.items.map((item, index) => (
                <li key={index}>
                  <span>#{item.rank}</span>
                  <strong>
                    {item.displayName}
                    {item.isYou && ' (Bạn)'}
                  </strong>
                  <span>{item.xp.toLocaleString('vi-VN')} XP</span>
                </li>
              ))}
            </ol>
          )}
          {(data.page > 1 || data.hasMore) && (
            <nav
              className="actions"
              aria-label="Phân trang bảng xếp hạng"
            >
              <button
                className="secondary"
                disabled={data.page === 1}
                onClick={() => change(selected.key, page - 1)}
              >
                Trang trước
              </button>
              <span>Trang {data.page}</span>
              <button
                className="secondary"
                disabled={!data.hasMore || data.page >= 1000}
                onClick={() => change(selected.key, page + 1)}
              >
                Trang sau
              </button>
            </nav>
          )}
        </>
      )}
    </section>
  );
}
