import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { TeacherPartnershipSettings } from './TeacherPartnershipPage';
import { api, ApiError } from '../shared/api';
import type { Application } from './types/TeacherApplication/Application';
import type { Fields } from './types/TeacherApplication/Fields';
import type { Queue } from './types/TeacherApplication/Queue';
import type { View } from './types/TeacherApplication/View';

const blank: Fields = {
  fullName: '',
  bio: '',
  teachingExperience: '',
  motivation: '',
  qualificationSummary: '',
};
const fields: { key: keyof Fields; label: string; max: number }[] = [
  { key: 'fullName', label: 'Họ và tên', max: 160 },
  { key: 'bio', label: 'Giới thiệu', max: 2000 },
  { key: 'teachingExperience', label: 'Kinh nghiệm giảng dạy', max: 2000 },
  { key: 'motivation', label: 'Động lực', max: 2000 },
  { key: 'qualificationSummary', label: 'Trình độ và chứng chỉ', max: 2000 },
];
const states = {
  Pending: 'Đang chờ xét duyệt',
  Rejected: 'Đã từ chối',
  Approved: 'Đã duyệt',
};
const errorText = (error: unknown) =>
  error instanceof ApiError && error.status === 409
    ? 'Hồ sơ đã thay đổi hoặc yêu cầu bị trùng. Hãy tải lại hồ sơ.'
    : error instanceof ApiError && error.status === 403
      ? 'Bạn không có quyền thực hiện thao tác này.'
      : 'Không thể tải hoặc gửi hồ sơ. Hãy thử lại.';
const denied = (error: unknown) =>
  error instanceof ApiError && (error.status === 401 || error.status === 403);
function Details({ application }: { application: Application }) {
  return (
    <dl>
      {fields.map(field => (
        <div key={field.key}>
          <dt>{field.label}</dt>
          <dd className="breakable">{application[field.key]}</dd>
        </div>
      ))}
    </dl>
  );
}

