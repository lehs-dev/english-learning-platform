import {
  packs,
  typingLessons,
  grammarLessons,
  readingLessons,
  videoLessons,
  pronunciationDetails,
} from './catalog.js';
import { textItem, choiceItem, searchKey } from './model.js';
export const slug = s =>
  searchKey(s)
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
const activity = (
  module,
  id,
  title,
  level,
  mode,
  items,
  completionKey = id,
  version = 1
) => ({
  module,
  id,
  title,
  level,
  mode,
  items,
  completionKey,
  version,
});
const pairItems = (pairs, mode) =>
  pairs.map(p =>
    textItem(
      p.id,
      mode === 'listen'
        ? 'Nghe rồi viết lại câu tiếng Anh'
        : mode === 'copy'
          ? p.en
          : p.vi,
      mode === 'translate' && p.alternates?.length
        ? [p.en, ...p.alternates]
        : p.en,
      {
        audio: p.en,
        reference: p.en,
        translation: p.vi,
        explanation:
          'Đối chiếu câu tham chiếu. Dấu câu cuối, chữ hoa/thường và khoảng trắng được chuẩn hóa.',
        visible: mode === 'copy',
      }
    )
  );
export function typingActivity(pack, lesson, mode) {
  return activity(
    'Typing',
    'go-cau/' + pack.id + '/' + lesson.id,
    lesson.title,
    pack.level,
    mode,
    pairItems(lesson.items, mode)
  );
}
export function grammarActivity(topic, mode) {
  const items =
    mode === 'fill'
      ? topic.items
          .filter(item => (item.prompt.match(/_{3,}/g) || []).length === 1)
          .map(item =>
            textItem(item.id, item.prompt, item.correct, {
              explanation: item.explanation,
            })
          )
      : topic.items;
  return activity(
    'Grammar',
    'ngu-phap/' + topic.id,
    topic.title,
    topic.level,
    mode,
    items
  );
}
export function grammarCatalog(content) {
  const names = content.grammar || [];
  const result = names.map(title => {
    const g = grammarLessons.find(g => g.title === title);
    const note = content.grammarNotes?.find(x => x[0] === title)?.[1];
    return g
      ? { ...g, rule: note || g.rule }
      : {
          id: 'a1-' + slug(title),
          title,
          level: 'A1',
          rule: note || '',
          examples: [],
          errors: [],
          items: [],
          version: 1,
        };
  });
  return [
    ...result,
    ...grammarLessons.filter(g => g.level !== 'A1' && !names.includes(g.title)),
  ];
}
export function readingCatalog(content) {
  return (content.articles || []).map(a => {
    const curated = readingLessons.find(r => r.title === a[0]);
    const en = String(a[1] || '').split('\n'),
      vi = String(a[2] || '').split('\n');
    const same =
      curated &&
      curated.paragraphs.map(p => p[0]).join('\n') === a[1] &&
      curated.paragraphs.map(p => p[1]).join('\n') === a[2];
    return same
      ? curated
      : {
          id: slug(a[0]),
          title: a[0],
          level: curated?.level || '—',
          topic: curated?.topic || 'Khác',
          paragraphs: en.map((p, i) => [p, vi[i] || '']),
          words: [],
          questions: [],
        };
  });
}
export function readingActivity(a, mode) {
  const id = 'luyen-dich-thuat/bai-doc/' + a.id;
  return activity(
    'Reading',
    id,
    a.title,
    a.level,
    mode,
    mode === 'comprehension'
      ? a.questions.map(([p, o, c, e], i) =>
          choiceItem(a.id + '-q' + i, p, o, c, { explanation: e })
        )
      : mode === 'read'
        ? [
            {
              id: a.id + '-read',
              type: 'confirm',
              prompt: 'Tôi đã đọc và đối chiếu bản song ngữ.',
            },
          ]
        : pairItems(
            a.paragraphs
              .filter(p => p[0] && p[1])
              .map(([en, vi], i) => ({
                id: a.id + '-p' + i,
                en,
                vi,
                alternates: a.alternates?.[i],
              })),
            mode
          ),
    mode === 'read' ? id : id + '/' + mode
  );
}
export function translationActivity(pairs, id, mode = 'translate') {
  return activity(
    'Reading',
    id,
    'Luyện dịch từng câu',
    null,
    mode,
    pairItems(pairs, mode)
  );
}
export const vocabTopics = [
  'Travel',
  'Daily life',
  'Food and drink',
  'People',
  'Education',
  'Work',
  'Health',
  'Nature',
];
export function vocabActivity(words, all, id, title, mode) {
  const items = words.map((w, i) => {
    const extra = {
      audio: w.en,
      word: w.en,
      reference: w.en + ' — ' + w.vi,
      translation: w.example,
      explanation: w.trans || w.vi,
    };
    if (mode === 'flash' || mode === 'review')
      return {
        id: w.id,
        type: mode === 'review' ? 'rating' : 'confirm',
        prompt: w.en,
        back: w.vi,
        ipa: w.ipa,
        ...extra,
      };
    if (mode === 'spell') return textItem(w.id, w.vi, w.en, extra);
    const other = [
      ...new Set(
        [
          ...all.filter(x => x.en !== w.en && x.topic === w.topic),
          ...all.filter(x => x.en !== w.en),
        ].map(x => x.vi)
      ),
    ]
      .filter(v => v && v !== w.vi)
      .slice(0, 3);
    if (other.length < 1) return textItem(w.id, w.vi, w.en, extra);
    const opts = [...other];
    opts.splice(i % (opts.length + 1), 0, w.vi);
    return choiceItem(w.id, w.en, opts, w.vi, extra);
  });
  return activity(
    'Vocabulary',
    id,
    title,
    null,
    mode,
    items,
    id + (mode === 'review' ? '/review' : '')
  );
}
const guidance = {
  e: 'Lưỡi ở phía trước, độ mở vừa, môi không tròn.',
  ɑː: 'Mở hàm, lưỡi thấp và lùi về sau; giữ âm dài.',
  ɒ: 'Mở hàm, lưỡi thấp phía sau, môi tròn nhẹ (Anh-Anh).',
  ɔː: 'Lưỡi phía sau, môi tròn; giữ âm dài.',
  ʊ: 'Lưỡi cao phía sau nhưng thư giãn, môi hơi tròn; âm ngắn.',
  uː: 'Lưỡi cao, môi tròn; giữ âm dài.',
  ɜː: 'Lưỡi ở giữa, môi thả lỏng; giữ âm dài (Anh-Anh).',
  ə: 'Âm yếu ở âm tiết không nhấn; lưỡi và hàm thư giãn.',
  eɪ: 'Bắt đầu gần /e/ rồi lướt lên /ɪ/.',
  aɪ: 'Bắt đầu mở hàm rồi lướt lên /ɪ/.',
  ɔɪ: 'Bắt đầu với môi tròn rồi lướt về /ɪ/.',
  əʊ: 'Bắt đầu ở giữa rồi lướt về /ʊ/ (Anh-Anh).',
  aʊ: 'Bắt đầu mở hàm rồi lướt về /ʊ/.',
  ɪə: 'Lướt từ /ɪ/ đến âm yếu /ə/ trong cách đọc Anh-Anh truyền thống.',
  eə: 'Lướt từ nguyên âm trước về /ə/; cách đọc thay đổi theo giọng.',
  ʊə: 'Lướt từ /ʊ/ về /ə/; nhiều giọng hiện đại dùng cách đọc khác.',
  p: 'Khép hai môi rồi bật hơi, không rung thanh quản.',
  b: 'Khép hai môi rồi mở, có rung thanh quản.',
  t: 'Đầu lưỡi chạm lợi trên rồi bật ra; không rung.',
  d: 'Đầu lưỡi chạm lợi trên rồi bật ra; có rung.',
  k: 'Phần sau lưỡi chạm vòm mềm rồi bật hơi.',
  g: 'Phần sau lưỡi chạm vòm mềm rồi bật ra, có rung.',
  z: 'Giống /s/ nhưng thanh quản rung.',
  ʒ: 'Giống /ʃ/ nhưng thanh quản rung.',
  h: 'Thở nhẹ qua thanh môn mở, chuẩn bị vị trí nguyên âm sau.',
  m: 'Khép môi, cho hơi qua mũi và rung thanh quản.',
  n: 'Đầu lưỡi chạm lợi, hơi qua mũi.',
  ŋ: 'Phần sau lưỡi nâng lên, hơi qua mũi; không thêm /g/ nếu từ không có âm đó.',
  w: 'Môi tròn, lưỡi cao phía sau rồi chuyển nhanh sang nguyên âm.',
  j: 'Lưỡi cao phía trước rồi chuyển nhanh sang nguyên âm (như yes).',
  tʃ: 'Bắt đầu như /t/, giải phóng thành /ʃ/ không rung.',
  dʒ: 'Bắt đầu như /d/, giải phóng thành /ʒ/ có rung.',
};
export function soundInfo(row) {
  const [symbol, example, group, note] = row;
  const detail = pronunciationDetails[symbol];
  return {
    symbol,
    example,
    group,
    note: detail?.[0] || guidance[symbol] || note,
    targets: detail ? detail[1].split(',').map(s => s.trim()) : [example],
    contrasts: detail?.[2] ? detail[2].split(',').map(s => s.trim()) : [],
  };
}
// A short subject disambiguates the verb live from live (adjective) in system voices.
const soundSample = word =>
  word === 'live' || word === 'leave' ? 'I ' + word + '.' : word;
