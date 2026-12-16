import { useRef, useState } from 'react';
import { ApiError } from '../../../shared/api/client.ts';
import { writeSession, type StudySession } from './studySessionApi.ts';

// Drafts and actions must share one revision sequence for the lifetime of the runner.
export function useSessionWrites(
  accountId: string,
  refresh: () => Promise<unknown>,
  onTestState?: (active: boolean) => void
) {
  const [session, setSession] = useState<StudySession | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const actionPending = useRef(false);
  const latestSession = useRef<StudySession | null>(null);
  const draftQueue = useRef(Promise.resolve());

  function applySession(current: StudySession | null) {
    latestSession.current = current;
    setSession(current);
    if (current)
      onTestState?.(
        current.intent === 'Test' && current.status === 'InProgress'
      );
  }

  // Read the latest revision only after the outstanding draft writes finish.
  async function runAction<T>(
    operation: (current: StudySession | null) => Promise<T>
  ) {
    if (actionPending.current) return null;
    actionPending.current = true;
    setBusy(true);
    setError('');
    try {
      await draftQueue.current;
      return await operation(latestSession.current);
    } catch (failure) {
      setError(failure instanceof Error ? failure.message : String(failure));
      if (
        failure instanceof ApiError &&
        failure.code === 'academic.session_changed'
      ) {
        applySession(null);
        await refresh().catch(() => {});
      }
      return null;
    } finally {
      actionPending.current = false;
      setBusy(false);
    }
  }

  function enqueueDraft(itemId: string, value: string) {
    if (actionPending.current) return;
    draftQueue.current = draftQueue.current
      .then(async () => {
        const current = latestSession.current;
        if (!current) return;
        const result = await writeSession(accountId, current, {
          action: 'draft',
          itemId,
          value,
        });
        applySession(result.session);
      })
      .catch(failure => setError(failure.message));
  }

  return {
    session,
    error,
    busy,
    applySession,
    runAction,
    enqueueDraft,
    clearError: () => setError(''),
  };
}
