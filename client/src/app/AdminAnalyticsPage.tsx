import { useEffect, useRef, useState } from 'react';
import { api, ApiError, type Actor } from '../shared/api';
import type { Result } from './types/AdminAnalytics/Result';

const number = new Intl.NumberFormat('vi-VN');
export function AdminAnalyticsPage({
  actor,
  onDenied,
}: {
  actor: Actor;
  onDenied: () => void;
}) {
  const [preset, setPreset] = useState<'7' | '30' | 'custom'>('7');
  const [from, setFrom] = useState(''),
    [to, setTo] = useState('');
  const [result, setResult] = useState<Result | null>(null);
  const [error, setError] = useState(''),
    [busy, setBusy] = useState(false);
  const generation = useRef(0);
  const request = useRef<AbortController | null>(null);
  function clear() {
    generation.current++;
    request.current?.abort();
    setResult(null);
    setError('');
    setBusy(false);
  }
  useEffect(() => {
    clear();
    const invalidate = () => clear();
    window.addEventListener('focus', invalidate);
    document.addEventListener('visibilitychange', invalidate);
    return () => {
      generation.current++;
      request.current?.abort();
      window.removeEventListener('focus', invalidate);
      document.removeEventListener('visibilitychange', invalidate);
    };
  }, [actor.id, actor.permissions.join('|')]);
  async function load() {
    clear();
    const current = ++generation.current;
    const controller = new AbortController();
    request.current = controller;
    setBusy(true);
    try {
      const utc = (v: string) => new Date(v + 'Z').toISOString();
      const query =
        preset === 'custom'
          ? new URLSearchParams({ from: utc(from), to: utc(to) })
          : new URLSearchParams({ preset });
      const value = await api<Result>(
        '/admin/analytics?' + query.toString(),
        undefined,
        controller.signal
      );
      const me = await api<Actor>('/auth/me', undefined, controller.signal);
      if (current !== generation.current) return;
      if (
        me.id !== actor.id ||
        !me.permissions.includes('admin.access') ||
        !me.permissions.includes('analytics.read')
      ) {
        onDenied();
        return;
      }
      setResult(value);
    } catch (e) {
      if (current !== generation.current) return;
      if (e instanceof ApiError && (e.status === 401 || e.status === 403))
        onDenied();
      setError(e instanceof Error ? e.message : 'Không thể đọc thống kê.');
    } finally {
      if (current === generation.current) setBusy(false);
    }
  }
  return (
    <section
      className="panel"
      aria-label="Thống kê hệ thống"
    >
      <h2>Thống kê hệ thống</h2>
      <p>
        Chỉ đếm lượt ghi danh mới và lượt bắt đầu phiên học đã lưu, theo UTC.
        Không phải số người học duy nhất.
      </p>
      <label>
        Khoảng thời gian
        <select
          value={preset}
          onChange={e => {
            clear();
            setPreset(e.target.value as typeof preset);
          }}
        >
          <option value="7">7 ngày gần nhất</option>
          <option value="30">30 ngày gần nhất</option>
          <option value="custom">Tùy chọn (tối đa 90 ngày)</option>
        </select>
      </label>
      {preset === 'custom' && (
        <>
          <label>
            Từ UTC (bao gồm)
            <input
              type="datetime-local"
              step="1"
              value={from}
              onChange={e => {
                clear();
                setFrom(e.target.value);
              }}
            />
          </label>
          <label>
            Đến UTC (không bao gồm)
            <input
              type="datetime-local"
              step="1"
              value={to}
              onChange={e => {
                clear();
                setTo(e.target.value);
              }}
            />
          </label>
        </>
      )}
      <button
        disabled={busy || (preset === 'custom' && (!from || !to))}
        onClick={() => void load()}
      >
        Xem thống kê hệ thống
      </button>
      {error && <p role="alert">{error}</p>}
      {result && (
        <section aria-label="Kết quả tổng hợp">
          <p>
            {result.fromUtc} – {result.toUtc} (UTC)
          </p>
          <dl>
            <dt>Lượt ghi danh mới</dt>
            <dd>{number.format(result.newEnrollments)}</dd>
            <dt>Lượt bắt đầu phiên học</dt>
            <dd>{number.format(result.sessionStarts)}</dd>
          </dl>
        </section>
      )}
    </section>
  );
}
