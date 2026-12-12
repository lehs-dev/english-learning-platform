import { Modal } from '../../shared/ui/Modal.jsx';

export function DiscussionRemovalDialog({
  busy,
  removeError,
  onSubmit: confirmRemove,
  onCancel,
}) {
  return (
    <Modal
      title="Gỡ bình luận"
      close={() => {
        if (!busy) onCancel();
      }}
    >
      <form
        className="academic-form"
        onSubmit={confirmRemove}
      >
        <p>Bạn có muốn gỡ bình luận này? Các phản hồi sẽ vẫn hiển thị.</p>
        {removeError && (
          <p
            role="alert"
            className="academic-error"
          >
            {removeError}
          </p>
        )}
        <div className="study-actions">
          <button
            className="btn"
            type="button"
            disabled={busy}
            onClick={onCancel}
          >
            Hủy
          </button>
          <button
            className="btn dark"
            type="submit"
            disabled={busy}
          >
            {busy ? 'Đang gỡ…' : 'Gỡ bình luận'}
          </button>
        </div>
      </form>
    </Modal>
  );
}
