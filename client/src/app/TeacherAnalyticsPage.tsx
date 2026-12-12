import { useEffect, useRef, useState } from 'react';
import { api } from '../shared/api';
import {
  AnalyticsSummary,
  type AnalyticsSummaryDto,
} from '../features/analytics/AnalyticsSummary';
import type { VersionPage } from './types/TeacherAnalytics/VersionPage';

function closedMonths() {
  const now = new Date();
  return Array.from({ length: 12 }, (_, i) => {
    const d = new Date(
      Date.UTC(now.getUTCFullYear(), now.getUTCMonth() - i - 1, 1)
    );
    return d.toISOString().slice(0, 7);
  });
}
function displayError(e: unknown) {
  return e instanceof Error ? e.message : 'Không thể tải thống kê.';
}
export function TeacherAnalyticsPage({ accountId }: { accountId: string }) {
  const [versions, setVersions] = useState<VersionPage | null>(null);
  const [page, setPage] = useState(1);
  const [versionId, setVersionId] = useState('');
  const [month, setMonth] = useState(() => closedMonths()[0]);
  const [result, setResult] = useState<AnalyticsSummaryDto | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const generation = useRef(0);
  useEffect(() => {
    const c = new AbortController();
    generation.current++;
    setVersions(null);
    setVersionId('');
    setResult(null);
    setError('');
    setBusy(false);
    api<VersionPage>(
      '/teacher/analytics/versions?page=' + page,
      undefined,
      c.signal
    )
      .then(x => {
        if (!c.signal.aborted) setVersions(x);
      })
      .catch(e => {
        if (!c.signal.aborted) setError(displayError(e));
      });
    return () => {
      c.abort();
      generation.current++;
    };
  }, [accountId, page]);
  async function load() {
    const g = ++generation.current;
    setResult(null);
    setError('');
    setBusy(true);
    const [year, m] = month.split('-');
    try {
      const x = await api<AnalyticsSummaryDto>(
        '/teacher/analytics/versions/' +
          encodeURIComponent(versionId) +
          '?year=' +
          year +
          '&month=' +
          m
      );
      if (g === generation.current && x.courseVersionId === versionId)
        setResult(x);
    } catch (e) {
      if (g === generation.current) setError(displayError(e));
    } finally {
      if (g === generation.current) setBusy(false);
    }
  }
  function reset() {
    generation.current++;
    setResult(null);
    setBusy(false);
    setError('');
  }
  return (
    <section
      className="panel"
      aria-label="Teacher analytics"
    >
      <h2>Thống kê khóa học</h2>
      <p>
        Chỉ kỳ UTC đã đóng và được chốt; không hiển thị dữ liệu từng học viên.
      </p>
      {error && <p role="alert">{error}</p>}
      <label>
        Chọn phiên bản khóa học
        <select
          value={versionId}
          onChange={e => {
            reset();
            setVersionId(e.target.value);
          }}
        >
          <option value="">Chọn phiên bản</option>
          {versions?.items.map(v => (
            <option
              key={v.id}
              value={v.id}
            >
              {v.title} · v{v.number}
            </option>
          ))}
        </select>
      </label>
      <div className="actions">
        <button
          disabled={page === 1}
          onClick={() => {
            reset();
            setPage(page - 1);
          }}
        >
          Trang trước
        </button>
        <button
          disabled={!versions?.hasMore}
          onClick={() => {
            reset();
            setPage(page + 1);
          }}
        >
          Trang sau
        </button>
      </div>
      <label>
        Tháng UTC
        <select
          value={month}
          onChange={e => {
            reset();
            setMonth(e.target.value);
          }}
        >
          {closedMonths().map(m => (
            <option key={m}>{m}</option>
          ))}
        </select>
      </label>
      <button
        disabled={!versionId || busy}
        onClick={() => void load()}
      >
        Xem thống kê
      </button>
      {result && <AnalyticsSummary result={result} />}
    </section>
  );
}
export function TeacherAnalyticsSealPage({ accountId }: { accountId: string }) {
  const [id, setId] = useState(''),
    [month, setMonth] = useState(() => closedMonths()[0]),
    [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false),
    [error, setError] = useState(''),
    [result, setResult] = useState<AnalyticsSummaryDto | null>(null);
  async function seal() {
    if (
      !window.confirm(
        'Chốt kỳ cố định, không thể tính lại kể cả khi bị ẩn vì cohort nhỏ. Tiếp tục?'
      )
    )
      return;
    setBusy(true);
    setError('');
    setResult(null);
    try {
      const [year, m] = month.split('-').map(Number);
      setResult(
        await api<AnalyticsSummaryDto>('/admin/teacher-analytics/seal', {
          expectedAccountId: accountId,
          courseVersionId: id,
          year,
          month: m,
          reason,
        })
      );
    } catch (e) {
      setError(displayError(e));
    } finally {
      setBusy(false);
    }
  }
  return (
    <section
      className="panel"
      aria-label="Chốt kỳ Teacher analytics"
    >
      <h2>Chốt kỳ Teacher analytics</h2>
      <p>
        Chỉ phiên bản đã xuất bản và tháng UTC đã đóng; chốt một lần duy nhất,
        yêu cầu MFA hiện hành.
      </p>
      <label>
        Course version ID
        <input
          value={id}
          onChange={e => {
            setResult(null);
            setId(e.target.value);
          }}
        />
      </label>
      <label>
        Tháng UTC
        <select
          value={month}
          onChange={e => {
            setResult(null);
            setMonth(e.target.value);
          }}
        >
          {closedMonths().map(m => (
            <option key={m}>{m}</option>
          ))}
        </select>
      </label>
      <label>
        Lý do chốt kỳ
        <input
          value={reason}
          maxLength={500}
          onChange={e => setReason(e.target.value)}
        />
      </label>
      <button
        disabled={busy || !id || !reason.trim()}
        onClick={() => void seal()}
      >
        Chốt kỳ
      </button>
      {error && <p role="alert">{error}</p>}
      {result && <AnalyticsSummary result={result} />}
    </section>
  );
}
