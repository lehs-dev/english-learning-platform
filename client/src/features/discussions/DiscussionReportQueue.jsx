import { useState } from 'react';
import { requestApi, useRemote } from '../../shared/api/useRemote.js';
import { dateTimeFormatter } from '../../shared/formatting/dateTime.js';
import { DiscussionLoadState } from './DiscussionLoadState.jsx';
import { DiscussionPagination } from './DiscussionPagination.jsx';

export function DiscussionReportQueue({ accountId }) {
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('Open');
  const [scope, setScope] = useState('All');
  const [decision, setDecision] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const root = '/admin/demo/discussion-reports';
  const remote = useRemote(
    `${root}?${new URLSearchParams({ page: String(page), status, scope })}`,
    accountId
  );
  const moderators = useRemote(`${root}/moderators`, accountId);
  const names = new Map(moderators.value?.map(row => [row.id, row.name]));

  async function save(event) {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError('');
    try {
      const path = `${root}/${decision.row.id}`;
      const command = {
        revision: decision.row.revision,
        reason: decision.reason,
      };
      if (decision.action === 'resolve')
        await requestApi(path, { ...command, hide: decision.hide }, accountId);
      else
        await requestApi(
          path + '/workflow',
          {
            ...command,
            action: decision.action,
            moderatorId: decision.moderatorId,
          },
          accountId
        );
      setDecision(null);
      await remote.reload();
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="study-card">
      <h2>Báo cáo bình luận</h2>
      <DiscussionLoadState remote={remote} />
      <div className="v6-toolbar">
        <label>
          Trạng thái báo cáo
          <select
            value={status}
            onChange={event => {
              setStatus(event.target.value);
              setPage(1);
              setDecision(null);
            }}
          >
            <option value="Open">Đang mở</option>
            <option value="Investigating">Đang điều tra</option>
            <option value="Resolved">Đã xử lý</option>
          </select>
        </label>
        <label>
          Phạm vi báo cáo
          <select
            value={scope}
            onChange={event => {
              setScope(event.target.value);
              setPage(1);
              setDecision(null);
            }}
          >
            <option value="All">Tất cả trong phạm vi</option>
            <option value="Mine">Được giao cho tôi</option>
            <option value="Unassigned">Chưa phân công</option>
          </select>
        </label>
      </div>
      {moderators.error && <DiscussionLoadState remote={moderators} />}
      {error && (
        <p
          role="alert"
          className="academic-error"
        >
          {error}
        </p>
      )}
      {remote.value?.items.length === 0 && (
        <p>Chưa có báo cáo trong phạm vi đã chọn.</p>
      )}
      {remote.value?.items.map(row => {
        const mine = row.moderatorId === accountId;
        const canResolve = !row.moderatorId || (mine && row.investigationAt);
        return (
          <article
            className="academic-comment"
            key={row.id}
          >
            <p>
              {row.resolvedAt
                ? 'Đã xử lý'
                : row.investigationAt
                  ? 'Đang điều tra'
                  : row.moderatorId
                    ? 'Đã phân công'
                    : 'Chưa phân công'}
              {row.moderatorId &&
                ` · ${names.get(row.moderatorId) || 'Quản trị viên được phân công'}`}
            </p>
            <strong>Lý do báo cáo</strong>
            <p className="academic-comment-text">{row.reason}</p>
            <strong>Bình luận</strong>
            <p className="academic-comment-text">
              {row.removedAt ? 'Bình luận đã được gỡ.' : row.text}
            </p>
            <small>{dateTimeFormatter.format(new Date(row.createdAt))}</small>
            {row.investigationNote && (
              <p className="breakable">
                Ghi nhận điều tra · {row.investigationNote}
              </p>
            )}
            {row.resolvedAt ? (
              <p className="breakable">
                {row.hiddenOnResolution === true
                  ? 'Đã ẩn bình luận'
                  : row.hiddenOnResolution === false
                    ? 'Đã bác báo cáo'
                    : 'Kết quả'}{' '}
                · {row.resolution}
              </p>
            ) : (
              <div className="study-actions">
                {(!row.moderatorId || remote.value.canAssign) && (
                  <button
                    className="btn"
                    disabled={busy}
                    onClick={() =>
                      setDecision({
                        row,
                        action: 'assign',
                        moderatorId: remote.value.canAssign ? '' : accountId,
                        reason: '',
                      })
                    }
                  >
                    {row.moderatorId ? 'Chuyển phân công' : 'Phân công'}
                  </button>
                )}
                {mine && (
                  <button
                    className="btn"
                    disabled={busy}
                    onClick={() =>
                      setDecision({ row, action: 'investigate', reason: '' })
                    }
                  >
                    Ghi nhận điều tra
                  </button>
                )}
                <button
                  className="btn"
                  disabled={busy || row.removedAt || !canResolve}
                  onClick={() =>
                    setDecision({
                      row,
                      action: 'resolve',
                      hide: true,
                      reason: '',
                    })
                  }
                >
                  Ẩn bình luận
                </button>
                <button
                  className="btn"
                  disabled={busy || !canResolve}
                  onClick={() =>
                    setDecision({
                      row,
                      action: 'resolve',
                      hide: false,
                      reason: '',
                    })
                  }
                >
                  Bác báo cáo
                </button>
              </div>
            )}
            {decision?.row.id === row.id && (
              <form
                className="academic-form"
                onSubmit={save}
              >
                {decision.action === 'assign' && remote.value.canAssign && (
                  <label>
                    Người xử lý
                    <select
                      required
                      value={decision.moderatorId}
                      onChange={event =>
                        setDecision({
                          ...decision,
                          moderatorId: event.target.value,
                        })
                      }
                    >
                      <option value="">Chọn quản trị viên</option>
                      {moderators.value
                        ?.filter(item => item.id !== row.moderatorId)
                        .map(item => (
                          <option
                            key={item.id}
                            value={item.id}
                          >
                            {item.name}
                          </option>
                        ))}
                    </select>
                  </label>
                )}
                <label>
                  {decision.action === 'investigate'
                    ? 'Nội dung điều tra'
                    : decision.action === 'assign'
                      ? 'Lý do phân công'
                      : decision.hide
                        ? 'Lý do ẩn bình luận'
                        : 'Lý do bác báo cáo'}
                  <textarea
                    required
                    maxLength={500}
                    value={decision.reason}
                    onChange={event =>
                      setDecision({ ...decision, reason: event.target.value })
                    }
                  />
                </label>
                <div className="study-actions">
                  <button
                    className="btn dark"
                    type="submit"
                    disabled={busy}
                  >
                    {decision.action === 'resolve' ? 'Lưu quyết định' : 'Lưu'}
                  </button>
                  <button
                    type="button"
                    className="btn"
                    onClick={() => setDecision(null)}
                  >
                    Hủy
                  </button>
                </div>
              </form>
            )}
          </article>
        );
      })}
      {(page > 1 || remote.value?.hasMore) && (
        <DiscussionPagination
          {...{ page, setPage, hasMore: remote.value?.hasMore, busy }}
        />
      )}
    </section>
  );
}