export function soundActivity(info, id, mode) {
  let items;
  if (mode === 'contrast') {
    items = info.targets.flatMap((word, i) => {
      const other = info.contrasts[i];
      return other
        ? [
            choiceItem(
              id + '-listen-' + i,
              'Nghe và chọn từ bạn nghe được',
              i % 2 ? [word, other] : [other, word],
              word,
              { audio: soundSample(word), explanation: 'Từ mẫu: ' + word }
            ),
            choiceItem(
              id + '-contrast-' + i,
              'Nghe và chọn từ bạn nghe được',
              i % 2 ? [other, word] : [word, other],
              other,
              {
                audio: soundSample(other),
                explanation: 'Từ đối chiếu: ' + other,
              }
            ),
          ]
        : [];
    });
  } else
    items = info.targets.map((w, i) => ({
      id: id + '-say-' + i,
      type: 'confirm',
      prompt: 'Nghe và nhại lại: ' + w,
      audio: soundSample(w),
      reference: w,
      explanation: info.note,
      record: true,
    }));
  return activity(
    'Pronunciation',
    id,
    'Luyện âm /' + info.symbol + '/',
    null,
    mode,
    items,
    id + '/' + mode
  );
}
export function videoActivity(v, mode) {
  let items = v.cues.map((c, i) => {
    const extra = {
      cue: i,
      audio: c.en,
      reference: c.en,
      translation: c.vi,
      explanation: c.vi,
    };
    if (mode === 'shadowing')
      return {
        id: v.id + '-cue-' + i,
        type: 'confirm',
        prompt: 'Nghe và nhại lại đoạn ' + (i + 1),
        record: true,
        ...extra,
      };
    if (mode === 'quiz') {
      const o = v.cues
        .filter((_, j) => j !== i)
        .map(x => x.vi)
        .slice(0, 3);
      o.splice(i % (o.length + 1), 0, c.vi);
      return choiceItem(
        v.id + '-cue-' + i,
        'Chọn nghĩa của câu vừa nghe',
        o,
        c.vi,
        extra
      );
    }
    return textItem(
      v.id + '-cue-' + i,
      mode === 'translate' ? c.vi : 'Nghe và chép lại đoạn ' + (i + 1),
      c.en,
      extra
    );
  });
  return activity(
    'Video',
    'video/' + v.id,
    v.title,
    v.level,
    mode,
    items,
    'video/' + v.id + '/' + mode
  );
}
export function legacyTyping(content, group, lesson) {
  const id = 'legacy-' + group + '-' + lesson;
  const items = (content.sentences || [])
    .filter(p => p[0] && p[1])
    .map(([en, vi], i) => ({ id: id + '-' + i, en, vi }));
  return { id: group, title: 'Ngân hàng câu chung', level: '—', pairs: items };
}
