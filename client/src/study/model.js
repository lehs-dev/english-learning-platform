export const STUDY_KEY = 'estudy-selfstudy-v62';
export const SCHEMA = 1;
export const MODULES = [
  'Typing',
  'Vocabulary',
  'Grammar',
  'Pronunciation',
  'Reading',
  'Video',
];
export const ITEM_TYPES = ['choice', 'text', 'confirm', 'rating'];
export const normalize = s =>
  String(s ?? '')
    .normalize('NFC')
    .toLowerCase()
    .trim()
    .replace(/[’‘]/g, "'")
    .replace(/[“”]/g, '"')
    .replace(/[.!?,;:\s]+$/g, '')
    .replace(/\s+/g, ' ');
export const searchKey = s =>
  String(s ?? '')
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[đĐ]/g, 'd')
    .toLowerCase()
    .trim();
export function rankWords(words, query, language) {
  const key = searchKey(query);
  if (!key) return [];

  function rank(word) {
    if (language !== 'vi') {
      const term = searchKey(word.en);
      if (term === key) return 0;
      if (word.forms?.some(form => searchKey(form) === key)) return 1;
      if (term.startsWith(key)) return 2;
      if (term.includes(key) || searchKey(word.collocation).includes(key))
        return 4;
    }
    if (language === 'en') return Infinity;
    const meaning = searchKey(word.vi);
    if (
      meaning === key ||
      word.senses?.some(sense => searchKey(sense.vi) === key)
    )
      return 3;
    return meaning.includes(key) ||
      word.senses?.some(sense => searchKey(sense.vi).includes(key))
      ? 4
      : Infinity;
  }

  return words
    .map(word => ({ word, rank: rank(word) }))
    .filter(row => Number.isFinite(row.rank))
    .sort((a, b) => a.rank - b.rank || a.word.en.localeCompare(b.word.en))
    .map(row => row.word);
}
export function nearWords(words, q) {
  q = searchKey(q);
  if (q.length < 3) return [];
  function dist(a, b) {
    let row = Array.from({ length: b.length + 1 }, (_, i) => i);
    for (let i = 1; i <= a.length; i++) {
      let next = [i];
      for (let j = 1; j <= b.length; j++)
        next[j] = Math.min(
          row[j] + 1,
          next[j - 1] + 1,
          row[j - 1] + (a[i - 1] === b[j - 1] ? 0 : 1)
        );
      row = next;
    }
    return row[b.length];
  }
  return words
    .map(w => [w, dist(q, searchKey(w.en))])
    .filter(x => x[1] <= Math.min(2, Math.floor(q.length / 3)))
    .sort((a, b) => a[1] - b[1])
    .slice(0, 5)
    .map(x => x[0]);
}
const clone = x => JSON.parse(JSON.stringify(x));
const check = (ok, msg) => {
  if (!ok) throw Error(msg);
};
export function validateActivity(a) {
  check(
    a &&
      MODULES.includes(a.module) &&
      a.id &&
      a.title &&
      a.completionKey &&
      a.mode,
    'Hoạt động không hợp lệ.'
  );
  check(
    Array.isArray(a.items) &&
      a.items.length &&
      new Set(a.items.map(i => i.id)).size === a.items.length,
    'Cần ít nhất một câu có ID riêng.'
  );
  for (const i of a.items) {
    check(
      i.id && ITEM_TYPES.includes(i.type) && i.prompt,
      'Câu hỏi không hợp lệ.'
    );
    if (i.type === 'choice')
      check(
        Array.isArray(i.options) &&
          i.options.length >= 2 &&
          new Set(i.options).size === i.options.length &&
          i.options.includes(i.correct),
        'Đáp án lựa chọn không hợp lệ.'
      );
    if (i.type === 'text')
      check(
        Array.isArray(i.accepted) &&
          i.accepted.length &&
          i.accepted.every(x => normalize(x)),
        'Thiếu đáp án tham chiếu.'
      );
  }
  return true;
}
export function startSession(
  list,
  a,
  { id, studentId, now = Date.now(), resume = true } = {}
) {
  check(studentId && id, 'Thiếu định danh phiên hoặc học viên.');
  const previous =
    resume &&
    list.find(
      s =>
        s.studentId === studentId &&
        s.activityId === a.id &&
        s.mode === a.mode &&
        s.status === 'InProgress'
    );
  if (previous) return { list, session: previous };
  validateActivity(a);
  check(!list.some(s => s.id === id), 'ID phiên đã tồn tại.');
  const s = {
    id,
    studentId,
    contextType: 'SelfStudy',
    activityId: a.id,
    completionKey: a.completionKey,
    module: a.module,
    mode: a.mode,
    contentVersion: a.version || 1,
    title: a.title,
    level: a.level || null,
    items: clone(a.items),
    answers: {},
    drafts: {},
    hints: {},
    index: 0,
    status: 'InProgress',
    startedAt: new Date(now).toISOString(),
    updatedAt: new Date(now).toISOString(),
  };
  return { list: [s, ...list], session: s };
}
function itemOf(s, id) {
  check(s.status === 'InProgress', 'Phiên đã kết thúc.');
  const i = s.items.find(x => x.id === id);
  check(i, 'Không tìm thấy câu.');
  return i;
}
export function markHint(s, id, now = Date.now()) {
  const i = itemOf(s, id);
  check(!s.answers[id], 'Câu đã kiểm tra.');
  return {
    ...s,
    hints: { ...s.hints, [id]: true },
    updatedAt: new Date(now).toISOString(),
  };
}
export function draftAnswer(s, id, value, now = Date.now()) {
  itemOf(s, id);
  check(!s.answers[id], 'Câu đã kiểm tra.');
  return {
    ...s,
    drafts: { ...s.drafts, [id]: String(value).slice(0, 2000) },
    updatedAt: new Date(now).toISOString(),
  };
}
export function evaluateAnswer(i, value, assisted = false) {
  if (i.type === 'confirm') {
    check(value === 'confirmed', 'Cần tự xác nhận.');
    return { correct: null, earned: null, assisted: false };
  }
  if (i.type === 'rating') {
    check(
      ['Again', 'Hard', 'Good', 'Easy'].includes(value),
      'Mức nhớ không hợp lệ.'
    );
    return { correct: null, earned: null, assisted: false, rating: value };
  }
  check(
    typeof value === 'string' && value.trim() && value.length <= 2000,
    'Hãy nhập đáp án.'
  );
  if (i.type === 'choice')
    check(i.options.includes(value), 'Lựa chọn không hợp lệ.');
  const correct =
    i.type === 'choice'
      ? value === i.correct
      : i.accepted.some(x => normalize(x) === normalize(value));
  return { correct, earned: correct && !assisted ? 1 : 0, assisted };
}
export function submitAnswer(
  s,
  id,
  value,
  { now = Date.now(), skip = false } = {}
) {
  const i = itemOf(s, id);
  if (s.answers[id]) return s;
  check(
    !skip || ['text', 'choice'].includes(i.type),
    'Không thể bỏ qua bước tự xác nhận.'
  );
  const r = skip
    ? { correct: false, earned: 0, assisted: false, skipped: true }
    : evaluateAnswer(i, value, Boolean(s.hints[id]));
  const drafts = { ...s.drafts };
  delete drafts[id];
  return {
    ...s,
    drafts,
    answers: {
      ...s.answers,
      [id]: {
        value: skip ? '' : value,
        ...r,
        answeredAt: new Date(now).toISOString(),
      },
    },
    updatedAt: new Date(now).toISOString(),
  };
}
export function sessionResult(s) {
  const graded = s.items.filter(i => ['choice', 'text'].includes(i.type));
  const earned = graded.reduce((n, i) => n + (s.answers[i.id]?.earned || 0), 0);
  return {
    answered: Object.keys(s.answers).length,
    totalItems: s.items.length,
    earned: graded.length ? earned : null,
    total: graded.length || null,
    percent: graded.length ? Math.round((earned / graded.length) * 100) : null,
    assisted: graded.filter(i => s.answers[i.id]?.assisted).length,
    missedIds: graded.filter(i => s.answers[i.id]?.earned !== 1).map(i => i.id),
  };
}
export function finishSession(s, now = Date.now()) {
  if (s.status === 'Completed') return s;
  check(s.status === 'InProgress', 'Phiên đã dừng.');
  const result = sessionResult(s);
  check(result.answered === result.totalItems, 'Cần hoàn tất tất cả câu.');
  return {
    ...s,
    status: 'Completed',
    result,
    completedAt: new Date(now).toISOString(),
    updatedAt: new Date(now).toISOString(),
    durationSeconds: Math.max(
      0,
      Math.floor((now - Date.parse(s.startedAt)) / 1000)
    ),
  };
}
export function moveSession(s, index) {
  check(
    s.status === 'InProgress' &&
      Number.isInteger(index) &&
      index >= 0 &&
      index < s.items.length,
    'Vị trí không hợp lệ.'
  );
  return { ...s, index };
}
export function abandonSession(s, now = Date.now()) {
  check(s.status === 'InProgress', 'Phiên đã kết thúc.');
  return { ...s, status: 'Abandoned', updatedAt: new Date(now).toISOString() };
}
export const vnDay = (d = new Date()) =>
  new Intl.DateTimeFormat('sv-SE', {
    timeZone: 'Asia/Ho_Chi_Minh',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).format(d);
export function reviewWord(previous = {}, rating, now = Date.now()) {
  check(
    ['Again', 'Hard', 'Good', 'Easy'].includes(rating),
    'Mức nhớ không hợp lệ.'
  );
  const stage = Math.max(0, Math.min(6, Number(previous.stage) || 0));
  const next =
    rating === 'Again'
      ? 0
      : rating === 'Hard'
        ? Math.max(1, stage)
        : Math.min(6, stage + (rating === 'Easy' ? 2 : 1));
  const days =
    rating === 'Again'
      ? 0
      : rating === 'Hard'
        ? 1
        : [0, 1, 3, 7, 14, 30, 60][next];
  const day = new Date(vnDay(new Date(now)) + 'T00:00:00+07:00');
  day.setUTCDate(day.getUTCDate() + days);
  return {
    stage: next,
    due: vnDay(day),
    lastReviewedAt: new Date(now).toISOString(),
    lastRating: rating,
    reviews: (Number(previous.reviews) || 0) + 1,
  };
}
export function dueWords(words, saved, srs = {}, today = vnDay()) {
  return words
    .filter(
      w => saved.includes(w.en) && (!srs[w.en]?.due || srs[w.en].due <= today)
    )
    .sort((a, b) => (srs[a.en]?.due || '').localeCompare(srs[b.en]?.due || ''));
}
export function textItem(id, prompt, accepted, extra = {}) {
  return {
    id,
    type: 'text',
    prompt,
    accepted: Array.isArray(accepted) ? accepted : [accepted],
    ...extra,
  };
}
export function choiceItem(id, prompt, options, correct, extra = {}) {
  return { id, type: 'choice', prompt, options, correct, ...extra };
}
export function answerDiff(actual, expected, prepare = normalize) {
  const a = prepare(actual).split(' ').filter(Boolean),
    b = prepare(expected).split(' ').filter(Boolean);
  const dp = Array.from({ length: a.length + 1 }, () =>
    Array(b.length + 1).fill(0)
  );
  for (let i = a.length - 1; i >= 0; i--)
    for (let j = b.length - 1; j >= 0; j--)
      dp[i][j] =
        a[i] === b[j]
          ? 1 + dp[i + 1][j + 1]
          : Math.max(dp[i + 1][j], dp[i][j + 1]);
  let i = 0,
    j = 0,
    out = [];
  while (i < a.length || j < b.length) {
    if (i < a.length && j < b.length && a[i] === b[j]) {
      out.push({ kind: 'same', text: a[i] });
      i++;
      j++;
    } else if (
      j < b.length &&
      (i === a.length || dp[i][j + 1] >= dp[i + 1][j])
    ) {
      out.push({ kind: 'missing', text: b[j++] });
    } else out.push({ kind: 'extra', text: a[i++] });
  }
  return out;
}
