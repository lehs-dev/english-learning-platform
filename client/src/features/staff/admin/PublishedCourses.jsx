import { useState } from 'react';
import { requestApi, useRemote } from '../../../shared/api/useRemote.js';
import { LoadState } from '../../../shared/ui/LoadState.jsx';
import { Button } from '../../../shared/ui/Button.jsx';
import { Card } from '../../../shared/ui/Card.jsx';
import { Modal } from '../../../shared/ui/Modal.jsx';
import { SearchField } from '../../../shared/ui/SearchField.jsx';

export function usePublishedCourses(accountId) {
  const [publishedPage, setPublishedPage] = useState(1);
  const [publishedSearch, setPublishedSearch] = useState('');
  const publishedTerm = publishedSearch.trim();
  const publishedQuery = new URLSearchParams({ page: String(publishedPage) });
  if (publishedTerm) publishedQuery.set('q', publishedTerm);
  const published = useRemote(
    '/admin/courses/published?' + publishedQuery,
    accountId
  );

  return {
    published,
    publishedSearch,
    setPublishedSearch,
    publishedPage,
    setPublishedPage,
    publishedTerm,
  };
}

export function PublishedCourses({
  accountId,
  catalogue,
  busy,
  perform,
  reloadDashboard,
}) {
  const {
    published,
    publishedSearch,
    setPublishedSearch,
    publishedPage,
    setPublishedPage,
    publishedTerm,
  } = catalogue;
  const [takedown, setTakedown] = useState(null);
  const [takedownError, setTakedownError] = useState('');
  const [takedownNotice, setTakedownNotice] = useState('');

  async function moderate(event) {
    event.preventDefault();
    if (busy || !takedown?.reason.trim()) return;

    await perform(async () => {
      setTakedownError('');
      const restore = takedown.row.isBlocked;
      await requestApi(
        `/admin/courses/${takedown.row.id}/${restore ? 'restore' : 'takedown'}`,
        {
          expectedAccountId: accountId,
          revision: takedown.row.revision,
          reason: takedown.reason.trim(),
          ...(restore
            ? { blockId: takedown.row.blockId }
            : { requestKey: takedown.requestKey }),
        },
        accountId
      );
      setTakedown(null);
      setTakedownNotice(
        restore
          ? 'Đã khôi phục phiên bản khóa học.'
          : 'Đã ẩn phiên bản khóa học.'
      );
      await published.reload();
      await reloadDashboard();
    }, setTakedownError);
  }

  return (
    <>
      <Card title="Khóa đã xuất bản">
        <div className="v6-toolbar">
          <SearchField
            value={publishedSearch}
            ariaLabel="Tìm khóa đã xuất bản"
            placeholder="Tìm theo tên khóa…"
            maxLength={160}
            disabled={busy}
            onChange={value => {
              setPublishedSearch(value);
              setPublishedPage(1);
            }}
          />
        </div>
        <LoadState remote={published} />
        {takedownError && !takedown && (
          <p
            role="alert"
            className="v6-error"
          >
            {takedownError}
          </p>
        )}
        {takedownNotice && (
          <p
            role="status"
            className="v6-notice"
          >
            {takedownNotice}
          </p>
        )}
        {published.value &&
          (published.value.items.length > 0 ? (
            <div className="ws-table-wrap">
              <table className="ws-table">
                <thead>
                  <tr>
                    {['Khóa học', 'Phiên bản', 'Trạng thái', 'Kiểm duyệt'].map(
                      label => (
                        <th
                          key={label}
                          scope="col"
                        >
                          {label}
                        </th>
                      )
                    )}
                  </tr>
                </thead>
                <tbody>
                  {published.value.items.map(row => (
                    <tr key={row.id}>
                      <td>{row.title}</td>
                      <td>v{row.number}</td>
                      <td>
                        {row.isArchived
                          ? 'Lưu trữ'
                          : row.isActive
                            ? 'Hiện hành'
                            : 'Đã thay thế'}
                        {row.isBlocked && ' · Đã ẩn'}
                      </td>
                      <td>
                        {(!row.isBlocked ||
                          (row.isActive && published.value.canRestore)) && (
                          <Button
                            danger={!row.isBlocked}
                            disabled={busy}
                            onClick={() => {
                              setTakedownError('');
                              setTakedownNotice('');
                              setTakedown({
                                row,
                                reason: '',
                                requestKey: crypto.randomUUID(),
                              });
                            }}
                          >
                            {row.isBlocked ? 'Khôi phục' : 'Ẩn khóa'}
                          </Button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          ) : (
            <p role="status">
              {publishedTerm
                ? 'Không tìm thấy khóa phù hợp.'
                : 'Chưa có khóa đã xuất bản trên trang này.'}
            </p>
          ))}
        <nav
          className="v6-actions"
          aria-label="Phân trang khóa đã xuất bản"
        >
          <Button
            disabled={publishedPage === 1 || busy || published.loading}
            onClick={() => setPublishedPage(publishedPage - 1)}
          >
            Trang trước
          </Button>
          <span>Trang {publishedPage}</span>
          <Button
            disabled={!published.value?.hasMore || busy || published.loading}
            onClick={() => setPublishedPage(publishedPage + 1)}
          >
            Trang sau
          </Button>
        </nav>
      </Card>
      {takedown && (
        <Modal
          title={`${takedown.row.isBlocked ? 'Khôi phục' : 'Ẩn'} ${takedown.row.title} · v${takedown.row.number}`}
          close={() => {
            if (!busy) setTakedown(null);
          }}
        >
          <p>
            {takedown.row.isBlocked
              ? 'Phiên bản sẽ xuất hiện lại trong danh mục và tiếp tục phục vụ các phiên đã ghi danh.'
              : 'Phiên bản sẽ bị ẩn khỏi danh mục và ngừng truy cập. Kết quả đã lưu vẫn có trong lịch sử.'}
          </p>
          <form
            className="academic-form"
            onSubmit={moderate}
          >
            <label>
              Lý do
              <textarea
                value={takedown.reason}
                required
                maxLength={1000}
                disabled={busy}
                onChange={event =>
                  setTakedown({ ...takedown, reason: event.target.value })
                }
              />
            </label>
            {takedownError && (
              <p
                role="alert"
                className="v6-error"
              >
                {takedownError}
              </p>
            )}
            <div className="v6-actions">
              <Button
                type="submit"
                danger={!takedown.row.isBlocked}
                disabled={busy || !takedown.reason.trim()}
              >
                {takedown.row.isBlocked
                  ? 'Xác nhận khôi phục'
                  : 'Xác nhận ẩn khóa'}
              </Button>
              <Button
                disabled={busy}
                onClick={() => {
                  setTakedown(null);
                  setTakedownError('');
                }}
              >
                Hủy
              </Button>
            </div>
          </form>
        </Modal>
      )}
    </>
  );
}
