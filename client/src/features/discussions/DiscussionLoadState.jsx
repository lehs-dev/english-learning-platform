export function DiscussionLoadState({ remote }) {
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
