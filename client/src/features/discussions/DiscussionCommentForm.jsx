export function DiscussionCommentForm({
  form,
  busy,
  editor,
  editorHintId,
  whitespaceOnly,
  hasContent,
  onSubmit: submit,
  onChange,
  onCancel,
}) {
  return (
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
          onChange={event => onChange(event.target.value)}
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
          {busy ? 'Đang gửi…' : form.kind === 'hide' ? 'Xác nhận ẩn' : 'Gửi'}
        </button>
        <button
          className="btn"
          type="button"
          disabled={busy}
          onClick={onCancel}
        >
          Hủy
        </button>
      </div>
    </form>
  );
}
