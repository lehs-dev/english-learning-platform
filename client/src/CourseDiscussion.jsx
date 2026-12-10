import React, { useEffect, useRef, useState } from 'react';
import { academic, useRemote } from './academic';
import { dateTime } from './academic-activity';

function PageButtons({ page, setPage, hasMore, busy }) {
  return <div className="study-actions">
    <button className="btn" type="button" disabled={busy || page === 1} onClick={() => setPage(page - 1)}>Trang trước</button>
    <span>Trang {page}</span>
    <button className="btn" type="button" disabled={busy || !hasMore} onClick={() => setPage(page + 1)}>Trang sau</button>
  </div>;
}

function RemoteState({ remote }) {
  if (remote.error) return <p role="alert" className="academic-error">{remote.error}{' '}
    <button className="btn" type="button" onClick={() => remote.reload().catch(() => {})}>Thử lại</button></p>;
  if (remote.loading && !remote.value) return <p role="status">Đang tải thảo luận…</p>;
  return null;
}

export function CourseDiscussion({ versionId, lessonId, accountId }) {
  const [page, setPage] = useState(1);
  const [form, setForm] = useState(null);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const [error, setError] = useState('');
  const request = useRef(null);
  const editor = useRef(null);
  const root = `/lesson-discussions/${versionId}/${lessonId}`;
  const remote = useRemote(`${root}?page=${page}`, accountId);
  useEffect(() => { editor.current?.focus(); }, [form?.kind, form?.comment?.id]);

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
    } catch (error) { setError(error.message); }
    finally { setBusy(false); }
  }

  function open(kind, comment) {
    setForm({ kind, comment, text: kind === 'edit' ? comment.text : '' });
    setError('');
    request.current = null;
  }

  function submit(event) {
    event.preventDefault();
    if (!form.text.trim()) return;
    request.current ??= crypto.randomUUID();
    const comment = form.comment;
    if (form.kind === 'edit') {
      run(`${root}/${comment.id}/change`, { revision: comment.revision, text: form.text }, 'Đã lưu bình luận.');
    } else if (form.kind === 'report') {
      run(`${root}/${comment.id}/report`, { requestId: request.current, reason: form.text }, 'Đã gửi báo cáo.');
    } else if (form.kind === 'hide') {
      run(`${root}/${comment.id}/hide`, { revision: comment.revision, reason: form.text }, 'Đã ẩn bình luận.');
    } else {
      run(root, { requestId: request.current, parentId: comment?.id, text: form.text }, 'Đã gửi bình luận.', form.kind === 'new');
    }
  }

  function content(comment, canReply) {
    if (comment.removedAt) return <p className="muted">Bình luận đã được gỡ.</p>;
    return <>
      <header><strong>{comment.name || (comment.authorKind === 'Teacher' ? 'Giảng viên' : 'Học viên')}</strong>
        {comment.authorKind === 'Teacher' && <span className="study-tag">Giảng viên</span>}
        <small>{dateTime.format(new Date(comment.createdAt))}{comment.editedAt && ' · Đã sửa'}</small>
      </header>
      <p className="academic-comment-text">{comment.text}</p>
      <div className="study-actions">
        {canReply && <button type="button" className="btn" disabled={busy} onClick={() => open('reply', comment)}>Trả lời</button>}
        {comment.own ? <>
          <button type="button" className="btn" disabled={busy} onClick={() => open('edit', comment)}>Sửa</button>
          <button type="button" className="btn" disabled={busy} onClick={() => {
            if (window.confirm('Gỡ bình luận này? Các phản hồi sẽ vẫn hiển thị.'))
              run(`${root}/${comment.id}/change`, { revision: comment.revision, remove: true }, 'Đã gỡ bình luận.');
          }}>Gỡ bình luận</button>
        </> : <>
          <button type="button" className="btn" disabled={busy} onClick={() => open('report', comment)}>Báo cáo</button>
          {remote.value?.canModerate && <button type="button" className="btn" disabled={busy} onClick={() => open('hide', comment)}>Ẩn bình luận</button>}
        </>}
      </div>
    </>;
  }

  return <section className="study-card" aria-label="Thảo luận bài học">
    <div className="study-between"><h2>Thảo luận bài học</h2>
      <button type="button" className="btn" disabled={busy || !remote.value} onClick={() => open('new', null)}>Viết bình luận</button>
    </div>
    <RemoteState remote={remote}/>
    {notice && <p role="status">{notice}</p>}
    {error && <p role="alert" className="academic-error">{error}</p>}
    {form && <form className="academic-form" onSubmit={submit}>
      <label>{{ report: 'Lý do báo cáo', reply: 'Nội dung trả lời', hide: 'Lý do ẩn bình luận' }[form.kind] || 'Nội dung bình luận'}
        <textarea ref={editor} value={form.text} rows={3} maxLength={['report', 'hide'].includes(form.kind) ? 500 : 2000} required disabled={busy}
          onChange={event => { request.current = null; setForm({ ...form, text: event.target.value }); }}/>
      </label>
      <div className="study-actions"><button className="btn dark" type="submit" disabled={busy}>{busy ? 'Đang gửi…' : form.kind === 'hide' ? 'Xác nhận ẩn' : 'Gửi'}</button>
        <button className="btn" type="button" disabled={busy} onClick={() => setForm(null)}>Hủy</button></div>
    </form>}
    {remote.value?.items.length === 0 && <p className="muted">Chưa có bình luận trên trang này.</p>}
    {remote.value?.items.map(thread => <article className="academic-comment" key={thread.comment.id}>
      {content(thread.comment, true)}
      {thread.replies.length > 0 && <div className="academic-comment-replies">{thread.replies.map(reply =>
        <article key={reply.id}>{content(reply, false)}</article>)}</div>}
    </article>)}
    {(page > 1 || remote.value?.hasMore) && <PageButtons {...{ page, setPage, hasMore: remote.value?.hasMore, busy }}/>}</section>;
}

