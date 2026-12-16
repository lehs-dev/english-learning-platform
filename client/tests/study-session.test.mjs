import assert from 'node:assert/strict';
import { test } from 'node:test';
import { loadTypeScript } from './loadTypeScript.mjs';

const { openSessions, nextUnansweredIndex } = await loadTypeScript(
  new URL(
    '../src/features/self-study/runner/sessionNavigation.ts',
    import.meta.url
  )
);
const { startSession, writeSession } = await loadTypeScript(
  new URL(
    '../src/features/self-study/runner/studySessionApi.ts',
    import.meta.url
  )
);

test('matches the current practice mode and its retries without losing other open modes', () => {
  const activity = { id: 'video/1', mode: 'quiz', module: 'Video' };
  const active = {
    activityId: activity.id,
    status: 'InProgress',
    intent: 'Study',
    mode: 'quiz',
  };
  const testSession = { ...active, intent: 'Test' };
  const retry = { ...active, activityId: 'video/1:retry:abc', isRetry: true };
  const anotherMode = { ...testSession, mode: 'dictation' };
  const other = [
    { ...active, status: 'Completed' },
    { ...retry, activityId: 'video/11:retry:abc' },
    { ...retry, mode: 'dictation' },
    anotherMode,
  ];
  assert.deepEqual(openSessions(activity, other), {
    matching: [],
    activeRetry: undefined,
    hasStarted: true,
    activeVideoTest: false,
  });
  const history = [...other, active, testSession, retry];
  assert.deepEqual(openSessions(activity, history), {
    matching: [active, testSession],
    activeRetry: retry,
    hasStarted: true,
    activeVideoTest: true,
  });
  assert.equal(
    openSessions({ ...activity, module: 'Grammar' }, history).activeVideoTest,
    false
  );
});

test('next unanswered question wraps to index zero and excludes the current card', () => {
  const items = [{ id: 'a' }, { id: 'b' }, { id: 'c' }];
  assert.equal(nextUnansweredIndex({ index: 1, items, answers: {} }), 2);
  assert.equal(nextUnansweredIndex({ index: 1, items, answers: { c: {} } }), 0);
  assert.equal(nextUnansweredIndex({ index: 2, items, answers: { a: {} } }), 1);
  assert.equal(
    nextUnansweredIndex({ index: 0, items, answers: { b: {}, c: {} } }),
    undefined
  );
  assert.equal(
    nextUnansweredIndex({ index: 0, items: [items[0]], answers: {} }),
    undefined
  );
});

function captureRequests(t, respond) {
  const requests = [];
  t.mock.method(globalThis, 'fetch', async (path, options) => {
    if (path === '/api/v1/auth/csrf') return Response.json({ token: 'csrf' });
    requests.push({
      path,
      account: options.headers['X-EStudy-Account'],
      body: JSON.parse(options.body),
    });
    return respond();
  });
  return requests;
}

test('only local vocabulary activities send word IDs when starting a session', async t => {
  const requests = captureRequests(t, () => Response.json({}));
  const activity = {
    id: 'tu-vung/set-1',
    mode: 'flash',
    module: 'Vocabulary',
    items: [{ id: 'first' }, { id: 'last' }],
  };
  await startSession('learner', activity, 'Study');
  await startSession(
    'learner',
    { ...activity, id: 'tu-vung/giao-trinh-1' },
    'Practice',
    false,
    'retry'
  );
  assert.deepEqual(requests, [
    {
      path: '/api/v1/demo/sessions',
      account: 'learner',
      body: {
        activityId: activity.id,
        mode: 'flash',
        intent: 'Study',
        resume: true,
        wordIds: ['first', 'last'],
      },
    },
    {
      path: '/api/v1/demo/sessions',
      account: 'learner',
      body: {
        activityId: 'tu-vung/giao-trinh-1',
        mode: 'flash',
        intent: 'Practice',
        resume: false,
        retrySessionId: 'retry',
      },
    },
  ]);
});

test('a lost write reuses its request key only for the original account, action and revision', async t => {
  const original = Object.getOwnPropertyDescriptor(
    globalThis,
    'sessionStorage'
  );
  const saved = new Map();
  Object.defineProperty(globalThis, 'sessionStorage', {
    configurable: true,
    value: {
      getItem: key => saved.get(key),
      setItem: (key, value) => saved.set(key, value),
      removeItem: key => saved.delete(key),
    },
  });
  t.after(() => {
    if (original) Object.defineProperty(globalThis, 'sessionStorage', original);
    else delete globalThis.sessionStorage;
  });
  let offline = true;
  const requests = captureRequests(t, () => {
    if (offline) throw new Error('connection lost');
    return Response.json({ changed: true });
  });
  const session = { id: 'session', revision: 'one' };
  const answer = { action: 'answer', itemId: 'a', value: 'Hello', skip: false };
  const write = () => writeSession('learner', session, answer);
  await assert.rejects(write, /connection lost/);
  const storageKey = 'estudy:study-request:learner:session';
  const { key, requestKey } = JSON.parse(saved.get(storageKey));
  assert.equal(
    key,
    JSON.stringify([
      'session',
      'answer',
      { itemId: 'a', value: 'Hello', skip: false, expectedRevision: 'one' },
    ])
  );
  await assert.rejects(
    writeSession('other', session, answer),
    /connection lost/
  );
  await assert.rejects(write, /connection lost/);
  assert.notEqual(requests[1].body.requestKey, requestKey);
  assert.equal(requests[2].body.requestKey, requestKey);
  await assert.rejects(
    writeSession('learner', session, { ...answer, action: 'answer-next' }),
    /connection lost/
  );
  assert.notEqual(requests[3].body.requestKey, requestKey);
  offline = false;
  await writeSession(
    'learner',
    { ...session, revision: 'two' },
    { ...answer, action: 'answer-next' }
  );
  assert.notEqual(requests[4].body.requestKey, requests[3].body.requestKey);
  assert.equal(requests[4].body.expectedRevision, 'two');
  assert.equal(saved.has(storageKey), false);
});
