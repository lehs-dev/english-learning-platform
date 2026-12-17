import { Button, Link } from '../StudyControls.jsx';
import { StudyHistory, StudyXp } from '../StudyHistory.jsx';

export function SessionResult({
  activity,
  accountId,
  back,
  practice,
  completedDetail,
  errorView,
}) {
  const { session, busy, begin, reset } = practice;
  return (
    <section className="study-card study-result">
      <span
        className="study-finish-mark"
        aria-hidden="true"
      >
        ✓
      </span>
      <span className="study-kicker">ĐÃ LƯU KẾT QUẢ</span>
      <h2>
        {session.result.percent === null
          ? 'Bạn đã hoàn thành!'
          : `Kết quả ${session.result.percent}%`}
      </h2>
      <p>
        {session.result.percent === null ? (
          `${session.result.answered} mục tự xác nhận/ôn nhớ, không tính điểm tự động.`
        ) : (
          <>
            Đạt {session.result.earned}/{session.result.total} điểm
            {session.result.assisted > 0 &&
              ` · ${session.result.assisted} câu đã xem đáp án`}
          </>
        )}
      </p>
      <div className="study-actions">
        <Button
          primary
          onClick={reset}
        >
          Luyện lại
        </Button>
        {session.result.missedIds.length > 0 && !session.isRetry && (
          <Button
            disabled={busy}
            onClick={() => begin(false, session.id)}
          >
            Ôn {session.result.missedIds.length} câu chưa đạt điểm
          </Button>
        )}
        {back && <Link to={back}>Về danh sách</Link>}
      </div>
      {errorView}
      {completedDetail.value && (
        <StudyXp
          awards={completedDetail.value.xpAwards}
          reason={completedDetail.value.xpReason}
        />
      )}
      {completedDetail.error && (
        <p role="alert">
          {completedDetail.error}{' '}
          <Button onClick={() => completedDetail.reload().catch(() => {})}>
            Tải lại XP
          </Button>
        </p>
      )}
      <StudyHistory
        accountId={accountId}
        activity={activity.id}
        mode={activity.mode}
        hideWhenEmpty
      />
      <h3>Chi tiết từng câu</h3>
      {session.items.map(question => {
        const response = session.answers[question.id];
        return (
          <details
            key={question.id}
            className="study-review"
          >
            <summary>
              {response?.correct === true
                ? '✓'
                : response?.correct === false
                  ? '○'
                  : '•'}{' '}
              {question.prompt}
            </summary>
            <p>Bạn trả lời: {response?.value || '(Bỏ qua)'}</p>
            {response?.assisted && (
              <p>
                {response.correct ? 'Đúng · ' : ''}Đã xem đáp án hỗ trợ · 0 điểm
              </p>
            )}
            {question.reference && <p>{question.reference}</p>}
            {question.correct && <p>Đáp án: {question.correct}</p>}
            {question.accepted && (
              <p>Đáp án tham chiếu: {question.accepted.join(' / ')}</p>
            )}
            {question.explanation && <small>{question.explanation}</small>}
          </details>
        );
      })}
    </section>
  );
}
