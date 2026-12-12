import { academic } from '../academic';

export function start(accountId, activity, intent, resume = true, retrySessionId) {
  return academic(
    '/demo/sessions',
    {
      activityId: activity.id,
      mode: activity.mode,
      intent,
      resume,
      retrySessionId,
      wordIds:
        activity.module === 'Vocabulary' && !activity.id.startsWith('tu-vung/giao-trinh-')
          ? activity.items.map(item => item.id)
          : undefined,
  },
    accountId
  );
}

export function update(accountId, id, action, body = {}) {
  return academic('/demo/sessions/' + id, { action, ...body }, accountId);
}
