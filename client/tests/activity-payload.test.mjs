import assert from 'node:assert/strict';
import { test } from 'node:test';
import { loadTypeScript } from './loadTypeScript.mjs';

const { readActivityPayload } = await loadTypeScript(
  new URL(
    '../src/features/courses/session/readActivityPayload.ts',
    import.meta.url
  )
);

test('reads the instruction payload used by session projection', () => {
  const payload = readActivityPayload({
    text: 'Read the lesson.',
    hasVideo: true,
  });
  assert.equal(payload.text, 'Read the lesson.');
  assert.equal(payload.hasVideo, true);
  assert.equal(payload.options, null);
});

test('reads public quiz data without carrying extra JSON fields into the renderer', () => {
  const payload = readActivityPayload({
    prompt: 'Choose an answer.',
    questions: [
      {
        id: 'question-1',
        prompt: 'A question',
        options: [{ id: 'a', text: 'An option' }],
        passage: 'A passage',
        hasAudio: true,
        internalNote: 'not part of the public projection',
      },
    ],
  });
  assert.deepEqual(payload.questions, [
    {
      id: 'question-1',
      prompt: 'A question',
      options: [{ id: 'a', text: 'An option' }],
      passage: 'A passage',
      hasAudio: true,
    },
  ]);
});

test('rejects malformed JSON shapes before components consume them', () => {
  for (const invalid of [
    null,
    [],
    'text',
    1,
    { text: {} },
    { prompt: [] },
    { options: {} },
    { options: [{ id: 'a', text: 1 }] },
    { questions: [{ id: 'q', prompt: 'Question', options: null }] },
    { questions: [{ id: 'q', prompt: 'Question', options: [], passage: 1 }] },
    {
      questions: [
        { id: 'q', prompt: 'Question', options: [], hasAudio: 'true' },
      ],
    },
  ])
    assert.equal(readActivityPayload(invalid), null);
});

test('accepts empty and nullable optional fields from JSON projections', () => {
  const payload = readActivityPayload({
    prompt: null,
    options: [],
    questions: [],
  });
  assert.equal(payload.prompt, null);
  assert.deepEqual(payload.options, []);
  assert.deepEqual(payload.questions, []);
});
