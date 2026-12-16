import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { useRemote } from '../../shared/api/useRemote.js';
import { Button } from './StudyControls.jsx';
import { FlashCardSession } from './runner/FlashCardSession.jsx';
import { SessionResult } from './runner/SessionResult.jsx';
import { SessionSetup } from './runner/SessionSetup.jsx';
import { StudyQuestion } from './runner/StudyQuestion.jsx';
import { useStudyAudio } from './runner/useStudyAudio.jsx';
import { openSessions } from './runner/sessionNavigation.ts';
import { useStudySession } from './runner/useStudySession.ts';

function usePracticeIntent(activity, history) {
  const { matching, activeRetry, activeVideoTest, hasStarted } = openSessions(
    activity,
    history
  );
  const [selectedIntent, setIntent] = useState(matching[0]?.intent ?? 'Study');
  const intent = activeVideoTest ? 'Test' : selectedIntent;
  const active = matching.find(entry => entry.intent === intent);
  return {
    active,
    activeRetry,
    activeVideoTest,
    hasStarted,
    intent,
    setIntent,
  };
}

export function Runner({
  activity,
  ctx,
  back,
  onPlay,
  onComplete,
  onTestState,
  flashCards,
  onSessionHeadingChange,
}) {
  const { data, patch, notify, refresh, openDictionary } = ctx;
  const selection = usePracticeIntent(activity, data.sessions || []);
  const { active, activeRetry, intent } = selection;
  const practice = useStudySession({
    activity,
    intent,
    accountId: data.id,
    notify,
    refresh,
    onTestState,
    onComplete,
  });
  const { session, item, error, begin } = practice;
  const startedFlash = useRef(false);
  const completedDetail = useRemote(
    session?.status === 'Completed' ? '/demo/history/' + session.id : null,
    data.id
  );
  const preview =
    active?.items[active.index] ??
    activity.preview?.sample ??
    activity.items[0];
  const itemCount = activity.preview?.count ?? activity.items.length;
  const displayedSession =
    session ?? active ?? (activity.resumeOnly ? activeRetry : null);
  const sessionTitle = displayedSession?.title;
  const sessionItemCount = displayedSession?.items.length;
  const title = sessionTitle ?? activity.title;

  const audio = useStudyAudio({
    activity,
    sample: item ?? preview,
    data,
    onPlay,
  });
  useLayoutEffect(() => {
    onSessionHeadingChange?.(
      sessionTitle
        ? {
            activityId: activity.id,
            mode: activity.mode,
            title: sessionTitle,
            itemCount: sessionItemCount,
          }
        : null
    );
  }, [
    onSessionHeadingChange,
    activity.id,
    activity.mode,
    sessionTitle,
    sessionItemCount,
  ]);

  useEffect(() => {
    if (
      !flashCards ||
      startedFlash.current ||
      (!activity.items.length && !active)
    )
      return;
    startedFlash.current = true;
    begin();
  }, [flashCards, activity.items.length, active]);

  function saveWord() {
    patch(previous => ({ saved: [...new Set([...previous.saved, item.word])] }))
      .then(() => notify('Đã lưu từ'))
      .catch(() => {});
  }

  const errorView = error && (
    <p
      role="alert"
      className="study-error"
    >
      {error}
    </p>
  );

  if (flashCards)
    return (
      <FlashCardSession
        {...{
          activity,
          data,
          notify,
          back,
          flashCards,
          practice,
          active,
          completedDetail,
          saveWord,
          errorView,
        }}
      />
    );
  if (!itemCount && !active && !activeRetry && !session)
    return (
      <p className="study-empty">
        Chưa có học liệu phù hợp. Hãy chọn bài khác.
      </p>
    );

  if (!session)
    return (
      <SessionSetup
        {...{
          activity,
          back,
          selection,
          practice,
          audio,
          title,
          errorView,
        }}
        accountId={data.id}
        itemCount={sessionItemCount ?? itemCount}
      />
    );
  if (session.status === 'Abandoned')
    return (
      <section className="study-card">
        <p>Phiên đã dừng.</p>
        <Button onClick={practice.reset}>Về thiết lập</Button>
      </section>
    );

  if (session.status === 'Completed')
    return (
      <SessionResult
        {...{ activity, back, practice, completedDetail, errorView }}
        accountId={data.id}
      />
    );

  return (
    <StudyQuestion
      {...{ activity, openDictionary, practice, audio, saveWord, errorView }}
      saved={item.word && data.saved.includes(item.word)}
      reviewDue={data.srs?.[item.word]?.due}
    />
  );
}
