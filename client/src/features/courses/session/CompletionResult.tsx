import { diffAnswerWords } from '../../../shared/formatting/answerText.ts';
import {
  QuizAnswerFeedbackList,
  QuizAttemptHistory,
} from './ActivityRenderer.tsx';
import type { CompletionResultData } from './activityModels.ts';

export type { CompletionResultData } from './activityModels.ts';

export function CompletionResult({ result }: { result: CompletionResultData }) {
  const assessment =
    result.passed === null
      ? 'Không có điểm đánh giá'
      : result.passed
        ? 'Đạt'
        : 'Chưa đạt';
  return (
    <section aria-label="Kết quả hoàn thành">
      <article
        className="panel"
        role="status"
      >
        <h2>Đã hoàn thành bài học</h2>
        {!result.isCourseLesson && <p>{assessment}</p>}
        {result.scorePercent !== null && (
          <p>
            Điểm: {result.earnedPoints} / {result.maxPoints} (
            {result.scorePercent}%)
          </p>
        )}
      </article>
      {result.xpAwards &&
        (result.xpAwards.length ? (
          <ul aria-label="XP của bài học">
            {result.xpAwards.map(({ kind, delta }) => (
              <li key={kind}>
                +{delta} XP ·{' '}
                {{
                  LessonCompleted: 'Lần đầu hoàn thành bài học',
                  LessonPerfect: 'Lần đầu đạt điểm hoàn hảo đủ điều kiện',
                  SectionCompleted: 'Lần đầu hoàn thành chương đủ điều kiện',
                }[kind] || kind}
              </li>
            ))}
          </ul>
        ) : (
          <p>0 XP · Lượt học này chưa có điều kiện nhận thưởng mới.</p>
        ))}
      {result.finalAttempts.length > 0 && (
        <details>
          <summary>Kết quả từng câu</summary>
          <ol>
            {result.finalAttempts.map(attempt => (
              <li key={attempt.exerciseId}>
                {attempt.correct ? 'Chính xác' : 'Chưa chính xác'} ·{' '}
                {attempt.earnedPoints}/{attempt.maxPoints} điểm
                {attempt.submittedAnswers?.length ? (
                  <p className="breakable">
                    Bạn trả lời · {attempt.submittedAnswers.join(' / ')}
                  </p>
                ) : null}
                {attempt.referenceAnswers?.length ? (
                  <p className="breakable">
                    Đáp án tham chiếu · {attempt.referenceAnswers.join(' / ')}
                  </p>
                ) : null}
                {!attempt.correct && attempt.typingComparison && (
                  <div
                    className="study-diff"
                    aria-label="Đối chiếu theo cách chấm"
                  >
                    {diffAnswerWords(
                      attempt.typingComparison.submitted,
                      attempt.typingComparison.reference,
                      value => value
                    ).map((segment, index) => (
                      <span
                        key={index}
                        className={segment.kind}
                      >
                        {segment.text}
                      </span>
                    ))}
                  </div>
                )}
                {attempt.quizReview && (
                  <QuizAnswerFeedbackList review={attempt.quizReview} />
                )}
                {attempt.feedback && (
                  <p className="breakable">{attempt.feedback}</p>
                )}
              </li>
            ))}
          </ol>
        </details>
      )}
      {result.quizAttempts?.length ? (
        <QuizAttemptHistory attempts={result.quizAttempts} />
      ) : null}
    </section>
  );
}
