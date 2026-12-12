import React, { useEffect, useId, useRef, useState } from 'react';
import { academic, useRemote } from './academic';
import { dateTime } from './academic-activity';
import { Modal } from './v6/ui';

function PageButtons({ page, setPage, hasMore, busy }) {
  return (
    <div className="study-actions">
      <button
        className="btn"
        type="button"
        disabled={busy || page === 1}
        onClick={() => setPage(page - 1)}
      >
        Trang trước
      </button>
      <span>Trang {page}</span>
      <button
        className="btn"
        type="button"
        disabled={busy || !hasMore}
        onClick={() => setPage(page + 1)}
      >
        Trang sau
      </button>
    </div>
  );
}

function RemoteState({ remote }) {
  if (remote.error)
    return (
      <p
        role="alert"
        className="academic-error"
      >
        {remote.error}{' '}
        <button
          className="btn"
          type="button"
          onClick={() => remote.reload().catch(() => {})}
        >
          Thử lại
        </button>
      </p>
    );
  if (remote.loading && !remote.value)
    return <p role="status">Đang tải thảo luận…</p>;
  return null;
}

export function CourseDiscussion({ versionId, lessonId, accountId }) {
  const [page, setPage] = useState(1);
  const [form, setForm] = useState(null);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const [remove, setRemove] = useState(null);
  const [removeError, setRemoveError] = useState('');
  const request = useRef(null);
  const removing = useRef(false);
  const editor = useRef(null);
  const editorHintId = useId();
  const hasContent = Boolean(form?.text.trim());
  const whitespaceOnly = Boolean(form?.text) && !hasContent;
  const root = `/lesson-discussions/${versionId}/${lessonId}`;
  const remote = useRemote(`${root}?page=${page}`, accountId);
  useEffect(() => {
    editor.current?.focus();
  }, [form?.kind, form?.comment?.id]);

  async function run(path, payload, message, top = false) {
    if (busy) return;
    setBusy(true);
    setNotice('');
    setError('');
    try {
      await academic(path, payload, accountId);
      setForm(null);
      request.current = null;
      setNotice(message);
      if (top && page !== 1) setPage(1);
      else await remote.reload();
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }

  function open(kind, comment) {
    setForm({ kind, comment, text: kind === 'edit' ? comment.text : '' });
    setError('');
    request.current = null;
  }

  function submit(event) {
    event.preventDefault();
    if (busy || !hasContent) return;
    request.current ??= crypto.randomUUID();
    const comment = form.comment;
    if (form.kind === 'edit') {
      run(
        `${root}/${comment.id}/change`,
        { revision: comment.revision, text: form.text },
        'Đã lưu bình luận.'
      );
    } else if (form.kind === 'report') {
      run(
        `${root}/${comment.id}/report`,
        { requestId: request.current, reason: form.text },
        'Đã gửi báo cáo.'
      );
    } else if (form.kind === 'hide') {
      run(
        `${root}/${comment.id}/hide`,
        { revision: comment.revision, reason: form.text },
        'Đã ẩn bình luận.'
      );
    } else {
      run(
        root,
        { requestId: request.current, parentId: comment?.id, text: form.text },
        'Đã gửi bình luận.',
        form.kind === 'new'
      );
    }
  }

  async function confirmRemove(event) {
    event.preventDefault();
    if (busy || removing.current) return;
    removing.current = true;
    setBusy(true);
    setRemoveError('');
    setNotice('');
    try {
      await academic(
        `${root}/${remove.id}/change`,
        { revision: remove.revision, remove: true },
        accountId
      );
      setRemove(null);
      setForm(null);
      setNotice('Đã gỡ bình luận.');
      await remote.reload().catch(() => {});
    } catch (failure) {
      if (failure.status === 409) {
        setRemove(null);
        setError('Bình luận đã thay đổi. Hãy kiểm tra lại trước khi gỡ.');
        await remote.reload().catch(() => {});
      } else setRemoveError(failure.message);
    } finally {
      removing.current = false;
      setBusy(false);
    }
  }

  function content(comment, canReply) {
    if (comment.removedAt)
      return <p className="muted">Bình luận đã được gỡ.</p>;
    return (
      <>
        <header>
          <strong>
            {comment.name ||
              (comment.authorKind === 'Teacher' ? 'Giảng viên' : 'Học viên')}
          </strong>
          {comment.authorKind === 'Teacher' && (
            <span className="study-tag">Giảng viên</span>
          )}
          <small>
            {dateTime.format(new Date(comment.createdAt))}
            {comment.editedAt && ' · Đã sửa'}
          </small>
        </header>
        <p className="academic-comment-text">{comment.text}</p>
        <div className="study-actions">
          {canReply && (
            <button
              type="button"
              className="btn"
              disabled={busy}
              onClick={() => open('reply', comment)}
            >
              Trả lời
            </button>
          )}
          {comment.own ? (
            <>
              <button
                type="button"
                className="btn"
                disabled={busy}
                onClick={() => open('edit', comment)}
              >
                Sửa
              </button>
              <button
                type="button"
                className="btn"
                disabled={busy}
                onClick={() => {
                  setError('');
                  setRemoveError('');
                  setRemove(comment);
                }}
              >
                Gỡ bình luận
              </button>
            </>
          ) : (
            <>
              <button
                type="button"
                className="btn"
                disabled={busy}
                onClick={() => open('report', comment)}
              >
                Báo cáo
              </button>
              {remote.value?.canModerate && (
                <button
                  type="button"
                  className="btn"
                  disabled={busy}
                  onClick={() => open('hide', comment)}
                >
                  Ẩn bình luận
                </button>
              )}
            </>
          )}
        </div>
      </>
    );
  }

  return (
    <section
      className="study-card"
      aria-label="Thảo luận bài học"
    >
      <div className="study-between">
        <h2>Thảo luận bài học</h2>
        <button
          type="button"
          className="btn"
          disabled={busy || !remote.value}
          onClick={() => open('new', null)}
        >
          Viết bình luận
        </button>
      </div>
      <RemoteState remote={remote} />
      {notice && <p role="status">{notice}</p>}
      {error && (
        <p
          role="alert"
          className="academic-error"
        >
          {error}
        </p>
      )}
      {remove && (
        <Modal
          title="Gỡ bình luận"
          close={() => {
            if (!busy) setRemove(null);
          }}
        >
          <form
            className="academic-form"
            onSubmit={confirmRemove}
          >
            <p>Bạn có muốn gỡ bình luận này? Các phản hồi sẽ vẫn hiển thị.</p>
            {removeError && (
              <p
                role="alert"
                className="academic-error"
              >
                {removeError}
              </p>
            )}
            <div className="study-actions">
              <button
                className="btn"
                type="button"
                disabled={busy}
                onClick={() => setRemove(null)}
              >
                Hủy
              </button>
              <button
                className="btn dark"
                type="submit"
                disabled={busy}
              >
                {busy ? 'Đang gỡ…' : 'Gỡ bình luận'}
              </button>
            </div>
          </form>
        </Modal>
      )}
      {form && (
        <form
          className="academic-form"
          onSubmit={submit}
        >
          <label>
            {{
              report: 'Lý do báo cáo',
              reply: 'Nội dung trả lời',
              hide: 'Lý do ẩn bình luận',
            }[form.kind] || 'Nội dung bình luận'}
            <textarea
              ref={editor}
              value={form.text}
              rows={3}
              maxLength={['report', 'hide'].includes(form.kind) ? 500 : 2000}
              required
              disabled={busy}
              aria-invalid={whitespaceOnly}
              aria-describedby={whitespaceOnly ? editorHintId : undefined}
              onChange={event => {
                request.current = null;
                setForm({ ...form, text: event.target.value });
              }}
            />
          </label>
          {whitespaceOnly && (
            <small
              id={editorHintId}
              role="status"
            >
              Nhập nội dung trước khi gửi.
            </small>
          )}
          <div className="study-actions">
            <button
              className="btn dark"
              type="submit"
              disabled={busy || !hasContent}
            >
              {busy
                ? 'Đang gửi…'
                : form.kind === 'hide'
                  ? 'Xác nhận ẩn'
                  : 'Gửi'}
            </button>
            <button
              className="btn"
              type="button"
              disabled={busy}
              onClick={() => setForm(null)}
            >
              Hủy
            </button>
          </div>
        </form>
      )}
      {remote.value?.items.length === 0 && (
        <p className="muted">Chưa có bình luận trên trang này.</p>
      )}
      {remote.value?.items.map(thread => (
        <article
          className="academic-comment"
          key={thread.comment.id}
        >
          {content(thread.comment, true)}
          {thread.replies.length > 0 && (
            <div className="academic-comment-replies">
              {thread.replies.map(reply => (
                <article key={reply.id}>{content(reply, false)}</article>
              ))}
            </div>
          )}
        </article>
      ))}
      {(page > 1 || remote.value?.hasMore) && (
        <PageButtons
          {...{ page, setPage, hasMore: remote.value?.hasMore, busy }}
        />
      )}
    </section>
  );
}

export function TeacherDiscussionInbox({ accountId, versionId, lessonId }) {
  const [page, setPage] = useState(1);
  const remote = useRemote(
    !versionId ? `/teacher/demo/discussions?page=${page}` : null,
    accountId
  );
  if (versionId && lessonId)
    return (
      <>
        <a
          className="btn"
          href="#/teacher/discussion"
        >
          ← Bình luận cần trả lời
        </a>
        <CourseDiscussion
          key={versionId + lessonId}
          {...{ versionId, lessonId, accountId }}
        />
      </>
    );
  return (
    <section className="study-card">
      <h2>Bình luận cần trả lời</h2>
      <RemoteState remote={remote} />
      {remote.value?.items.length === 0 && (
        <p>Chưa có bình luận cần phản hồi.</p>
      )}
      {remote.value?.items.map(row => (
        <article
          className="academic-comment"
          key={row.id}
        >
          <a
            href={`#/teacher/discussion/${row.courseVersionId}/${row.lessonId}`}
          >
            {row.courseTitle} · {row.lessonTitle}
          </a>
          <p className="academic-comment-text">{row.text}</p>
          <small>{dateTime.format(new Date(row.createdAt))}</small>
        </article>
      ))}
      {(page > 1 || remote.value?.hasMore) && (
        <PageButtons
          {...{
            page,
            setPage,
            hasMore: remote.value?.hasMore,
            busy: remote.loading,
          }}
        />
      )}
    </section>
  );
}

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
        await academic(path, { ...command, hide: decision.hide }, accountId);
      else
        await academic(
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
      <RemoteState remote={remote} />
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
      {moderators.error && <RemoteState remote={moderators} />}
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
            <small>{dateTime.format(new Date(row.createdAt))}</small>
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
        <PageButtons
          {...{ page, setPage, hasMore: remote.value?.hasMore, busy }}
        />
      )}
    </section>
  );
}
