import assert from 'node:assert/strict';
import test from 'node:test';
import { loadTypeScript } from './loadTypeScript.mjs';

const { spelling } = await loadTypeScript(
  new URL('../src/shared/formatting/spelling.ts', import.meta.url)
);

test('Live writing needs a visible sample and accepts partial words', () => {
  assert.equal(spelling('writing', null), undefined);
  assert.equal(spelling('x'.repeat(201), 'x'), undefined);
  assert.equal(spelling('🖋', 'pen'), undefined);
  assert.equal(spelling('TRA', 'train').range, undefined);
  assert.equal(spelling("I'm fine.", 'I’m fine').complete, true);
  assert.equal(spelling('trax', 'train').marks[3], 'slip');
  assert.equal(spelling('train', 'train').complete, true);
});

test('Revisions select the first difference, without marking the rest of a sentence wrong', () => {
  const sample = 'I am a student.';
  for (const [value, range] of [
    ['I am a studxnt.', [11, 12]],
    ['I am a studnt.', [11, 11]],
    ['I am a studxent.', [11, 12]],
    ['I am a stud.', [11, 11]],
    ['I am a.', [6, 6]],
    ['I am.', [4, 4]],
    ['I xm a stxdent.', [2, 3]],
  ])
    assert.deepEqual(spelling(value, sample, true).range, range, value);
  assert.equal(spelling('studnt', 'student').marks[4], 'gap');
  assert.equal(spelling('studxent', 'student').marks[5], 'match');
  assert.equal(spelling('studxnt', 'student').marks[5], 'match');
});
