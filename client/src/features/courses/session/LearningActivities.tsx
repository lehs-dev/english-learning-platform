import { useState } from 'react';
import type {
  AnswerResult,
  Session,
  SessionActivity,
} from '../../../shared/api/courseContracts.ts';
import { ConfirmAction } from '../../../shared/ui/ConfirmAction.jsx';
import type { ActivityAnswer, ActivityView } from './ActivityRenderer.tsx';
import { ActivityRenderer, QuizAttemptHistory } from './ActivityRenderer.tsx';
import type { ActivityPayload } from './readActivityPayload.ts';
import { readActivityPayload } from './readActivityPayload.ts';
import { SessionVideo } from './SessionVideo.tsx';

function viewOf(
  activity: SessionActivity,
  payload: ActivityPayload | null
): ActivityView {
  const type =
    activity.type === 'Instruction'
      ? 'instruction'
      : activity.schemaVersion.split('/')[0];
  return {
    id: activity.blockId ?? 'legacy',
    position: Number(activity.position),
    type,
    schemaVersion: activity.schemaVersion,
    exerciseId: activity.exerciseId,
    evaluatorVersion: activity.evaluatorVersion,
    text: activity.type === 'Instruction' ? payload?.text : payload?.prompt,
    options: payload?.options,
    questions: payload?.questions,
    blankCount: payload?.prompt?.match(/___/g)?.length,
    maxPoints: Number(activity.maxPoints),
    required: activity.required,
    error: payload ? null : 'Dữ liệu hoạt động không đúng định dạng.',
  };
}
export function LearningActivities({
  session,
  busy,
  onSubmit,
  onAcknowledge,
  onAssistance,
  accountId,
}: {
  session: Session;
  busy: boolean;
  accountId?: string;
  onSubmit: (
    exerciseId: string,
    answer: ActivityAnswer
  ) => Promise<AnswerResult>;
  onAcknowledge: (blockId: string) => void;
  onAssistance: (action: 'hint' | 'reveal', exerciseId: string) => void;
}) {
  const [revealExerciseId, setRevealExerciseId] = useState<string | null>(null);
  const activities =
    session.activities ??
    (session.currentActivity ? [session.currentActivity] : []);
  return (
    <div className="learning-activities">
      {activities.map(activity => {
        const payload = readActivityPayload(activity.payload);
        const attempt = session.latestAttempts?.find(
          item => item.exerciseId === activity.exerciseId
        );
        const isQuiz = activity.schemaVersion === 'quiz/1';
        const finalized = session.mode === 'Test' && attempt !== undefined;
        const blockId =
          activity.type === 'Instruction' && activity.required
            ? activity.blockId
            : null;
        const exerciseId = activity.exerciseId;
        const quizHistory = session.quizAttempts?.filter(
          row =>
            row.exerciseId === exerciseId &&
            (session.isCourseLesson ||
              row.submissionId !== attempt?.submissionId)
        );
        const revealed = activity.revealedAnswer;
        return (
          <section
            key={activity.blockId ?? 'legacy'}
            aria-label={`Hoạt động ${activity.position}`}
          >
            <p className="muted">
              Hoạt động {activity.position}/
              {session.activityCount ?? activities.length}
            </p>
            <ActivityRenderer
              activity={viewOf(activity, payload)}
              repeatableQuiz={isQuiz && session.isCourseLesson}
              draftKey={
                accountId && exerciseId && !finalized
                  ? `estudy:course-draft:${accountId}:${session.id}:${exerciseId}`
                  : undefined
              }
              locked={finalized}
              scoreCapped={!!revealed}
              onSubmit={busy ? undefined : onSubmit}
              previousResult={attempt?.quizReview ? attempt : undefined}
              questionAudioUrl={questionId =>
                `/api/v1/sessions/${session.id}/quiz/${activity.blockId}/${encodeURIComponent(questionId)}/audio`
              }
            />
            {activity.type === 'Instruction' &&
              activity.blockId &&
              payload?.hasVideo && (
                <SessionVideo
                  key={session.id + ':' + activity.blockId}
                  sessionId={session.id}
                  blockId={activity.blockId}
                />
              )}
            {blockId &&
              (activity.acknowledgedAt ? (
                <p role="status">Đã xác nhận hướng dẫn</p>
              ) : (
                <button
                  type="button"
                  disabled={busy}
                  onClick={() => onAcknowledge(blockId)}
                >
                  Xác nhận đã đọc
                </button>
              ))}
            {attempt && !isQuiz && (
              <p className="muted">
                Lần trả lời {attempt.attemptNumber}:{' '}
                {attempt.correct === null
                  ? 'Đã ghi nhận'
                  : attempt.correct
                    ? 'Chính xác'
                    : 'Chưa chính xác'}
              </p>
            )}
            {quizHistory?.length ? (
              <QuizAttemptHistory attempts={quizHistory} />
            ) : null}
            {exerciseId && (activity.canRequestHint || activity.canReveal) && (
              <div className="actions">
                {activity.canRequestHint && (
                  <button
                    type="button"
                    className="secondary"
                    disabled={busy}
                    onClick={() => onAssistance('hint', exerciseId)}
                  >
                    Gợi ý
                  </button>
                )}
                {activity.canReveal && (
                  <button
                    type="button"
                    className="secondary"
                    disabled={busy}
                    onClick={() => setRevealExerciseId(exerciseId)}
                  >
                    Xem đáp án
                  </button>
                )}
              </div>
            )}
            {activity.hint && (
              <p
                className="breakable"
                role="status"
              >
                <strong>Gợi ý:</strong> {activity.hint.join(' ')}
              </p>
            )}
            {revealed && (
              <div role="status">
                <strong>Đáp án:</strong>
                <ol>
                  {revealed.map((answer, index) => (
                    <li
                      key={index}
                      className="breakable"
                    >
                      {answer}
                    </li>
                  ))}
                </ol>
                <p>Hoạt động này được tính 0 điểm.</p>
              </div>
            )}
          </section>
        );
      })}
      {revealExerciseId && (
        <ConfirmAction
          title="Xem đáp án"
          message="Hoạt động này sẽ được tính 0 điểm sau khi xem đáp án."
          confirmLabel="Hiện đáp án"
          busy={busy}
          close={() => setRevealExerciseId(null)}
          onConfirm={() => {
            onAssistance('reveal', revealExerciseId);
            setRevealExerciseId(null);
          }}
        />
      )}
    </div>
  );
}
