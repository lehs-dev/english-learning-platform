import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { Actor } from '../shared/api';
import type { Detail } from './types/AdminReviewQueue/Detail';
import type { QueueItem } from './types/AdminReviewQueue/QueueItem';
import type { QueuePage } from './types/AdminReviewQueue/QueuePage';
import { statusLabels } from './types/AdminReviewQueue/QueueItem';

const message = (error: unknown) =>
  error instanceof Error ? error.message : 'Không tải được dữ liệu.';

async function loadReview<T>(
  path: string,
  accountId: string,
  signal: AbortSignal
): Promise<T> {
  const result = await api<T>(path, undefined, signal);
  const actor = await api<Actor>('/auth/me', undefined, signal);
  if (
    actor.id !== accountId ||
    !actor.permissions.includes('admin.access') ||
    !actor.permissions.includes('content.review')
  )
    throw new ApiError(403, 'Bạn không còn quyền kiểm duyệt.');
  return result;
}

function ReviewContent({ detail }: { detail: Detail }) {
  const { content, item } = detail;
  return (
    <article
      className="panel"
      aria-label="Chi tiết kiểm duyệt chỉ đọc"
    >
      <span className="tag">
        {statusLabels[item.status]} · Phiên bản {item.versionNumber}
      </span>
      <h3>{content.title}</h3>
      <p className="muted breakable">Version ID: {item.courseVersionId}</p>
      <p>
        {item.round === null
          ? 'Dữ liệu legacy: chưa có thông tin vòng duyệt.'
          : `Vòng duyệt ${item.round}`}
      </p>
      <p>Trình độ: {content.level}</p>
      {content.summary && <p className="breakable">{content.summary}</p>}
      {content.objective && (
        <p className="breakable">Mục tiêu: {content.objective}</p>
      )}
      {!!content.topics?.length && (
        <p>{content.topics.map(t => t.name).join(' · ')}</p>
      )}
      {content.reviewNote && (
        <p className="breakable">Lý do trả lại: {content.reviewNote}</p>
      )}
      {(content.sections ?? []).map(s => (
        <section key={s.id}>
          <h4>
            {s.position}. {s.title}
          </h4>
          {s.objective && <p className="breakable">{s.objective}</p>}
          <ol>
            {s.lessons.map(l => (
              <li key={l.id}>
                <strong>{l.title}</strong>
                <ol>
                  {l.blocks.map(b => (
                    <li key={b.id}>
                      {b.type === 'Instruction' ? (
                        <p className="breakable">
                          {String(b.payload?.text ?? '')}
                        </p>
                      ) : (
                        <>
                          <p className="breakable">
                            {String(b.payload?.prompt ?? '')}
                          </p>
                          {Array.isArray(b.payload?.options) && (
                            <ol>
                              {b.payload.options.map(
                                (o: { id: string; text: string }) => (
                                  <li key={o.id}>{o.text}</li>
                                )
                              )}
                            </ol>
                          )}
                          {b.exercise && (
                            <>
                              <p>
                                {b.exercise.type} · {b.exercise.maxPoints} điểm
                                ·{' '}
                                {b.exercise.required
                                  ? 'Bắt buộc'
                                  : 'Không bắt buộc'}
                              </p>
                              <p className="breakable">
                                Đáp án: {JSON.stringify(b.exercise.answer)}
                              </p>
                              {b.exercise.feedback && (
                                <p className="breakable">
                                  Phản hồi: {b.exercise.feedback}
                                </p>
                              )}
                            </>
                          )}
                        </>
                      )}
                    </li>
                  ))}
                </ol>
              </li>
            ))}
          </ol>
        </section>
      ))}
    </article>
  );
}

