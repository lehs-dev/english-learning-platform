import { useEffect, useRef, useState } from 'react';
import { api, ApiError, type Actor } from '../shared/api';
import type { Page } from './types/ScoringPolicies/Page';
import type { Policy } from './types/ScoringPolicies/Policy';

const root = '/admin/scoring-policies';

export function ScoringOverrideForm({
  label,
  value,
  busy,
  onSave,
}: {
  label: string;
  value?: number | null;
  busy: boolean;
  onSave: (v: number | null) => void;
}) {
  const [threshold, setThreshold] = useState(
    value == null ? '' : String(value)
  );
  return (
    <form
      onSubmit={e => {
        e.preventDefault();
        onSave(threshold === '' ? null : Number(threshold));
      }}
    >
      <label>
        {label}
        <input
          type="number"
          min="0"
          max="100"
          step="0.000001"
          value={threshold}
          onChange={e => setThreshold(e.target.value)}
        />
      </label>
      <p className="muted">
        Để trống để kế thừa. Chỉ ảnh hưởng phiên học mới trên phiên bản được
        xuất bản.
      </p>
      <button disabled={busy}>Lưu ngưỡng đạt</button>
    </form>
  );
}

export function ScoringPoliciesPage({
  actor,
  onDenied,
}: {
  actor: Actor;
  onDenied: () => void;
}) {
  const [data, setData] = useState<Page | null>(null),
    [page, setPage] = useState(1);
  const [threshold, setThreshold] = useState('80'),
    [reason, setReason] = useState(''),
    [selected, setSelected] = useState('');
  const [busy, setBusy] = useState(false),
    [error, setError] = useState('');
  const generation = useRef(0);
  const chosen = data?.items.find(x => x.id === selected);
  async function load(n: number) {
    const g = ++generation.current;
    setData(null);
    setSelected('');
    setBusy(true);
    setError('');
    try {
      const result = await api<Page>(root + '?page=' + n);
      const me = await api<Actor>('/auth/me');
      if (g !== generation.current) return;
      if (
        me.id !== actor.id ||
        !me.permissions.includes('admin.access') ||
        !me.permissions.includes('system.configure')
      ) {
        onDenied();
        return;
      }
      setData(result);
      setPage(n);
    } catch (e) {
      if (g === generation.current) {
        setError(e instanceof Error ? e.message : 'Không thể tải chính sách.');
        if (e instanceof ApiError && (e.status === 401 || e.status === 403))
          onDenied();
      }
    } finally {
      if (g === generation.current) setBusy(false);
    }
  }
  useEffect(() => {
    void load(1);
    return () => {
      generation.current++;
    };
  }, [actor.id, actor.permissions.join('|')]);
  async function submit(operation: 'create' | 'edit' | 'approve' | 'activate') {
    if (!data || !reason.trim() || (operation !== 'create' && !chosen)) return;
    const g = ++generation.current;
    setBusy(true);
    setError('');
    const common = { expectedAccountId: actor.id, reason: reason.trim() };
    const config = {
      policyType: 'GlobalScoringThreshold',
      schemaVersion: 1,
      config: { passThreshold: Number(threshold) },
    };
    const body =
      operation === 'create'
        ? { ...common, ...config }
        : operation === 'edit'
          ? { ...common, revision: chosen!.revision, ...config }
          : operation === 'approve'
            ? { ...common, revision: chosen!.revision }
            : {
                ...common,
                revision: chosen!.revision,
                expectedActiveId: data.active.id,
                expectedActiveRevision: data.active.revision,
              };
    try {
      await api<Policy>(
        operation === 'create'
          ? root + '/drafts'
          : root + '/' + chosen!.id + '/' + operation,
        body
      );
      if (g === generation.current) {
        setReason('');
        await load(1);
      }
    } catch (e) {
      if (g === generation.current) {
        setError(e instanceof Error ? e.message : 'Không thể lưu chính sách.');
        if (e instanceof ApiError && (e.status === 401 || e.status === 403)) {
          setData(null);
          onDenied();
        }
      }
    } finally {
      if (g === generation.current) setBusy(false);
    }
  }
  const valid =
    threshold.trim() !== '' &&
    Number.isFinite(Number(threshold)) &&
    Number(threshold) >= 0 &&
    Number(threshold) <= 100;
  return (
    <section
      className="panel"
      aria-label="Chính sách điểm đạt"
    >
      <h2>Chính sách điểm đạt</h2>
      <p>
        Phiên bản đang hoạt động chỉ áp dụng cho phiên học mới. Phiên cũ giữ
        ngưỡng đã ghim. Thay đổi yêu cầu MFA và xác minh gần đây.
      </p>
      <button
        disabled={busy}
        onClick={() => void load(page)}
      >
        Làm mới chính sách
      </button>
      {error && <p role="alert">{error}</p>}
      {data && (
        <>
          <p role="status">
            Đang hoạt động: v{data.active.versionNumber} ·{' '}
            {data.active.config.passThreshold}%
          </p>
          <label>
            Phiên bản chính sách
            <select
              value={selected}
              disabled={busy}
              onChange={e => {
                setSelected(e.target.value);
                const row = data.items.find(x => x.id === e.target.value);
                if (row) setThreshold(String(row.config.passThreshold));
              }}
            >
              <option value="">Tạo bản nháp mới</option>
              {data.items.map(row => (
                <option
                  key={row.id}
                  value={row.id}
                >
                  v{row.versionNumber} · {row.status} ·{' '}
                  {row.config.passThreshold}%
                </option>
              ))}
            </select>
          </label>
          <div className="actions">
            <button
              disabled={busy || page === 1}
              onClick={() => void load(page - 1)}
            >
              Trang trước
            </button>
            <button
              disabled={busy || !data.hasMore}
              onClick={() => void load(page + 1)}
            >
              Trang tiếp
            </button>
          </div>
          <label>
            Ngưỡng toàn hệ thống (%)
            <input
              type="number"
              min="0"
              max="100"
              step="0.000001"
              disabled={busy || (!!chosen && chosen.status !== 'Draft')}
              value={threshold}
              onChange={e => setThreshold(e.target.value)}
            />
          </label>
          <label>
            Lý do thay đổi
            <textarea
              maxLength={500}
              value={reason}
              onChange={e => setReason(e.target.value)}
            />
          </label>
          <div className="actions">
            {!chosen && (
              <button
                disabled={busy || !valid || !reason.trim()}
                onClick={() => void submit('create')}
              >
                Tạo bản nháp
              </button>
            )}
            {chosen?.status === 'Draft' && (
              <>
                <button
                  disabled={busy || !valid || !reason.trim()}
                  onClick={() => void submit('edit')}
                >
                  Lưu bản nháp
                </button>
                <button
                  disabled={busy || !reason.trim()}
                  onClick={() => void submit('approve')}
                >
                  Phê duyệt phiên bản đã lưu
                </button>
              </>
            )}
            {chosen?.status === 'Approved' && (
              <button
                disabled={busy || !reason.trim()}
                onClick={() => {
                  if (window.confirm('Kích hoạt ngay phiên bản này?'))
                    void submit('activate');
                }}
              >
                Kích hoạt chính sách
              </button>
            )}
          </div>
        </>
      )}
    </section>
  );
}
