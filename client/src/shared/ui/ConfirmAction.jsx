import { Modal } from './Modal.jsx';
import { Button } from './Button.jsx';

export function ConfirmAction({
  title,
  message,
  confirmLabel = 'Xác nhận',
  danger = false,
  onConfirm,
  close,
  busy = false,
  error = '',
}) {
  const cancel = () => {
    if (!busy) close();
  };
  return (
    <Modal
      title={title}
      close={cancel}
    >
      <p>{message}</p>
      {error && (
        <p
          role="alert"
          className="v6-error"
        >
          {error}
        </p>
      )}
      <div className="v6-actions">
        <Button
          autoFocus
          disabled={busy}
          onClick={cancel}
        >
          Hủy
        </Button>
        <Button
          primary={!danger}
          danger={danger}
          disabled={busy}
          onClick={onConfirm}
        >
          {busy ? 'Đang xử lý…' : confirmLabel}
        </Button>
      </div>
    </Modal>
  );
}
