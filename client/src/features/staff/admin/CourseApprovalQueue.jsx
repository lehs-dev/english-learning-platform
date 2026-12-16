import { useState } from 'react';
import { useExclusiveAction } from '../../../shared/hooks/useExclusiveAction.js';
import { requestApi, useRemote } from '../../../shared/api/useRemote.js';
import { LoadState } from '../../../shared/ui/LoadState.jsx';
import { Button } from '../../../shared/ui/Button.jsx';
import { Card } from '../../../shared/ui/Card.jsx';
import { FilterSelect } from '../../../shared/ui/FilterSelect.jsx';
import { Modal } from '../../../shared/ui/Modal.jsx';
import { DataTable } from '../../../shared/ui/DataTable.jsx';
import { usePublishedCourses, PublishedCourses } from './PublishedCourses.jsx';
import { CourseApprovalDecision } from './CourseApprovalDecision.jsx';

const reviewStatuses = {
  InReview: 'Chờ duyệt',
  Approved: 'Đã duyệt · Chờ xuất bản',
  ChangesRequested: 'Yêu cầu sửa',
};

export function CourseApprovalQueue({ account, reloadDashboard }) {
  const [queuePage, setQueuePage] = useState(1);
  const [queueStatus, setQueueStatus] = useState('');
  const [queueSearch, setQueueSearch] = useState('');
  const queueQuery = new URLSearchParams({
    page: String(queuePage),
    pageSize: '20',
    q: queueSearch,
  });
  if (queueStatus) queueQuery.set('status', queueStatus);
  const queue = useRemote('/admin/courses/queue?' + queueQuery, account.id);
  const moderators = useRemote(
    '/admin/demo/discussion-reports/moderators',
    account.id
  );

  const catalogue = usePublishedCourses(account.id);
  const [selected, setSelected] = useState(null);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const { busy, perform } = useExclusiveAction();
  const [assignment, setAssignment] = useState(null);

  async function onDecision(action) {
    setSelected(null);
    setNotice(
      {
        publish: 'Đã xuất bản khóa học.',
        return: 'Đã gửi yêu cầu sửa cho giảng viên.',
        approve: 'Đã duyệt khóa học.',
      }[action]
    );
    const updates = [queue.reload(), reloadDashboard()];
    if (action === 'publish') updates.push(catalogue.published.reload());
    await Promise.allSettled(updates);
  }

  async function assign(event) {
    event.preventDefault();
    if (busy || !assignment?.reviewer || !assignment.reason.trim()) return;

    await perform(async () => {
      setError('');
      const row = assignment.row;
      await requestApi(
        `/admin/courses/${row.courseVersionId}/review-assignment`,
        {
          courseRevision: row.revision,
          reviewRequestId: row.reviewRequestId,
          assignmentRevision: row.assignmentRevision,
          reviewerId: assignment.reviewer,
          reason: assignment.reason.trim(),
        },
        account.id
      );
      setAssignment(null);
      await queue.reload();
      setNotice('Đã phân công người duyệt.');
    }, setError);
  }

  return (
    <>
      <Card title="Hàng chờ kiểm duyệt">
        <LoadState remote={queue} />
        <p className="muted">
          Xem bài giảng, media và đáp án trước khi duyệt hoặc gửi góp ý. Khi
          khóa đã duyệt, mở lại hồ sơ để xuất bản.
        </p>
        <div className="v6-toolbar staff-review-filters">
          <label>
            Tìm khóa hoặc giảng viên
            <input
              value={queueSearch}
              maxLength={160}
              onChange={event => {
                setQueuePage(1);
                setQueueSearch(event.target.value);
              }}
            />
          </label>
          <FilterSelect
            title="Trạng thái hàng chờ"
            value={queueStatus}
            onChange={value => {
              setQueuePage(1);
              setQueueStatus(value);
            }}
            items={Object.entries(reviewStatuses).map(([value, title]) => ({
              value,
              title,
            }))}
          />
        </div>
        {error && (
          <p
            role="alert"
            className="v6-error"
          >
            {error}
          </p>
        )}
        {notice && (
          <p
            role="status"
            className="v6-notice"
          >
            {notice}
          </p>
        )}
        {queue.value && (
          <DataTable
            rows={queue.value.items.map(row => ({
              ...row,
              id: row.courseVersionId,
            }))}
            placeholder="Lọc trong trang này…"
            columns={[
              ['Khóa học', row => row.title],
              ['Giảng viên', row => row.teacherName || '—'],
              ['Trạng thái', row => reviewStatuses[row.status]],
              ['Phiên bản', row => 'v' + row.versionNumber],
              [
                'Người duyệt',
                row =>
                  moderators.value?.find(
                    item => item.id === row.assignedReviewerId
                  )?.name || (row.assignedReviewerId ? 'Đã phân công' : '—'),
              ],
              [
                'Thao tác',
                row => (
                  <div className="v6-actions">
                    {row.status === 'ChangesRequested' ? (
                      <small>Chờ giảng viên sửa và gửi lại</small>
                    ) : (
                      <Button onClick={() => setSelected(row)}>
                        Xem hồ sơ
                      </Button>
                    )}
                    {row.status === 'InReview' &&
                      row.reviewRequestId &&
                      !!moderators.value?.length && (
                        <Button
                          onClick={() => {
                            setError('');
                            setAssignment({ row, reviewer: '', reason: '' });
                          }}
                        >
                          Phân công người duyệt
                        </Button>
                      )}
                  </div>
                ),
              ],
            ]}
          />
        )}
        {queue.value?.totalPages > 1 && (
          <div className="v6-actions">
            <Button
              disabled={queuePage <= 1}
              onClick={() => setQueuePage(queuePage - 1)}
            >
              Trang trước hàng chờ
            </Button>
            <span>
              Trang {queuePage}/{queue.value.totalPages}
            </span>
            <Button
              disabled={queuePage >= queue.value.totalPages}
              onClick={() => setQueuePage(queuePage + 1)}
            >
              Trang sau hàng chờ
            </Button>
          </div>
        )}
      </Card>
      {assignment && (
        <Modal
          title="Phân công người duyệt"
          close={() => {
            if (!busy) setAssignment(null);
          }}
        >
          {error && <p role="alert">{error}</p>}
          <form
            className="academic-form"
            onSubmit={assign}
          >
            <label>
              Người duyệt
              <select
                required
                value={assignment.reviewer}
                onChange={event =>
                  setAssignment({ ...assignment, reviewer: event.target.value })
                }
              >
                <option value="">Chọn người duyệt</option>
                {moderators.value
                  ?.filter(
                    item => item.id !== assignment.row.assignedReviewerId
                  )
                  .map(item => (
                    <option
                      value={item.id}
                      key={item.id}
                    >
                      {item.name}
                    </option>
                  ))}
              </select>
            </label>
            <label>
              Lý do phân công
              <textarea
                required
                maxLength={500}
                value={assignment.reason}
                onChange={event =>
                  setAssignment({ ...assignment, reason: event.target.value })
                }
              />
            </label>
            <Button
              type="submit"
              primary
              disabled={busy}
            >
              Lưu phân công
            </Button>
          </form>
        </Modal>
      )}

      <PublishedCourses
        {...{ catalogue, busy, perform, reloadDashboard }}
        accountId={account.id}
      />
      {selected && (
        <CourseApprovalDecision
          key={selected.courseVersionId}
          {...{ selected, busy, onDecision, perform }}
          accountId={account.id}
          onStart={() => setNotice('')}
          onClose={() => setSelected(null)}
        />
      )}
    </>
  );
}
