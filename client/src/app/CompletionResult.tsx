import { useEffect, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type { Actor } from '../shared/api';
import { QuizAttemptHistory, QuizReviewList } from '../shared/ActivityRenderer';
import { answerDiff } from '../study/model.js';
import type { CompletionResultData } from './types/CompletionResult/CompletionResultData';

export type { CompletionResultData } from './types/CompletionResult/CompletionResultData';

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
                    {answerDiff(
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
                  <QuizReviewList review={attempt.quizReview} />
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

export function LearningResult({
  id,
  owner,
  onUnauthorized,
}: {
  id: string;
  owner: string;
  onUnauthorized: () => void;
}) {
  const [result, setResult] = useState<CompletionResultData | null>(null);
  const [error, setError] = useState('');
  const [retry, setRetry] = useState(0);
  useEffect(() => {
    const request = new AbortController();
    void (async () => {
      try {
        const value = await api<CompletionResultData>(
          `/sessions/${id}/result`,
          undefined,
          request.signal
        );
        const actor = await api<Actor>('/auth/me', undefined, request.signal);
        if (request.signal.aborted) return;
        if (owner !== actor.id) {
          onUnauthorized();
          return;
        }
        setResult(value);
      } catch (e) {
        if (request.signal.aborted) return;
        if (e instanceof ApiError && e.status === 401) {
          onUnauthorized();
          return;
        }
        setError(
          e instanceof ApiError && e.status === 404
            ? 'Phiên này chưa có kết quả đã lưu.'
            : 'Không tải được kết quả.'
        );
      }
    })();
    return () => request.abort();
  }, [id, owner, retry, onUnauthorized]);
  if (error)
    return (
      <div>
        <p role="alert">{error}</p>
        <button
          onClick={() => {
            setError('');
            setRetry(n => n + 1);
          }}
        >
          Thử lại kết quả
        </button>
      </div>
    );
  return result ? (
    <CompletionResult result={result} />
  ) : (
    <p role="status">Đang tải kết quả…</p>
  );
}
