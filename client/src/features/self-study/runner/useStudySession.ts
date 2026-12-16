import { useEffect, useState } from 'react';
import { useSessionWrites } from './useSessionWrites.ts';
import { nextUnansweredIndex } from './sessionNavigation.ts';
import {
  startSession,
  writeSession,
  type PracticeActivity,
  type SessionCommand,
  type StudySession,
} from './studySessionApi.ts';

type SessionOptions = {
  activity: PracticeActivity;
  intent: string;
  accountId: string;
  refresh: () => Promise<unknown>;
  notify: (message: string) => void;
  onTestState?: (active: boolean) => void;
  onComplete?: (session: StudySession) => void;
};

export function useStudySession({
  activity,
  intent,
  accountId,
  refresh,
  notify,
  onTestState,
  onComplete,
}: SessionOptions) {
  const {
    session,
    error,
    busy,
    applySession,
    runAction,
    enqueueDraft,
    clearError,
  } = useSessionWrites(accountId, refresh, onTestState);
  const [answer, setAnswer] = useState('');
  const [restart, setRestart] = useState<StudySession | null>(null);
  const item = session?.items[Number(session.index)];
  const graded = item && session?.answers[item.id];
  const draftKey =
    item &&
    session &&
    `estudy:study-draft:${accountId}:${session.id}:${item.id}`;
  useEffect(() => {
    if (!item || !session || !draftKey) return;
    setAnswer(
      sessionStorage.getItem(draftKey) ?? session.drafts[item.id] ?? ''
    );
  }, [draftKey]);

  async function activate(current: StudySession) {
    const active = current.pausedAt
      ? (await writeSession(accountId, current, { action: 'resume' })).session
      : current;
    applySession(active);
    await refresh();
  }

  function begin(resume = true, retrySessionId?: string) {
    return runAction(async () => {
      const openingTest = intent === 'Test' && !retrySessionId;
      if (openingTest) onTestState?.(true);
      let opened: StudySession;
      try {
        opened = await startSession(
          accountId,
          activity,
          intent,
          resume,
          retrySessionId
        );
      } catch (failure) {
        if (openingTest) onTestState?.(false);
        throw failure;
      }
      await activate(opened);
    });
  }

  function resumeRetry(previous: StudySession) {
    return runAction(() => activate(previous));
  }

  function restartSession() {
    if (!restart) return;
    return runAction(async () => {
      await writeSession(accountId, restart, { action: 'abandon' });
      setRestart(null);
      try {
        applySession(
          await startSession(accountId, activity, restart.intent, false)
        );
      } finally {
        await refresh().catch(() => {});
      }
    });
  }

  function updateSession(change: SessionCommand) {
    return runAction(async current => {
      if (!current) return null;
      const { session: updated, xpGranted } = await writeSession(
        accountId,
        current,
        change
      );
      applySession(updated);
      if (change.action === 'answer' || change.action === 'answer-next') {
        if (draftKey) sessionStorage.removeItem(draftKey);
        if (item?.type === 'rating') {
          await refresh();
          if (xpGranted) notify('Ôn từ đến hạn · +' + xpGranted + ' XP');
        }
      }
      if (updated.status === 'Completed') {
        await refresh();
        notify(
          xpGranted ? 'Hoàn thành · +' + xpGranted + ' XP' : 'Đã lưu kết quả'
        );
        onComplete?.(updated);
      }
      return updated;
    });
  }

  function draft(value: string) {
    if (!draftKey) return;
    setAnswer(value);
    sessionStorage.setItem(draftKey, value);
  }

  function saveDraft() {
    if (
      !session ||
      !item ||
      graded ||
      answer === (session.drafts[item.id] ?? '') ||
      session.pausedAt
    )
      return;
    enqueueDraft(item.id, answer);
  }

  function pause() {
    return runAction(async current => {
      if (!current || !item) return false;
      await writeSession(
        accountId,
        current,
        graded
          ? { action: 'pause' }
          : { action: 'pause', itemId: item.id, value: answer }
      );
      await refresh();
      applySession(null);
      return true;
    });
  }

  function cancelTest(current: StudySession) {
    return runAction(async () => {
      await writeSession(accountId, current, { action: 'abandon' });
      applySession(null);
      onTestState?.(false);
      await refresh();
    });
  }

  function moveTo(index: number) {
    return updateSession({ action: 'move', index });
  }

  function advance(current: StudySession) {
    const index = nextUnansweredIndex(current);
    return index === undefined
      ? updateSession({ action: 'finish' })
      : moveTo(index);
  }

  function submit(value: string, skip = false) {
    if (!item || graded || busy) return;
    return updateSession({
      action: session?.intent === 'Test' ? 'answer-next' : 'answer',
      itemId: item.id,
      value,
      skip,
    });
  }

  async function markFlash(value: string) {
    if (!item || graded || busy) return;
    const updated = await updateSession({
      action: 'answer',
      itemId: item.id,
      value,
    });
    if (updated?.status === 'InProgress') await advance(updated);
  }

  async function revealHint() {
    if (!item) return false;
    const updated = await updateSession({ action: 'hint', itemId: item.id });
    return Boolean(updated?.hints[item.id]);
  }

  function confirmRestart(current: StudySession | null) {
    if (current) clearError();
    setRestart(current);
  }

  return {
    session,
    item,
    graded,
    answer,
    busy,
    error,
    begin,
    resumeRetry,
    pause,
    cancelTest,
    reset: () => applySession(null),
    restart,
    confirmRestart,
    restartSession,
    draft,
    saveDraft,
    submit,
    revealHint,
    moveTo,
    markFlash,
    next: () => {
      if (session && graded) return advance(session);
    },
  };
}
