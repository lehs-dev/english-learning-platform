import assert from 'node:assert/strict';
import { test } from 'node:test';
import { savedVideoLinks } from '../src/features/learner/preferences.js';

test('keeps usable saved video links from older local preferences', () => {
  const first = 'https://youtu.be/demo-first';
  const second = 'https://www.youtube.com/watch?v=demo-second';
  assert.deepEqual(
    savedVideoLinks(JSON.stringify([first, null, {}, '', '  ', second])),
    [first, second]
  );
});

test('an old preference with the wrong shape yields an empty list', () => {
  for (const raw of ['{', '{}', '"https://youtu.be/demo"', 'null', null]) {
    assert.deepEqual(savedVideoLinks(raw), []);
  }
});
