import { useEffect, useRef, useState } from 'react';
import { start, writeSession } from '../store.js';

export function usePracticeIntent(activity, history) {
  const videoTest = activity.module === 'Video';
  const sameActivity = entry =>
    entry.activityId === activity.id && entry.mode === activity.mode;
  const activeRetry = history.find(
    entry =>
      entry.isRetry &&
      entry.activityId.startsWith(activity.id + ':retry:') &&
      entry.mode === activity.mode &&
      entry.status === 'InProgress'
  );
  const [selectedIntent, setIntent] = useState(
    () =>
      history.find(
        entry => sameActivity(entry) && entry.status === 'InProgress'
      )?.intent ?? 'Study'
  );
  const activeVideoTest =
    videoTest &&
    history.some(
      entry =>
        sameActivity(entry) &&
        entry.status === 'InProgress' &&
        entry.intent === 'Test'
    );
  const intent = activeVideoTest ? 'Test' : selectedIntent;
  const active = history.find(
    x => sameActivity(x) && x.intent === intent && x.status === 'InProgress'
  );

  return { active, activeRetry, activeVideoTest, intent, setIntent };
}

export function useStudySession({
  activity,
  intent,
  ctx,
  onTestState,
  onComplete,
}) {
  const { data, notify, refresh } = ctx;
  const [session, setSession] = useState(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [answer, setAnswer] = useState('');
  const [restart, setRestart] = useState(null);
  const pending = useRef(false);
  const sessionRef = useRef(null);
  const draftWrite = useRef(Promise.resolve());

  const item = session?.items[session.index];
  const graded = item && session.answers[item.id];
  const draftKey =
    item && 'estudy:study-draft:' + data.id + ':' + session.id + ':' + item.id;
  useEffect(() => {
    if (!item) return;
    setAnswer(
      sessionStorage.getItem(draftKey) ?? session.drafts[item.id] ?? ''
    );
  }, [draftKey]);

  // Draft and action writes share a revision. Finish queued drafts before sending the action.
  async function request(act) {
    if (pending.current) return null;
    pending.current = true;
    setBusy(true);
    setError('');
    try {
      await draftWrite.current;
      return await act();
    } catch (e) {
      setError(e.message);
      if (e.code === 'academic.session_changed') {
        show(null);
        await refresh().catch(() => {});
      }
      return null;
    } finally {
      pending.current = false;
      setBusy(false);
    }
  }

  function show(current) {
    sessionRef.current = current;
    setSession(current);
    if (current)
      onTestState?.(
        current.intent === 'Test' && current.status === 'InProgress'
      );
  }

  function write(current, action, payload) {
    return writeSession(data.id, current, action, payload);
  }

  function begin(resume = true, retrySessionId) {
    return request(async () => {
      const openingTest = intent === 'Test' && !retrySessionId;
      if (openingTest) onTestState?.(true);
      let session;
      try {
        session = await start(
          data.id,
          activity,
          intent,
          resume,
          retrySessionId
        );
        if (session.pausedAt)
          session = (await write(session, 'resume')).session;
        show(session);
        await refresh();
      } catch (error) {
        if (openingTest && !session) onTestState?.(false);
        throw error;
      }
    });
  }

  function resumeRetry(session) {
    request(async () => {
      if (session.pausedAt) session = (await write(session, 'resume')).session;
      show(session);
      await refresh();
    });
  }

  function restartSession() {
    if (!restart) return;
    return request(async () => {
      await write(restart, 'abandon');
      setRestart(null);
      try {
        show(await start(data.id, activity, restart.intent, false));
      } finally {
        await refresh().catch(() => {});
      }
    });
  }

  function command(action, payload = {}) {
    return request(async () => {
      const out = await write(sessionRef.current, action, payload);
      show(out.session);
      if (action === 'answer' || action === 'answer-next') {
        sessionStorage.removeItem(draftKey);
        if (item.type === 'rating') {
          await refresh();
          if (out.xpGranted)
            notify('Ôn từ đến hạn · +' + out.xpGranted + ' XP');
        }
      }
      if (out.session.status === 'Completed') {
        await refresh();
        notify(
          out.xpGranted
            ? 'Hoàn thành · +' + out.xpGranted + ' XP'
            : 'Đã lưu kết quả'
        );
        onComplete?.(out.session);
      }
      return out;
    });
  }

  function draft(value) {
    setAnswer(value);
    sessionStorage.setItem(draftKey, value);
  }

  function saveDraft() {
    if (
      !item ||
      graded ||
      pending.current ||
      answer === (session.drafts[item.id] ?? '') ||
      session.pausedAt
    )
      return;
    draftWrite.current = draftWrite.current
      .then(async () => {
        const out = await write(sessionRef.current, 'draft', {
          itemId: item.id,
          value: answer,
        });
        show(out.session);
      })
      .catch(e => setError(e.message));
  }

  function pause() {
    return request(async () => {
      await write(
        sessionRef.current,
        'pause',
        graded ? {} : { itemId: item.id, value: answer }
      );
      await refresh();
      show(null);
      return true;
    });
  }

  function cancelTest(session) {
    request(async () => {
      await write(session, 'abandon');
      show(null);
      onTestState?.(false);
      await refresh();
    });
  }

  function next() {
    if (graded) return advance(session);
  }

  function advance(session) {
    const missing = session.items.findIndex(
      (i, n) => n > session.index && !session.answers[i.id]
    );
    const other = session.items.findIndex(
      (i, n) => n !== session.index && !session.answers[i.id]
    );
    return missing >= 0 || other >= 0
      ? command('move', { index: missing >= 0 ? missing : other })
      : command('finish');
  }

  function confirmRestart(current) {
    if (current) setError('');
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
    reset: () => show(null),
    restart,
    confirmRestart,
    restartSession,
    command,
    draft,
    saveDraft,
    next,
    advance,
  };
}
