import { useState } from 'react';
import { Button } from '../../../shared/ui/Button.jsx';
import { Card } from '../../../shared/ui/Card.jsx';
import { Modal } from '../../../shared/ui/Modal.jsx';
import { staffStatusLabel } from '../staffStatusLabels.js';

export function TeacherApplicationQueue({ rows, reload, run, busy, error }) {
  const [rejecting, setRejecting] = useState(null);
  const [reason, setReason] = useState('');
  return (
    <Card title="Hồ sơ ứng tuyển giảng viên">
      <div className="academic-list">
        {rows.map(row => (
          <details key={row.id}>
            <summary>
              {row.name} · {staffStatusLabel(row.status)}
            </summary>
            <p>{row.bio}</p>
            <p>{row.teachingExperience}</p>
            <p>{row.motivation}</p>
            <p>{row.qualificationSummary}</p>
            {row.decisionReason && <p>{row.decisionReason}</p>}
            {row.needsProvisioning && (
              <p>
                Hồ sơ đã duyệt. Hãy cấp tài khoản để ứng viên có thể kích hoạt.
              </p>
            )}
            {(row.status === 'Pending' || row.needsProvisioning) && (
              <div className="v6-actions">
                <Button
                  primary
                  disabled={busy}
                  onClick={() =>
                    run(
                      '/admin/demo/applications/' + row.id,
                      { revision: row.revision, approve: true },
                      reload,
                      'Đã cấp tài khoản giảng viên. Ứng viên có thể kích hoạt trong hồ sơ học viên.'
                    )
                  }
                >
                  {row.needsProvisioning ? 'Cấp tài khoản' : 'Duyệt hồ sơ'}
                </Button>
                {row.status === 'Pending' && (
                  <Button
                    danger
                    disabled={busy}
                    onClick={() => {
                      setRejecting(row);
                      setReason('');
                    }}
                  >
                    Từ chối
                  </Button>
                )}
              </div>
            )}
          </details>
        ))}
      </div>
      {!rows.length && <p>Chưa có hồ sơ.</p>}
      {rejecting && (
        <Modal
          title="Từ chối hồ sơ ứng tuyển"
          close={() => {
            if (!busy) setRejecting(null);
          }}
        >
          <p>
            Ứng viên <strong>{rejecting.name}</strong>
          </p>
          <form
            className="academic-form"
            onSubmit={event => {
              event.preventDefault();
              if (!reason.trim() || busy) return;
              run(
                '/admin/demo/applications/' + rejecting.id,
                {
                  revision: rejecting.revision,
                  approve: false,
                  reason: reason.trim(),
                },
                async () => {
                  setRejecting(null);
                  await reload();
                },
                'Đã lưu lý do từ chối hồ sơ.'
              );
            }}
          >
            <label>
              Lý do từ chối
              <textarea
                autoFocus
                required
                rows={4}
                maxLength={1000}
                value={reason}
                disabled={busy}
                onChange={event => setReason(event.target.value)}
              />
            </label>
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
                type="submit"
                danger
                disabled={busy || !reason.trim()}
              >
                Xác nhận từ chối
              </Button>
              <Button
                disabled={busy}
                onClick={() => setRejecting(null)}
              >
                Hủy
              </Button>
            </div>
          </form>
        </Modal>
      )}
    </Card>
  );
}
