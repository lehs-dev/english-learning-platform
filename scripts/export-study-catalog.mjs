import assert from 'node:assert/strict';
import { readFileSync, writeFileSync } from 'node:fs';
import { contentDefault as content } from '../client/src/features/self-study/data/authoredCatalog.js';
import {
  packs,
  typingLessons,
  videoLessons,
} from '../client/src/features/self-study/catalog.js';
import {
  grammarActivity,
  grammarCatalog,
  readingActivity,
  readingCatalog,
  soundActivity,
  soundInfo,
  translationActivity,
  typingActivity,
  videoActivity,
  vocabActivity,
} from '../client/src/features/self-study/activities.js';

const sharedTyping = {
  id: 'kho-chung',
  title: 'Ngân hàng câu chung',
  level: '—',
  version: 1,
  pairs: content.sentences.map(([en, vi], i) => ({
    id: 'shared-sentence-' + i,
    en,
    vi,
  })),
};
const sharedGrammar = {
  id: 'kho-cau-hoi-chung',
  title: 'Kho câu hỏi ngữ pháp chung',
  level: '—',
  rule: 'Câu hỏi mẫu để ôn nhiều chủ điểm ngữ pháp.',
  examples: [],
  errors: [],
  items: content.questions.map(([prompt, options, correct], i) => ({
    id: 'shared-q-' + i,
    type: 'choice',
    prompt,
    options,
    correct,
    explanation: 'Đáp án mẫu.',
  })),
};
const typing = [...packs, sharedTyping];
const grammar = [...grammarCatalog(content), sharedGrammar];
const sounds = content.sounds.map(soundInfo);
const reading = readingCatalog(content);
const soundId = sound =>
  'phat-am/' +
  (sound.symbol === 'iː' ? 'i-long' : encodeURIComponent(sound.symbol));
const activities = [
  ...typing.flatMap(pack =>
    typingLessons(pack).flatMap(lesson =>
      ['copy', 'listen', 'translate'].map(mode =>
        typingActivity(pack, lesson, mode)
      )
    )
  ),
  ...grammar.flatMap(topic =>
    ['choice', 'fill'].map(mode => grammarActivity(topic, mode))
  ),
  ...sounds.flatMap(sound =>
    ['imitate', 'contrast'].map(mode =>
      soundActivity(sound, soundId(sound), mode)
    )
  ),
  ...reading.flatMap(article =>
    ['read', 'comprehension', 'translate'].map(mode =>
      readingActivity(article, mode)
    )
  ),
  ...packs.map(pack =>
    translationActivity(pack.pairs, 'luyen-dich-thuat/tung-cau/' + pack.id)
  ),
  ...videoLessons.flatMap(video =>
    ['dictation', 'shadowing', 'quiz', 'translate'].map(mode =>
      videoActivity(video, mode)
    )
  ),
  ...['flash', 'meaning', 'spell', 'review'].map(mode =>
    vocabActivity(content.words, content.words, 'tu-vung', 'Từ vựng', mode)
  ),
].filter(activity => activity.items.length);
const keys = new Set(
  activities.map(activity => activity.id + ':' + activity.mode)
);
if (keys.size !== activities.length)
  throw new Error('Duplicate activity/mode.');