export function TeacherDiscussionInbox({ accountId, versionId, lessonId }) {
  const [page, setPage] = useState(1);
  const remote = useRemote(!versionId ? `/teacher/demo/discussions?page=${page}` : null, accountId);
  if (versionId && lessonId) return <><a className="btn" href="#/teacher/discussion">← Bình luận cần trả lời</a>
    <CourseDiscussion key={versionId + lessonId} {...{ versionId, lessonId, accountId }}/></>;
  return <section className="study-card"><h2>Bình luận cần trả lời</h2><RemoteState remote={remote}/>
    {remote.value?.items.length === 0 && <p>Chưa có bình luận cần phản hồi.</p>}
    {remote.value?.items.map(row => <article className="academic-comment" key={row.id}>
      <a href={`#/teacher/discussion/${row.courseVersionId}/${row.lessonId}`}>{row.courseTitle} · {row.lessonTitle}</a>
      <p className="academic-comment-text">{row.text}</p><small>{dateTime.format(new Date(row.createdAt))}</small>
    </article>)}
    {(page > 1 || remote.value?.hasMore) && <PageButtons {...{ page, setPage, hasMore: remote.value?.hasMore, busy: remote.loading }}/>}</section>;
}

export function DiscussionReportQueue({ accountId }) {
  const [page, setPage] = useState(1);
  const [decision, setDecision] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const root = '/admin/demo/discussion-reports';
  const remote = useRemote(`${root}?page=${page}`, accountId);

  async function save(event) {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError('');
    try {
      await academic(`${root}/${decision.row.id}`, { revision: decision.row.revision, hide: decision.hide, reason: decision.reason }, accountId);
      setDecision(null);
      await remote.reload();
    } catch (error) { setError(error.message); }
    finally { setBusy(false); }
  }

  return <section className="study-card"><h2>Báo cáo bình luận</h2><RemoteState remote={remote}/>
    {error && <p role="alert" className="academic-error">{error}</p>}
    {remote.value?.items.length === 0 && <p>Chưa có báo cáo cần xử lý.</p>}
    {remote.value?.items.map(row => <article className="academic-comment" key={row.id}>
      <strong>Lý do báo cáo</strong><p className="academic-comment-text">{row.reason}</p>
      <strong>Bình luận</strong><p className="academic-comment-text">{row.removedAt ? 'Bình luận đã được gỡ.' : row.text}</p>
      <small>{dateTime.format(new Date(row.createdAt))}</small>
      <div className="study-actions">
        <button className="btn" disabled={busy || row.removedAt} onClick={() => setDecision({ row, hide: true, reason: '' })}>Ẩn bình luận</button>
        <button className="btn" disabled={busy} onClick={() => setDecision({ row, hide: false, reason: '' })}>Bác báo cáo</button>
      </div>
      {decision?.row.id === row.id && <form className="academic-form" onSubmit={save}>
        <label>Lý do {decision.hide ? 'ẩn bình luận' : 'bác báo cáo'}<textarea required maxLength={500} value={decision.reason}
          onChange={event => setDecision({ ...decision, reason: event.target.value })}/></label>
        <button className="btn dark" type="submit" disabled={busy}>Lưu quyết định</button>
      </form>}
    </article>)}
    {(page > 1 || remote.value?.hasMore) && <PageButtons {...{ page, setPage, hasMore: remote.value?.hasMore, busy }}/>}</section>;
}
