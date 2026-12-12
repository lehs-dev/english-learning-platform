import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api } from '../shared/api';
import type { Actor } from '../shared/api';
import { CourseReviewForm } from './CourseReviewForm';
import type { CourseReviewInput } from './CourseReviewForm';
import type { Own } from './types/CourseFeedbackPanel/Own';
import type { Page } from './types/CourseFeedbackPanel/Page';
import type { Rating } from './types/CourseFeedbackPanel/Rating';
import type { Report } from './types/CourseFeedbackPanel/Report';

const labels: Record<string, string> = {
  Open: 'Mới tiếp nhận',
  Assigned: 'Đang xử lý',
  Resolved: 'Đã giải quyết',
  Dismissed: 'Đã bác bỏ',
};
const message = (e: unknown) =>
  e instanceof Error ? e.message : 'Không thực hiện được yêu cầu.';

export function ReportForm({
  accountId,
  path,
  dispute = false,
}: {
  accountId: string;
  path: string;
  dispute?: boolean;
}) {
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const request = useRef<{ reason: string; key: string } | null>(null);
  const lock = useRef(false);
  const alive = useRef(false);
  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);
  async function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    if (lock.current || !reason.trim()) return;
    lock.current = true;
    setBusy(true);
    setError('');
    setNotice('');
    const normalized = reason.trim();
    if (request.current?.reason !== normalized)
      request.current = { reason: normalized, key: crypto.randomUUID() };
    try {
      const result = await api<Report>(path, {
        expectedAccountId: accountId,
        requestKey: request.current.key,
        reason: normalized,
      });
      const actor = await api<Actor>('/auth/me');
      if (alive.current && actor.id === accountId) {
        setNotice('Đã tiếp nhận: ' + result.id);
        setReason('');
        request.current = null;
      }
    } catch (e) {
      if (alive.current) setError(message(e));
    } finally {
      lock.current = false;
      if (alive.current) setBusy(false);
    }
  }
  return (
    <form onSubmit={e => void submit(e)}>
      <label>
        {dispute
          ? 'Nội dung tranh chấp (riêng tư)'
          : 'Lý do báo cáo (riêng tư)'}
        <textarea
          value={reason}
          onChange={e => setReason(e.target.value)}
          required
          maxLength={2000}
          disabled={busy}
        />
      </label>
      <button disabled={busy || !reason.trim()}>
        {dispute ? 'Gửi tranh chấp' : 'Gửi báo cáo'}
      </button>
      {notice && (
        <p
          role="status"
          className="breakable"
        >
          {notice}
        </p>
      )}
      {error && <p role="alert">{error}</p>}
    </form>
  );
}

