import { useState } from 'react';
import { requestApi, useRemote } from '../../../shared/api/useRemote.js';
import { LoadState } from '../../../shared/ui/LoadState.jsx';
import { Button } from '../../../shared/ui/Button.jsx';
import { Modal } from '../../../shared/ui/Modal.jsx';
import { CourseApprovalContent } from './CourseApprovalContent.jsx';

export function CourseApprovalDecision({
  selected,
  accountId,
  busy,
  perform,
  onStart,
  onClose,
  onDecision,
}) {
  const [returnNote, setReturnNote] = useState(null);
  const [decisionError, setDecisionError] = useState('');
  const base = '/admin/courses/' + selected.courseVersionId;
  const details = useRemote(
    base +
      '/review-detail?' +
      new URLSearchParams({
        revision: selected.revision,
        ...(selected.reviewRequestId
          ? { requestId: selected.reviewRequestId }
          : {}),
      }),
    accountId
  );
  const assignedElsewhere =
    selected.assignedReviewerId && selected.assignedReviewerId !== accountId;

  async function decide(action) {
    const note = returnNote?.trim();
    if (
      busy ||
      !details.value ||
      (action === 'return' && (!note || note.length > 2000))
    )
      return;

    await perform(async () => {
      onStart();
      setDecisionError('');
      const payload = {
        revision: selected.revision,
        reviewRequestId: selected.reviewRequestId,
      };
      if (action === 'publish')
        payload.expectedActiveVersionId =
          details.value.activePublicationVersionId;
      if (action === 'return') payload.note = note;
      await requestApi(base + '/' + action, payload, accountId);

      await onDecision(action);
    }, setDecisionError);
  }

  return (
    <Modal
      title={selected.title}
      close={() => {
        if (!busy) onClose();
      }}
    >
      <LoadState remote={details} />
      {details.value && (
        <>
          {selected.teacherName && (
            <p className="muted">
              Giảng viên <strong>{selected.teacherName}</strong>
            </p>
          )}
          <CourseApprovalContent
            item={selected}
            content={details.value.content}
          />
          {decisionError && (
            <p
              role="alert"
              className="v6-error"
            >
              {decisionError}
            </p>
          )}
          {selected.status === 'InReview' &&
            (returnNote === null ? (
              <div className="v6-actions">
                <Button
                  primary
                  disabled={busy || assignedElsewhere}
                  onClick={() => decide('approve')}
                >
                  Duyệt khóa học
                </Button>
                <Button
                  disabled={busy || assignedElsewhere}
                  onClick={() => {
                    setDecisionError('');
                    setReturnNote('');
                  }}
                >
                  Yêu cầu sửa
                </Button>
              </div>
            ) : (
              <form
                className="academic-form academic-review-note"
                onSubmit={event => {
                  event.preventDefault();
                  decide('return');
                }}
              >
                <label>
                  Góp ý gửi giảng viên
                  <textarea
                    autoFocus
                    required
                    rows={4}
                    maxLength={2000}
                    value={returnNote}
                    disabled={busy}
                    onChange={event => setReturnNote(event.target.value)}
                    placeholder="Ghi rõ bài học, câu hỏi hoặc nội dung cần chỉnh sửa."
                  />
                </label>
                <div className="v6-actions">
                  <Button
                    type="submit"
                    primary
                    disabled={busy || assignedElsewhere || !returnNote.trim()}
                  >
                    {busy ? 'Đang gửi…' : 'Gửi yêu cầu sửa'}
                  </Button>
                  <Button
                    disabled={busy}
                    onClick={() => {
                      setReturnNote(null);
                      setDecisionError('');
                    }}
                  >
                    Hủy
                  </Button>
                </div>
              </form>
            ))}
          {selected.status === 'Approved' && (
            <Button
              primary
              disabled={busy}
              onClick={() => decide('publish')}
            >
              Xuất bản khóa học
            </Button>
          )}
        </>
      )}
    </Modal>
  );
}
