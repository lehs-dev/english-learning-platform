import { useEffect, useId, useRef, useState } from 'react';
import { requestApi, useRemote } from '../../shared/api/useRemote.js';
import { DiscussionComment } from './DiscussionComment.jsx';
import { DiscussionCommentForm } from './DiscussionCommentForm.jsx';
import { DiscussionLoadState } from './DiscussionLoadState.jsx';
import { DiscussionPagination } from './DiscussionPagination.jsx';
import { DiscussionRemovalDialog } from './DiscussionRemovalDialog.jsx';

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
      await requestApi(path, payload, accountId);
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
      await requestApi(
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

  function openRemoval(comment) {
    setError('');
    setRemoveError('');
    setRemove(comment);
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
      <DiscussionLoadState remote={remote} />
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
        <DiscussionRemovalDialog
          busy={busy}
          removeError={removeError}
          onSubmit={confirmRemove}
          onCancel={() => setRemove(null)}
        />
      )}
      {form && (
        <DiscussionCommentForm
          form={form}
          busy={busy}
          editor={editor}
          editorHintId={editorHintId}
          whitespaceOnly={whitespaceOnly}
          hasContent={hasContent}
          onSubmit={submit}
          onChange={text => {
            request.current = null;
            setForm({ ...form, text });
          }}
          onCancel={() => setForm(null)}
        />
      )}
      {remote.value?.items.length === 0 && (
        <p className="muted">Chưa có bình luận trên trang này.</p>
      )}
      {remote.value?.items.map(thread => (
        <article
          className="academic-comment"
          key={thread.comment.id}
        >
          <DiscussionComment
            comment={thread.comment}
            canReply={true}
            busy={busy}
            canModerate={remote.value?.canModerate}
            onCompose={open}
            onRemove={openRemoval}
          />
          {thread.replies.length > 0 && (
            <div className="academic-comment-replies">
              {thread.replies.map(reply => (
                <article key={reply.id}>
                  <DiscussionComment
                    comment={reply}
                    canReply={false}
                    busy={busy}
                    canModerate={remote.value?.canModerate}
                    onCompose={open}
                    onRemove={openRemoval}
                  />
                </article>
              ))}
            </div>
          )}
        </article>
      ))}
      {(page > 1 || remote.value?.hasMore) && (
        <DiscussionPagination
          {...{ page, setPage, hasMore: remote.value?.hasMore, busy }}
        />
      )}
    </section>
  );
}
