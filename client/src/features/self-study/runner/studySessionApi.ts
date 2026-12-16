import { api } from '../../../shared/api/client.ts';
import type { components } from '../../../shared/api/generated/schema.d.ts';

export type StudySession = components['schemas']['StudySessionResponse'];
type Update = components['schemas']['UpdateStudySessionRequest'];
type SessionUpdate = components['schemas']['StudySessionUpdateResponse'];
type Start = components['schemas']['StartStudySessionRequest'];

export type PracticeActivity = {
  id: string;
  module: string;
  mode: string;
  items: { id: string }[];
};

export function startSession(
  accountId: string,
  activity: PracticeActivity,
  intent: string,
  resume = true,
  retrySessionId?: string
) {
  const personalVocabulary =
    activity.module === 'Vocabulary' &&
    !activity.id.startsWith('tu-vung/giao-trinh-');
  const request = {
    activityId: activity.id,
    mode: activity.mode,
    intent,
    resume,
    retrySessionId,
    wordIds: personalVocabulary
      ? activity.items.map(item => item.id)
      : undefined,
  } satisfies Pick<Start, 'activityId' | 'mode' | 'intent' | 'resume'> &
    Partial<Pick<Start, 'retrySessionId' | 'wordIds'>>;
  return api<StudySession>('/demo/sessions', request, undefined, accountId);
}

export type SessionCommand =
  | { action: 'resume' | 'abandon' | 'finish' }
  | { action: 'pause'; itemId?: string; value?: string }
  | { action: 'draft'; itemId: string; value: string }
  | { action: 'hint'; itemId: string }
  | { action: 'move'; index: number }
  | {
      action: 'answer' | 'answer-next';
      itemId: string;
      value: string;
      skip?: boolean;
    };

// A lost response can be retried only with the same account, payload and revision.
export async function writeSession(
  accountId: string,
  session: StudySession,
  { action, ...payload }: SessionCommand
) {
  const input = { ...payload, expectedRevision: session.revision };
  const key = JSON.stringify([session.id, action, input]);
  const storageKey = 'estudy:study-request:' + accountId + ':' + session.id;
  const saved = JSON.parse(sessionStorage.getItem(storageKey) || 'null');
  const requestKey =
    saved?.key === key ? saved.requestKey : crypto.randomUUID();
  sessionStorage.setItem(storageKey, JSON.stringify({ key, requestKey }));
  const request = { action, ...input, requestKey } satisfies Partial<Update>;
  const result = await api<SessionUpdate>(
    '/demo/sessions/' + session.id,
    request,
    undefined,
    accountId
  );
  sessionStorage.removeItem(storageKey);
  return result;
}