export function TeacherApplicationSettings({
  accountId,
  onDenied,
}: {
  accountId: string;
  onDenied: () => void;
}) {
  const [view, setView] = useState<View | null>(null);
  const [form, setForm] = useState<Fields>(blank);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [refresh, setRefresh] = useState(0);
  const request = useRef<{ id: string; fingerprint: string } | null>(null);
  const controller = useRef<AbortController | null>(null);
  const saving = useRef(false);
  const callback = useRef(onDenied);
  callback.current = onDenied;
  useEffect(() => {
    const abort = new AbortController();
    controller.current = abort;
    setView(null);
    setForm(blank);
    setError('');
    setBusy(false);
    saving.current = false;
    void api<View>('/teacher-applications/me', undefined, abort.signal)
      .then(value => {
        if (abort.signal.aborted) return;
        if (value.accountId !== accountId) {
          callback.current();
          return;
        }
        setView(value);
        setForm(
          value.application
            ? (Object.fromEntries(
                fields.map(f => [f.key, value.application![f.key]])
              ) as Fields)
            : blank
        );
      })
      .catch(error => {
        if (abort.signal.aborted) return;
        setError(errorText(error));
        if (denied(error)) callback.current();
      });
    return () => {
      abort.abort();
    };
  }, [accountId, refresh]);

  const application = view?.application;
  const editable =
    view?.accountId === accountId &&
    (!application || application.status === 'Rejected');
  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!editable || saving.current || !controller.current) return;
    const signal = controller.current.signal;
    const payload = {
      expectedAccountId: accountId,
      previousApplicationId: application?.id ?? null,
      previousRevision: application?.revision ?? null,
      ...form,
    };
    const fingerprint = JSON.stringify(payload);
    const requestId =
      request.current?.fingerprint === fingerprint
        ? request.current.id
        : crypto.randomUUID();
    request.current = { id: requestId, fingerprint };
    saving.current = true;
    setBusy(true);
    setError('');
    try {
      const result = await api<View>(
        '/teacher-applications/me',
        { ...payload, requestId },
        signal
      );
      if (signal.aborted) return;
      if (result.accountId !== accountId) {
        callback.current();
        return;
      }
      request.current = null;
      setRefresh(value => value + 1);
    } catch (error) {
      if (signal.aborted) return;
      setError(errorText(error));
      if (denied(error)) {
        setView(null);
        setForm(blank);
        callback.current();
      }
    } finally {
      if (!signal.aborted) {
        saving.current = false;
        setBusy(false);
      }
    }
  }
  return (
    <section className="panel">
      <h2>Đăng ký hợp tác Teacher</h2>
      <p>
        Hồ sơ này không thay đổi tài khoản Learner của bạn. Không gửi mật khẩu
        hoặc giấy tờ cá nhân.
      </p>
      <button
        type="button"
        disabled={busy}
        onClick={() => setRefresh(value => value + 1)}
      >
        Tải lại hồ sơ Teacher
      </button>
      {error && <p role="alert">{error}</p>}
      {!view && !error && <p role="status">Đang tải hồ sơ Teacher…</p>}
      {application && (
        <>
          <p role="status">{states[application.status]}</p>
          {application.decisionReason && (
            <p className="breakable">
              Lý do từ chối: {application.decisionReason}
            </p>
          )}
          {application.status !== 'Rejected' && (
            <Details application={application} />
          )}
        </>
      )}
      {application && (
        <TeacherPartnershipSettings
          key={accountId + ':' + application.revision}
          accountId={accountId}
        />
      )}
      {editable && (
        <form onSubmit={submit}>
          {fields.map(field => (
            <div key={field.key}>
              <label htmlFor={'teacher-application-' + field.key}>
                {field.label}
              </label>
              {field.key === 'fullName' ? (
                <input
                  id={'teacher-application-' + field.key}
                  required
                  maxLength={field.max}
                  value={form[field.key]}
                  disabled={busy}
                  onChange={event =>
                    setForm(old => ({
                      ...old,
                      [field.key]: event.target.value,
                    }))
                  }
                />
              ) : (
                <textarea
                  id={'teacher-application-' + field.key}
                  required
                  maxLength={field.max}
                  value={form[field.key]}
                  disabled={busy}
                  onChange={event =>
                    setForm(old => ({
                      ...old,
                      [field.key]: event.target.value,
                    }))
                  }
                />
              )}
            </div>
          ))}
          <button disabled={busy}>
            {application ? 'Nộp lại hồ sơ' : 'Gửi hồ sơ Teacher'}
          </button>
        </form>
      )}
    </section>
  );
}