export function AdminReviewQueue({
  accountId,
  permissions,
  refreshKey,
  refreshing,
  onDenied,
}: {
  accountId: string;
  permissions: string[];
  refreshKey: number;
  refreshing: boolean;
  onDenied: () => void;
}) {
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('');
  const [result, setResult] = useState<QueuePage | null>(null);
  const [selected, setSelected] = useState<QueueItem | null>(null);
  const [detail, setDetail] = useState<Detail | null>(null);
  const [error, setError] = useState('');
  const [detailError, setDetailError] = useState('');
  const [loading, setLoading] = useState(true);
  const [detailLoading, setDetailLoading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [epoch, setEpoch] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setResult(null);
    setSelected(null);
    setDetail(null);
    setError('');
    setLoading(true);
    if (refreshing) return () => controller.abort();
    const params = new URLSearchParams({ page: String(page), pageSize: '20' });
    if (status) params.set('status', status);
    void loadReview<QueuePage>(
      `/admin/courses/queue?${params}`,
      accountId,
      controller.signal
    )
      .then(rows => {
        if (!controller.signal.aborted) setResult(rows);
      })
      .catch((e: unknown) => {
        if (controller.signal.aborted) return;
        setError(message(e));
        if (e instanceof ApiError && (e.status === 401 || e.status === 403))
          onDenied();
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });
    return () => controller.abort();
  }, [accountId, page, status, refreshKey, refreshing, epoch, onDenied]);

  useEffect(() => {
    const controller = new AbortController();
    setDetail(null);
    setDetailError('');
    if (!selected || refreshing) {
      setDetailLoading(false);
      return;
    }
    setDetailLoading(true);
    const params = new URLSearchParams({ revision: selected.revision });
    if (selected.reviewRequestId)
      params.set('requestId', selected.reviewRequestId);
    void loadReview<Detail>(
      `/admin/courses/${selected.courseVersionId}/review-detail?${params}`,
      accountId,
      controller.signal
    )
      .then(value => {
        if (!controller.signal.aborted) setDetail(value);
      })
      .catch((e: unknown) => {
        if (controller.signal.aborted) return;
        setDetailError(message(e));
        if (e instanceof ApiError && (e.status === 401 || e.status === 403)) {
          setResult(null);
          setSelected(null);
          setError(message(e));
          onDenied();
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setDetailLoading(false);
      });
    return () => controller.abort();
  }, [accountId, selected, refreshing, onDenied]);

  const changePage = (next: number) => {
    setResult(null);
    setSelected(null);
    setDetail(null);
    setPage(next);
  };
  const refresh = () => {
    setResult(null);
    setSelected(null);
    setDetail(null);
    setEpoch(e => e + 1);
  };
  // Existing UC-27 decision operations are separate from the UC-26 read-only
  // detail. Keep their established permissions and server revision checks.
  const decide = async (action: string, note?: string) => {
    if (!detail || busy || refreshing) return;
    setBusy(true);
    setDetailError('');
    try {
      await api(`/admin/courses/${detail.item.courseVersionId}/${action}`, {
        revision: detail.item.revision,
        reviewRequestId: detail.item.reviewRequestId,
        ...(action === 'publish'
          ? { expectedActiveVersionId: detail.activePublicationVersionId }
          : {}),
        ...(note === undefined ? {} : { note }),
      });
      refresh();
    } catch (e) {
      if (e instanceof ApiError && (e.status === 401 || e.status === 403)) {
        setResult(null);
        setSelected(null);
        setDetail(null);
        setError(message(e));
        onDenied();
      } else if (e instanceof ApiError && e.status === 409) {
        setDetailError(
          'Dữ liệu đã thay đổi hoặc thao tác không hợp lệ. Làm mới hàng chờ trước khi thử lại.'
        );
        setDetail(null);
      } else setDetailError(message(e));
    } finally {
      setBusy(false);
    }
  };
  return (
    <>
      <section
        className="panel"
        aria-label="Hàng chờ kiểm duyệt"
      >
        <h2>Hàng chờ kiểm duyệt</h2>
        <label>
          Trạng thái
          <select
            value={status}
            disabled={busy || refreshing}
            onChange={e => {
              setResult(null);
              setSelected(null);
              setDetail(null);
              setStatus(e.target.value);
              setPage(1);
            }}
          >
            <option value="">Tất cả</option>
            {Object.entries(statusLabels).map(([value, label]) => (
              <option
                key={value}
                value={value}
              >
                {label}
              </option>
            ))}
          </select>
        </label>
        {loading && <p role="status">Đang tải hàng chờ…</p>}
        {error && <p role="alert">{error}</p>}
        {result && !refreshing && (
          <>
            <p role="status">
              {result.total} nội dung · Trang {result.page}/
              {Math.max(1, result.totalPages)}
            </p>
            {!result.items.length && <p>Không có nội dung trong trang này.</p>}
            <ul>
              {result.items.map(item => (
                <li key={item.courseVersionId}>
                  <strong>{item.title}</strong> · {item.level} · v
                  {item.versionNumber} · {statusLabels[item.status]}
                  {item.status === 'ChangesRequested' ? (
                    <span> · Chờ giảng viên sửa và gửi lại</span>
                  ) : (
                    <button
                      type="button"
                      className="secondary"
                      disabled={busy || refreshing}
                      aria-pressed={
                        selected?.courseVersionId === item.courseVersionId
                      }
                      onClick={() => {
                        if (selected !== item) {
                          setDetail(null);
                          setSelected(item);
                          setDetailError('');
                        }
                      }}
                    >
                      Xem chi tiết {item.title}
                    </button>
                  )}
                </li>
              ))}
            </ul>
            <div className="actions">
              <button
                type="button"
                disabled={busy || refreshing || page <= 1}
                onClick={() => changePage(page - 1)}
              >
                Trang trước
              </button>
              <button
                type="button"
                disabled={busy || refreshing || page >= result.totalPages}
                onClick={() => changePage(page + 1)}
              >
                Trang sau
              </button>
            </div>
          </>
        )}
        <button
          type="button"
          className="secondary"
          disabled={busy || refreshing}
          onClick={refresh}
        >
          Làm mới hàng chờ
        </button>
      </section>
      {detailLoading && <p role="status">Đang tải chi tiết…</p>}
      {detailError && <p role="alert">{detailError}</p>}
      {detail && !refreshing && (
        <>
          <ReviewContent detail={detail} />
          <section
            className="panel"
            aria-label="Quyết định kiểm duyệt M0"
          >
            <h3>Quyết định kiểm duyệt (UC-27)</h3>
            {detail.item.status === 'InReview' && (
              <>
                {detail.item.reviewRequestId &&
                  permissions.includes('content.approve') && (
                    <button
                      disabled={busy || refreshing}
                      onClick={() => void decide('approve')}
                    >
                      Phê duyệt
                    </button>
                  )}
                <form
                  onSubmit={(e: FormEvent<HTMLFormElement>) => {
                    e.preventDefault();
                    const note = String(
                      new FormData(e.currentTarget).get('note') ?? ''
                    );
                    void decide('return', note);
                  }}
                >
                  <label>
                    Lý do yêu cầu sửa
                    <textarea
                      name="note"
                      required
                      maxLength={2000}
                    />
                  </label>
                  <button disabled={busy || refreshing}>Trả lại</button>
                </form>
              </>
            )}
            {detail.item.status === 'Approved' &&
              detail.item.reviewRequestId &&
              permissions.includes('content.publish') && (
                <button
                  disabled={busy || refreshing}
                  onClick={() => void decide('publish')}
                >
                  {detail.activePublicationVersionId
                    ? 'Thay bản đang công khai'
                    : 'Xuất bản'}
                </button>
              )}
            {!detail.item.reviewRequestId && (
              <p>
                {detail.item.status === 'InReview'
                  ? 'Trả lại để tác giả nộp lại và tạo vòng duyệt.'
                  : 'Cần xác minh bằng chứng duyệt của phiên bản legacy.'}
              </p>
            )}
          </section>
        </>
      )}
    </>
  );
}
