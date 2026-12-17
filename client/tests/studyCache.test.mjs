import assert from 'node:assert/strict';
import test from 'node:test';
import { createStudyCache } from '../src/features/learner/studyCache.js';
import { vocabularyPagePath } from '../src/features/self-study/vocabulary/vocabularyRoutes.js';

test('flashcards reuse the unfiltered bank page without mixing search results', () => {
  const page = { page: 3, bank: 'cot-loi', topic: 'my home' };
  assert.equal(
    vocabularyPagePath({ ...page, query: '', level: '' }),
    vocabularyPagePath(page)
  );
  assert.equal(
    vocabularyPagePath(page),
    '/demo/vocabulary?page=3&bank=cot-loi&topic=my+home'
  );
  assert.equal(
    vocabularyPagePath({ ...page, level: 'A1', query: 'a&b' }),
    '/demo/vocabulary?page=3&bank=cot-loi&level=A1&topic=my+home&q=a%26b'
  );
});

test('a navigation shares the pending preview and subsequent visits read synchronously', async () => {
  let reads = 0;
  const cache = createStudyCache(async path => ({ path, version: ++reads }));
  const preview = cache.load('/typing');
  assert.equal(cache.peek('/typing'), undefined);
  assert.equal(cache.load('/typing'), preview);
  const data = await preview;
  assert.equal(cache.peek('/typing'), data);
  assert.equal(await cache.load('/typing'), data);
  assert.equal(reads, 1);
  assert.equal(cache.peek('/grammar'), undefined);
});

test('learners never share values and invalidation detaches a slow response', async () => {
  const requests = [];
  const first = createStudyCache(
    () => new Promise(resolve => requests.push(resolve))
  );
  const second = createStudyCache(async () => 'other');
  const old = first.load('/words');
  first.clear();
  const fresh = first.load('/words');
  requests[1]('new');
  await fresh;
  requests[0]('old');
  await old;
  assert.equal(first.peek('/words'), 'new');
  assert.equal(second.peek('/words'), undefined);
  assert.equal(await second.load('/words'), 'other');
  assert.equal(first.peek('/words'), 'new');
});

test('retry works after a failed preview and stale failures cannot evict newer data', async () => {
  let rejectOld;
  let reads = 0;
  const cache = createStudyCache(async () => {
    if (++reads === 1) throw new Error('offline');
    if (reads === 2)
      return new Promise((_, reject) => {
        rejectOld = reject;
      });
    return 'latest';
  });
  await assert.rejects(cache.load('/reading'), /offline/);
  const pending = cache.load('/reading');
  cache.clear();
  await cache.load('/reading');
  rejectOld(new Error('timeout'));
  await assert.rejects(pending, /timeout/);
  assert.equal(cache.peek('/reading'), 'latest');
});

test('expired data is fetched again and page cache is bounded', async () => {
  let reads = 0;
  const expired = createStudyCache(async () => ++reads, 0);
  await expired.load('/pages');
  assert.equal(expired.peek('/pages'), undefined);
  assert.equal(await expired.load('/pages'), 2);
  const pages = createStudyCache(async path => path);
  for (let page = 0; page < 25; page++) await pages.load('/' + page);
  assert.equal(pages.peek('/0'), undefined);
  assert.equal(pages.peek('/24'), '/24');
});
