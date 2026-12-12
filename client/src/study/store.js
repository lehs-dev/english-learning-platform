import { academic } from '../academic';

export function start(
  accountId,
  activity,
  intent,
  resume = true,
  retrySessionId
) {
  return academic(
    '/demo/sessions',
    {
      activityId: activity.id,
      mode: activity.mode,
      intent,
      resume,
      retrySessionId,
      wordIds:
        activity.module === 'Vocabulary' &&
        !activity.id.startsWith('tu-vung/giao-trinh-')
          ? activity.items.map(item => item.id)
          : undefined,
    },
    accountId
  );
}

export function update(accountId, id, action, body = {}) {
  return academic('/demo/sessions/' + id, { action, ...body }, accountId);
}

// Reuse the same request key if the server accepted a write but its response was lost.
export async function writeSession(accountId, session, action, payload = {}) {
  const input = { ...payload, expectedRevision: session.revision };
  const key = JSON.stringify([session.id, action, input]);
  const storageKey = 'estudy:study-request:' + accountId + ':' + session.id;
  const saved = JSON.parse(sessionStorage.getItem(storageKey) || 'null');
  const requestKey =
    saved?.key === key ? saved.requestKey : crypto.randomUUID();
  sessionStorage.setItem(storageKey, JSON.stringify({ key, requestKey }));
  const result = await update(accountId, session.id, action, {
    ...input,
    requestKey,
  });
  sessionStorage.removeItem(storageKey);
  return result;
}
