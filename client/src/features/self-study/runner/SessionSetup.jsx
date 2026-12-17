import { Button, Link } from '../StudyControls.jsx';
import { StudyHistory } from '../StudyHistory.jsx';
import { ConfirmAction } from '../../../shared/ui/ConfirmAction.jsx';

export function SessionSetup({
  activity,
  accountId,
  back,
  selection,
  practice,
  audio,
  title,
  itemCount,
  errorView,
}) {
  const {
    active,
    activeRetry,
    activeVideoTest,
    hasStarted,
    intent,
    setIntent,
  } = selection;
  const {
    busy,
    begin,
    resumeRetry,
    restart,
    confirmRestart,
    cancelTest,
    restartSession,
    error,
  } = practice;
  const { speechRequired, audioBlocked, player } = audio;
  const isVideo = activity.module === 'Video';
  const isScored =
    activity.preview?.scored ??
    activity.items.some(item => item.type === 'choice' || item.type === 'text');
  return (
    <>
      <section className="study-card study-setup">
        <div className="study-between">
          <div>
            <span className="study-kicker">
              {active ? 'Đang học' : 'Chuẩn bị luyện tập'}
            </span>
            <h2>{title}</h2>
            <p className="muted">
              {itemCount} mục · {activity.level || 'Luyện tập cá nhân'} · Tự
              động lưu tiến độ
            </p>
          </div>
          <div className="study-actions">
            {activity.mode !== 'review' && (
              <label>
                Hình thức{' '}
                <select
                  value={intent}
                  disabled={busy || activeVideoTest || activity.resumeOnly}
                  onChange={e => setIntent(e.target.value)}
                >
                  <option value="Study">Học</option>
                  <option value="Practice">Luyện tập</option>
                  {activity.mode !== 'copy' &&
                    (isScored || intent === 'Test') && (
                      <option value="Test">Kiểm tra</option>
                    )}
                </select>
              </label>
            )}
            {(!activity.resumeOnly || active) && (
              <Button
                primary
                disabled={busy || audioBlocked}
                onClick={() => begin()}
              >
                {active ? 'Tiếp tục phiên đang học' : 'Bắt đầu luyện →'}
              </Button>
            )}
          </div>
        </div>
        {activity.resumeOnly && (
          <p>Chế độ này chỉ mở để tiếp tục phiên đã bắt đầu.</p>
        )}
        {speechRequired && player && (
          <div className="study-actions">
            {player}
            <small>
              Nghe mẫu trước khi {active ? 'tiếp tục' : 'bắt đầu'} bài luyện.
            </small>
            {back && <Link to={back}>Chọn bài khác</Link>}
          </div>
        )}
        {activeRetry && (
          <div className="study-actions">
            <Button
              disabled={busy}
              onClick={() => resumeRetry(activeRetry)}
            >
              Tiếp tục lượt ôn
            </Button>
            <small>
              Đã trả lời {Object.keys(activeRetry.answers).length}/
              {activeRetry.items.length}
            </small>
          </div>
        )}
        {!active && hasStarted && (
          <p>
            Có phiên đang học ở hình thức hoặc chế độ khác. Đổi lại lựa chọn để
            tiếp tục.
          </p>
        )}
        {active && (
          <p>
            Đã trả lời {Object.keys(active.answers).length}/
            {active.items.length}.{' '}
            {!activity.resumeOnly && (
              <Button
                disabled={busy || audioBlocked}
                onClick={() => confirmRestart(active)}
              >
                Bắt đầu lại
              </Button>
            )}
            {isVideo && active.intent === 'Test' && (
              <Button
                disabled={busy}
                onClick={() => cancelTest(active)}
              >
                Hủy bài kiểm tra
              </Button>
            )}
          </p>
        )}
        {activity.mode === 'translate' && (
          <p>
            Điểm dựa trên các bản dịch tham chiếu. Các cách diễn đạt ngoài danh
            sách có thể chưa được chấp nhận.
          </p>
        )}
        {!restart && errorView}
      </section>
      <StudyHistory
        accountId={accountId}
        activity={activity.id}
        mode={activity.mode}
        hideWhenEmpty
      />
      {restart && (
        <ConfirmAction
          title="Bắt đầu lại bài luyện"
          message="Lượt đang làm sẽ dừng và bạn sẽ bắt đầu một lượt mới."
          confirmLabel="Bắt đầu lượt mới"
          {...{ busy, error }}
          close={() => confirmRestart(null)}
          onConfirm={restartSession}
        />
      )}
    </>
  );
}
