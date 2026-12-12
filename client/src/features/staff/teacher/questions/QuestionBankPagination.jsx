import { Button } from '../../../../shared/ui/Button.jsx';

export function QuestionBankPagination({ bank }) {
  const { remote, page, setPage } = bank;
  return (
    <>
      {remote.error && (
        <p role="alert">
          {remote.error}{' '}
          <Button onClick={() => remote.reload().catch(() => {})}>
            Thử lại
          </Button>
        </p>
      )}
      {remote.loading && !remote.value && (
        <p role="status">Đang tải câu hỏi…</p>
      )}
      {remote.value?.items.length === 0 && <p>Chưa tìm thấy câu hỏi.</p>}
      {(page > 1 || remote.value?.hasMore) && (
        <div className="v6-actions">
          <Button
            disabled={page === 1 || remote.loading}
            onClick={() => setPage(page - 1)}
          >
            Trang trước
          </Button>
          <span>Trang {page}</span>
          <Button
            disabled={!remote.value?.hasMore || remote.loading}
            onClick={() => setPage(page + 1)}
          >
            Trang sau
          </Button>
        </div>
      )}
    </>
  );
}
