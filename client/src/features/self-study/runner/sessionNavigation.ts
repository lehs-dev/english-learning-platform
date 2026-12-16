import type { PracticeActivity, StudySession } from './studySessionApi.ts';

export function openSessions(
  activity: PracticeActivity,
  history: StudySession[]
) {
  const inProgress = history.filter(entry => entry.status === 'InProgress');
  const sameActivity = inProgress.filter(
    entry => entry.activityId === activity.id
  );
  const matching = sameActivity.filter(entry => entry.mode === activity.mode);
  const activeRetry = inProgress.find(
    entry =>
      entry.isRetry &&
      entry.activityId.startsWith(activity.id + ':retry:') &&
      entry.mode === activity.mode
  );
  return {
    matching,
    activeRetry,
    hasStarted: sameActivity.length > 0,
    activeVideoTest:
      activity.module === 'Video' &&
      matching.some(entry => entry.intent === 'Test'),
  };
}

// Continue after the current question, then wrap to skipped positions.
// A deferred flashcard must never select itself.
export function nextUnansweredIndex({ index, items, answers }: StudySession) {
  const current = Number(index);
  for (let offset = 1; offset < items.length; offset++) {
    const candidate = (current + offset) % items.length;
    if (!answers[items[candidate].id]) return candidate;
  }
  return undefined;
}
