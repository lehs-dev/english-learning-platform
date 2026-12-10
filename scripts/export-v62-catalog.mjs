import { writeFileSync } from 'node:fs';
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
writeFileSync(new URL('../src/EStudy.Infrastructure/AcademicDemo/catalog.json', import.meta.url),
  JSON.stringify({ activities, words: content.words, plan: content.plan }, null, 2) + '\n');
console.log(activities.length + ' activity/mode combinations, ' + content.words.length + ' words');
