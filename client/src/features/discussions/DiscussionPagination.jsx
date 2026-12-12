export function DiscussionPagination({ page, setPage, hasMore, busy }) {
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