const counts = new Map();
for (const entry of activities) {
  const scope = entry.id + ' / ' + entry.mode;
  assert.equal(
    new Set(entry.items.map(item => item.id)).size,
    entry.items.length,
    scope
  );
  for (const item of entry.items) {
    counts.set(item.type, (counts.get(item.type) ?? 0) + 1);
    assert.ok(item.prompt?.trim(), scope);
    if (item.type === 'choice') {
      assert.ok(
        item.options.length >= 2 &&
          new Set(item.options).size === item.options.length,
        scope
      );
      assert.ok(item.options.includes(item.correct), scope);
    } else if (item.type === 'text') {
      assert.ok(
        item.accepted?.length && item.accepted.every(answer => answer.trim()),
        scope
      );
    } else assert.ok(['confirm', 'rating'].includes(item.type), scope);
    if (entry.module === 'Grammar' && entry.mode === 'fill')
      assert.ok(
        item.type === 'text' &&
          (item.prompt.match(/_{3,}/g) || []).length === 1,
        scope
      );
  }
}
assert.equal(
  new Set(content.words.map(word => word.en.toLowerCase())).size,
  content.words.length
);
assert.ok(
  content.words.every(
    word =>
      word.vi?.trim() &&
      word.example?.trim() &&
      word.trans?.trim() &&
      /^[ABC][12]$/.test(word.level)
  )
);
const entry = (id, module, data) => ({ id, module, data });
const pair = (en, vi, alternates) => ({ en, vi, alternates });
const question = (prompt, options, correct, explanation) => ({
  prompt,
  options,
  correct,
  explanation,
});
const materials = [
  ...typing.flatMap(pack =>
    typingLessons(pack).map(lesson =>
      entry('go-cau/' + pack.id + '/' + lesson.id, 'Typing', {
        title: lesson.title,
        level: pack.level,
        topic: pack.title,
        pairs: lesson.items.map(item =>
          pair(item.en, item.vi, item.alternates)
        ),
      })
    )
  ),
  ...grammar
    .filter(topic => topic.items.length)
    .map(topic =>
      entry('ngu-phap/' + topic.id, 'Grammar', {
        title: topic.title,
        level: topic.level,
        body: topic.rule,
        examples: topic.examples,
        notes: topic.errors,
        questions: topic.items.map(item =>
          question(item.prompt, item.options, item.correct, item.explanation)
        ),
      })
    ),
  ...sounds.map(sound =>
    entry(soundId(sound), 'Pronunciation', {
      title: 'Luyện âm /' + sound.symbol + '/',
      topic: sound.group,
      symbol: sound.symbol,
      body: sound.note,
      pairs: sound.targets.map((target, index) =>
        pair(target, sound.contrasts[index])
      ),
    })
  ),
  ...reading.map(article =>
    entry('luyen-dich-thuat/bai-doc/' + article.id, 'Reading', {
      title: article.title,
      level: article.level,
      topic: article.topic,
      examples: article.words,
      pairs: article.paragraphs.map(([en, vi], index) =>
        pair(en, vi, article.alternates?.[index])
      ),
      questions: article.questions.map(args => question(...args)),
    })
  ),
  ...packs.map(pack =>
    entry('luyen-dich-thuat/tung-cau/' + pack.id, 'Reading', {
      title: pack.title,
      level: pack.level,
      pairs: pack.pairs.map(item => pair(item.en, item.vi, item.alternates)),
    })
  ),
  ...videoLessons.map(video =>
    entry('video/' + video.id, 'Video', {
      title: video.title,
      level: video.level,
      topic: video.topic,
      mediaKey: video.id,
      pairs: video.cues.map(cue => pair(cue.en, cue.vi)),
    })
  ),
];
assert.equal(
  new Set(materials.map(material => material.id)).size,
  materials.length
);
assert.deepEqual(
  new Set(materials.map(material => material.id)),
  new Set(
    activities
      .filter(activity => activity.module !== 'Vocabulary')
      .map(activity => activity.id)
  )
);

const media = videoLessons.map(video => ({
  key: video.id,
  title: video.title,
  path: video.media,
  duration: video.duration,
  cues: video.cues.map(({ start, end }) => ({ start, end })),
}));
const materialPayload =
  '{\n  "materials": [\n    ' +
  materials.map(row => JSON.stringify(row)).join(',\n    ') +
  '\n  ],\n  "media": ' +
  JSON.stringify(media) +
  '\n}\n';
for (const [name, payload] of [
  [
    'catalog.json',
    JSON.stringify(
      { activities, words: content.words, plan: content.plan },
      null,
      2
    ) + '\n',
  ],
  ['study-materials.json', materialPayload],
]) {
  const path = new URL(
    '../src/EStudy.Infrastructure/SelfStudy/Catalog/Data/' + name,
    import.meta.url
  );
  if (process.argv.includes('--check')) {
    if (readFileSync(path, 'utf8') !== payload)
      throw new Error(
        'Run node scripts/export-study-catalog.mjs to update ' + name
      );
  } else {
    writeFileSync(path, payload);
  }
}
const skipped = [...grammarCatalog(content), sharedGrammar].flatMap(topic =>
  topic.items
    .filter(item => (item.prompt.match(/_{3,}/g) || []).length !== 1)
    .map(item => topic.id + '/' + item.id)
);
console.log(
  activities.length +
    ' activity/mode combinations, ' +
    content.words.length +
    ' words',
  Object.fromEntries(counts)
);
console.log(
  'Questions kept in multiple choice and excluded from fill:',
  skipped.join(', ') || 'none'
);
