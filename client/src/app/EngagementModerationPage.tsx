import { useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { Actor } from '../shared/api';
import type { Grant } from './types/EngagementModeration/Grant';
import type { View } from './types/EngagementModeration/View';

const root = '/admin/governance/engagement/';

export function EngagementModerationPage({
  actor,
  onDenied,
}: {
  actor: Actor;
  onDenied: () => void;
}) {
  const [id, setId] = useState('');
  const [view, setView] = useState<View | null>(null);
  const [selected, setSelected] = useState<Grant | null>(null);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const can = (code: string) => actor.permissions.includes(code);
  function fail(e: unknown) {
    setError(
      e instanceof ApiError && e.status === 403
        ? 'Cần MFA/step-up hoặc quyền hiện hành.'
        : e instanceof Error
          ? e.message
          : 'Yêu cầu thất bại.'
    );
    setView(null);
    setSelected(null);
    setReason('');
    if (e instanceof ApiError && (e.status === 401 || e.status === 403))
      onDenied();
  }
  async function load(page = 1, learner = id) {
    setBusy(true);
    setError('');
    setView(null);
    setSelected(null);
    setReason('');
    try {
      setView(
        await api<View>(root + encodeURIComponent(learner) + '?page=' + page)
      );
    } catch (e) {
      fail(e);
    } finally {
      setBusy(false);
    }
  }
  async function submit(e: FormEvent<HTMLFormElement>, reverse: boolean) {
    e.preventDefault();
    if (!view) return;
    const learner = view.learnerId;
    setBusy(true);
    setError('');
    setNotice('');
    try {
      const data =
        reverse && selected
          ? { originalGrantId: selected.id }
          : { expectedEventId: view.currentEventId, exclude: !view.excluded };
      await api(root + learner + (reverse ? '/reverse' : '/exclusion'), {
        expectedAccountId: actor.id,
        requestId: crypto.randomUUID(),
        reason,
        ...data,
      });
      setNotice('Đã ghi nhận thao tác và audit.');
      await load(view.page, learner);
    } catch (e) {
      fail(e);
    } finally {
      setBusy(false);
    }
  }
  return (
    <section className="panel">
      <h2>Kiểm duyệt XP và bảng xếp hạng</h2>
      <p>
        Chỉ đảo đúng một khoản XP gốc hoặc thay đổi trạng thái loại khỏi bảng
        xếp hạng; không chỉnh XP tùy ý.
      </p>
      <form
        onSubmit={e => {
          e.preventDefault();
          setNotice('');
          void load();
        }}
      >
        <label>
          ID Learner
          <input
            required
            value={id}
            onChange={e => {
              setId(e.target.value);
              setView(null);
              setSelected(null);
            }}
          />
        </label>
        <button disabled={busy}>Tải dữ liệu kiểm duyệt</button>
      </form>
      {error && <p role="alert">{error}</p>}
      {notice && <p role="status">{notice}</p>}
      {view && (
        <>
          <h3>Khoản XP gốc</h3>
          <ul>
            {view.grants.map(grant => (
              <li key={grant.id}>
                <span>
                  {grant.kind} · +{grant.delta} XP · {grant.occurredAt}
                </span>
                {grant.reversed ? (
                  <span> · Đã đảo</span>
                ) : (
                  can('engagement.xp.reverse') && (
                    <button
                      disabled={busy}
                      onClick={() => {
                        setSelected(grant);
                        setReason('');
                      }}
                    >
                      Chọn khoản {grant.id.slice(0, 8)}
                    </button>
                  )
                )}
              </li>
            ))}
          </ul>
          {selected && (
            <form onSubmit={e => void submit(e, true)}>
              <p>Đảo chính xác −{selected.delta} XP.</p>
              <label>
                Lý do đảo XP
                <textarea
                  required
                  maxLength={1000}
                  value={reason}
                  onChange={e => setReason(e.target.value)}
                />
              </label>
              <button disabled={busy}>Xác nhận đảo XP</button>
            </form>
          )}
          <div className="actions">
            <button
              disabled={view.page <= 1 || busy}
              onClick={() => void load(view.page - 1, view.learnerId)}
            >
              Trang trước
            </button>
            <button
              disabled={!view.hasMore || busy}
              onClick={() => void load(view.page + 1, view.learnerId)}
            >
              Trang sau
            </button>
          </div>
          <h3>Trạng thái bảng xếp hạng</h3>
          <p>
            {view.excluded ? 'Đã loại khỏi bảng xếp hạng' : 'Không bị loại'}
          </p>
          {!selected &&
            can(
              view.excluded
                ? 'engagement.leaderboard.reinstate'
                : 'engagement.leaderboard.exclude'
            ) && (
              <form onSubmit={e => void submit(e, false)}>
                <label>
                  Lý do kiểm duyệt
                  <textarea
                    required
                    maxLength={1000}
                    value={reason}
                    onChange={e => setReason(e.target.value)}
                  />
                </label>
                <button disabled={busy}>
                  {view.excluded ? 'Khôi phục xếp hạng' : 'Loại khỏi xếp hạng'}
                </button>
              </form>
            )}
          {selected && (
            <button
              onClick={() => {
                setSelected(null);
                setReason('');
              }}
            >
              Hủy chọn khoản XP
            </button>
          )}
        </>
      )}
    </section>
  );
}
