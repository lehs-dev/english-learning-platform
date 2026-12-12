import { dateTimeFormatter } from '../../shared/formatting/dateTime.js';

export function DiscussionComment({
  comment,
  canReply,
  busy,
  canModerate,
  onCompose: open,
  onRemove,
}) {
  if (comment.removedAt) return <p className="muted">Bình luận đã được gỡ.</p>;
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
          {dateTimeFormatter.format(new Date(comment.createdAt))}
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
              onClick={() => onRemove(comment)}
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
            {canModerate && (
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
