import assert from 'node:assert/strict';
import { readFileSync, writeFileSync } from 'node:fs';
import { contentDefault as content } from '../client/src/authored.js';
import { packs, typingLessons, videoLessons } from '../client/src/study/catalog.js';
import {
  grammarActivity, grammarCatalog, readingActivity, readingCatalog, soundActivity, soundInfo,
  translationActivity, typingActivity, videoActivity, vocabActivity,
} from '../client/src/study/activities.js';

const sharedTyping = {
  id: 'kho-chung', title: 'Ngân hàng câu chung', level: '—', version: 1,
  pairs: content.sentences.map(([en, vi], i) => ({ id: 'shared-sentence-' + i, en, vi })),
};
const sharedGrammar = {
  id: 'kho-cau-hoi-chung', title: 'Kho câu hỏi ngữ pháp chung', level: '—',
  items: content.questions.map(([prompt, options, correct], i) => ({
    id: 'shared-q-' + i, type: 'choice', prompt, options, correct, explanation: 'Đáp án mẫu.',
  })),
};
const activities = [
  ...[...packs, sharedTyping].flatMap(pack => typingLessons(pack).flatMap(lesson =>
    ['copy', 'listen', 'translate'].map(mode => typingActivity(pack, lesson, mode)))),
  ...[...grammarCatalog(content), sharedGrammar].flatMap(topic =>
    ['choice', 'fill'].map(mode => grammarActivity(topic, mode))),
  ...content.sounds.map(soundInfo).flatMap(sound => ['imitate', 'contrast'].map(mode =>
    soundActivity(sound, 'phat-am/' + (sound.symbol === 'iː' ? 'i-long' : encodeURIComponent(sound.symbol)), mode))),
  ...readingCatalog(content).flatMap(article => ['read', 'comprehension', 'translate'].map(mode =>
    readingActivity(article, mode))),
  ...packs.map(pack => translationActivity(pack.pairs, 'luyen-dich-thuat/tung-cau/' + pack.id)),
  ...videoLessons.flatMap(video => ['dictation', 'shadowing', 'quiz', 'translate'].map(mode => videoActivity(video, mode))),
  ...['flash', 'meaning', 'spell', 'review'].map(mode => vocabActivity(content.words, content.words, 'tu-vung', 'Từ vựng', mode)),
].filter(activity => activity.items.length);
const keys = new Set(activities.map(activity => activity.id + ':' + activity.mode));
if (keys.size !== activities.length) throw new Error('Duplicate activity/mode.');
const counts = new Map();
for (const entry of activities) {
  const scope = entry.id + ' / ' + entry.mode;
  assert.equal(new Set(entry.items.map(item => item.id)).size, entry.items.length, scope);
  for (const item of entry.items) {
    counts.set(item.type, (counts.get(item.type) ?? 0) + 1);
    assert.ok(item.prompt?.trim(), scope);
    if (item.type === 'choice') {
      assert.ok(item.options.length >= 2 && new Set(item.options).size === item.options.length, scope);
      assert.ok(item.options.includes(item.correct), scope);
    } else if (item.type === 'text') {
      assert.ok(item.accepted?.length && item.accepted.every(answer => answer.trim()), scope);
    } else assert.ok(['confirm', 'rating'].includes(item.type), scope);
    if (entry.module === 'Grammar' && entry.mode === 'fill')
      assert.ok(item.type === 'text' && (item.prompt.match(/_{3,}/g) || []).length === 1, scope);
  }
}
assert.equal(new Set(content.words.map(word => word.en.toLowerCase())).size, content.words.length);
assert.ok(content.words.every(word => word.vi?.trim() && word.example?.trim() && word.trans?.trim() && /^[ABC][12]$/.test(word.level)));
const path = new URL('../src/EStudy.Infrastructure/AcademicDemo/catalog.json', import.meta.url);
const payload = JSON.stringify({ activities, words: content.words, plan: content.plan }, null, 2) + '\n';
if (process.argv.includes('--check')) {
  if (readFileSync(path, 'utf8') !== payload) throw new Error('Run node scripts/export-v62-catalog.mjs to update the SQL seed catalogue.');
} else {
  writeFileSync(path, payload);
}
const skipped = [...grammarCatalog(content), sharedGrammar].flatMap(topic => topic.items.filter(item =>
  (item.prompt.match(/_{3,}/g) || []).length !== 1).map(item => topic.id + '/' + item.id));
console.log(activities.length + ' activity/mode combinations, ' + content.words.length + ' words', Object.fromEntries(counts));
console.log('Questions kept in multiple choice and excluded from fill:', skipped.join(', ') || 'none');