export function CourseFeedbackPanel({
  versionId,
  accountId,
}: {
  versionId: string;
  accountId?: string;
}) {
  const [rating, setRating] = useState<Rating | null>(null);
  const [own, setOwn] = useState<Own | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [reload, setReload] = useState(0);
  const request = useRef<{ fingerprint: string; key: string } | null>(null);
  const lock = useRef(false);
  const alive = useRef(false);
  const path = '/feedback/courses/' + versionId;
  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);
  useEffect(() => {
    const abort = new AbortController();
    setOwn(null);
    setRating(null);
    setError('');
    async function load() {
      try {
        const publicRating = await api<Rating>(
          '/catalog/' + versionId + '/rating',
          undefined,
          abort.signal
        );
        if (!abort.signal.aborted) setRating(publicRating);
        if (accountId) {
          const value = await api<Own>(path, undefined, abort.signal);
          const actor = await api<Actor>('/auth/me', undefined, abort.signal);
          if (
            !abort.signal.aborted &&
            actor.id === accountId &&
            !actor.permissions.includes('admin.access') &&
            actor.accountKind !== 'Teacher'
          )
            setOwn(value);
        }
      } catch (e) {
        if (!abort.signal.aborted) setError(message(e));
      }
    }
    void load();
    return () => abort.abort();
  }, [versionId, accountId, path, reload]);
  useEffect(() => {
    const refresh = () => {
      setOwn(null);
      setReload(n => n + 1);
    };
    window.addEventListener('focus', refresh);
    return () => window.removeEventListener('focus', refresh);
  }, []);
  async function save(input: CourseReviewInput) {
    if (!accountId || !own?.canReview || lock.current) return;
    lock.current = true;
    setBusy(true);
    setError('');
    const payload = {
      expectedAccountId: accountId,
      expectedRevision: input.revision,
      rating: input.rating,
      body: input.body,
    };
    const fingerprint = JSON.stringify(payload);
    if (request.current?.fingerprint !== fingerprint)
      request.current = { fingerprint, key: crypto.randomUUID() };
    try {
      await api(path + '/review', {
        ...payload,
        requestKey: request.current.key,
      });
      if (alive.current) {
        request.current = null;
        setOwn(null);
        setReload(x => x + 1);
      }
    } catch (e) {
      if (alive.current) {
        setError(message(e));
        setOwn(null);
      }
    } finally {
      lock.current = false;
      if (alive.current) setBusy(false);
    }
  }
  return (
    <section
      className="panel"
      aria-label="Đánh giá và báo cáo khóa học"
    >
      <h4>Đánh giá và báo cáo</h4>
      {rating && (
        <p>
          {rating.count === 0
            ? 'Chưa có đánh giá'
            : (rating.average?.toLocaleString('vi-VN') ?? '—') +
              '/5 · ' +
              rating.count +
              ' đánh giá'}
        </p>
      )}
      {error && <p role="alert">{error}</p>}
      <button
        className="secondary"
        disabled={busy}
        onClick={() => setReload(x => x + 1)}
      >
        Tải lại đánh giá
      </button>
      {own && accountId && (
        <>
          {own.canReview ? (
            <CourseReviewForm
              key={own.review?.revision ?? 'new'}
              review={own.review}
              busy={busy}
              onSubmit={input => void save(input)}
            />
          ) : (
            <>
              <p>Cần ghi danh đang hoạt động hoặc đã hoàn thành để đánh giá.</p>
              {own.review && (
                <p>
                  Đánh giá trước đây của bạn: {own.review.rating}/5 ·{' '}
                  {own.review.body}
                </p>
              )}
            </>
          )}
          <ReportForm
            key={accountId + ':' + versionId}
            accountId={accountId}
            path={path + '/report'}
          />
        </>
      )}
    </section>
  );
}

export function OwnReportsPanel({
  accountId,
  teacher,
}: {
  accountId: string;
  teacher: boolean;
}) {
  const [data, setData] = useState<Page<Report> | null>(null);
  const [page, setPage] = useState(1);
  const [reload, setReload] = useState(0);
  const [error, setError] = useState('');
  useEffect(() => {
    const abort = new AbortController();
    setData(null);
    setError('');
    async function load() {
      try {
        const rows = await api<Page<Report>>(
          (teacher ? '/teacher/feedback/reports' : '/feedback/reports') +
            '?page=' +
            page,
          undefined,
          abort.signal
        );
        const actor = await api<Actor>('/auth/me', undefined, abort.signal);
        if (!abort.signal.aborted && actor.id === accountId) setData(rows);
      } catch (e) {
        if (!abort.signal.aborted) setError(message(e));
      }
    }
    void load();
    return () => abort.abort();
  }, [accountId, teacher, page, reload]);
  useEffect(() => {
    const refresh = () => {
      setData(null);
      setReload(n => n + 1);
    };
    window.addEventListener('focus', refresh);
    return () => window.removeEventListener('focus', refresh);
  }, []);
  return (
    <section
      className="panel"
      aria-label="Báo cáo của tôi"
    >
      <h2>Báo cáo của tôi</h2>
      <button
        className="secondary"
        onClick={() => setReload(x => x + 1)}
      >
        Tải lại báo cáo
      </button>
      {error && <p role="alert">{error}</p>}
      {data && (
        <>
          <p>{data.total} báo cáo</p>
          <ul>
            {data.items.map(x => (
              <li
                key={x.id}
                className="breakable"
              >
                {x.kind === 'Course' ? 'Khóa học' : 'Tranh chấp'} ·{' '}
                {labels[x.stage]} ·{' '}
                {new Date(x.createdAt).toLocaleString('vi-VN')} · {x.id}
              </li>
            ))}
          </ul>
          <button
            disabled={page <= 1}
            onClick={() => setPage(p => p - 1)}
          >
            Trang trước
          </button>
          <button
            disabled={page * data.pageSize >= data.total}
            onClick={() => setPage(p => p + 1)}
          >
            Trang sau
          </button>
        </>
      )}
    </section>
  );
}