export function TeacherApplicationQueue({
  accountId,
  permissions,
  onDenied,
}: {
  accountId: string;
  permissions: string[];
  onDenied: () => void;
}) {
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [queue, setQueue] = useState<Queue | null>(null);
  const [detail, setDetail] = useState<Application | null>(null);
  const [deciding, setDeciding] = useState(false);
  const [reason, setReason] = useState('');
  const decisionRequest = useRef<{ fingerprint: string; id: string } | null>(
    null
  );
  const [error, setError] = useState('');
  const request = useRef<AbortController | null>(null);
  const detailRequest = useRef<AbortController | null>(null);
  const callback = useRef(onDenied);
  callback.current = onDenied;
  useEffect(() => {
    const abort = new AbortController();
    request.current = abort;
    setQueue(null);
    setDetail(null);
    setError('');
    detailRequest.current?.abort();
    void api<Queue>(
      '/admin/teacher-applications?page=' + page,
      undefined,
      abort.signal
    )
      .then(value => {
        if (abort.signal.aborted) return;
        if (value.accountId !== accountId) {
          callback.current();
          return;
        }
        setQueue(value);
      })
      .catch(error => {
        if (abort.signal.aborted) return;
        setError(errorText(error));
        if (denied(error)) callback.current();
      });
    return () => {
      abort.abort();
      detailRequest.current?.abort();
    };
  }, [accountId, page, refresh]);
  async function open(id: string) {
    detailRequest.current?.abort();
    const abort = new AbortController();
    detailRequest.current = abort;
    setDetail(null);
    setError('');
    try {
      const value = await api<{ accountId: string; application: Application }>(
        '/admin/teacher-applications/' + id,
        undefined,
        abort.signal
      );
      if (abort.signal.aborted) return;
      if (value.accountId !== accountId) {
        callback.current();
        return;
      }
      setDetail(value.application);
      setReason('');
    } catch (error) {
      if (abort.signal.aborted) return;
      setError(errorText(error));
      if (denied(error)) {
        setQueue(null);
        callback.current();
      }
    }
  }
  async function decide(approve: boolean) {
    if (!detail || deciding) return;
    const payload = {
      expectedAccountId: accountId,
      expectedRevision: detail.revision,
      reason: approve ? null : reason.trim(),
    };
    const fingerprint = JSON.stringify({ id: detail.id, approve, ...payload });
    const requestId =
      decisionRequest.current?.fingerprint === fingerprint
        ? decisionRequest.current.id
        : crypto.randomUUID();
    decisionRequest.current = { fingerprint, id: requestId };
    setDeciding(true);
    setError('');
    try {
      await api(
        '/admin/teacher-applications/' +
          detail.id +
          (approve ? '/approve' : '/reject'),
        {
          ...payload,
          requestId,
        }
      );
      decisionRequest.current = null;
      setDetail(null);
      setReason('');
      setRefresh(n => n + 1);
    } catch (e) {
      setError(
        e instanceof ApiError && e.status === 403
          ? 'Cần MFA/step-up hiện hành và đúng quyền, phạm vi.'
          : errorText(e)
      );
      if (denied(e)) callback.current();
    } finally {
      setDeciding(false);
    }
  }
  function changePage(next: number) {
    request.current?.abort();
    detailRequest.current?.abort();
    setDetail(null);
    setQueue(null);
    setPage(next);
  }
  return (
    <section className="panel">
      <h2>Hồ sơ Teacher chờ xét duyệt</h2>
      <p>
        Quyết định yêu cầu MFA và step-up hiện hành, đúng quyền và phạm vi.
        Duyệt hồ sơ tạo tài khoản Teacher riêng chưa kích hoạt.
      </p>
      <button
        onClick={() => {
          request.current?.abort();
          detailRequest.current?.abort();
          setDetail(null);
          setQueue(null);
          setRefresh(n => n + 1);
        }}
      >
        Tải lại danh sách hồ sơ
      </button>
      {error && <p role="alert">{error}</p>}
      {!queue && !error && <p role="status">Đang tải…</p>}
      {queue && queue.items.length === 0 && <p>Không có hồ sơ đang chờ.</p>}
      {queue && (
        <>
          <ul>
            {queue.items.map(item => (
              <li key={item.id}>
                <button onClick={() => void open(item.id)}>
                  Xem hồ sơ {item.id.slice(0, 8)}
                </button>{' '}
                <time dateTime={item.submittedAt}>
                  {new Date(item.submittedAt).toLocaleString('vi-VN')}
                </time>
              </li>
            ))}
          </ul>
          <button
            disabled={page === 1}
            onClick={() => changePage(page - 1)}
          >
            Trang trước
          </button>
          <button
            disabled={!queue.hasMore}
            onClick={() => changePage(page + 1)}
          >
            Trang sau
          </button>
        </>
      )}
      {detail && (
        <article>
          <h3>Chi tiết hồ sơ Teacher</h3>
          <Details application={detail} />
          {permissions.includes('teachers.applications.approve') && (
            <button
              disabled={deciding}
              onClick={() => void decide(true)}
            >
              Duyệt
            </button>
          )}
          {permissions.includes('teachers.applications.review') && (
            <form
              onSubmit={e => {
                e.preventDefault();
                void decide(false);
              }}
            >
              <label>
                Lý do từ chối
                <textarea
                  required
                  maxLength={2000}
                  value={reason}
                  onChange={e => setReason(e.target.value)}
                />
              </label>
              <button disabled={deciding || !reason.trim()}>Từ chối</button>
            </form>
          )}
        </article>
      )}
    </section>
  );
}
