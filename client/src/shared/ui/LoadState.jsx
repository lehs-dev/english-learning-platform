export function LoadState({ remote, loading = 'Đang tải…' }) {
  if (remote.error)
    return (
      <p
        role="alert"
        className="academic-error"
      >
        {remote.error}{' '}
        <button
          className="btn"
          onClick={() => remote.reload().catch(() => {})}
        >
          Thử lại
        </button>
      </p>
    );
  return remote.loading && !remote.value ? (
    <p role="status">{loading}</p>
  ) : null;
}
