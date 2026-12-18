import { sample } from './speech.mjs';
import { materials } from './materials.mjs';
import { readFileSync } from 'node:fs';
import {
  example,
  uuid,
  nextDay,
  fail,
  missing,
  pick,
  requireStamp,
  update,
} from './contract.mjs';
import { grant } from './learning.mjs';
const word = example('V14', 'dictionary');
const describe = w =>
  pick(
    w,
    'wordId headword displayLevel partsOfSpeech shortMeaningVi ipaUk ipaUs'
  );
export const card = l =>
  pick(
    l,
    'lessonId title module cefr minutes topicIds availableModes defaultMode'
  );
export const match = (s, q) => !q || s?.toLowerCase().includes(q.toLowerCase());
const summary = describe(word);
const quiz = {
  kind: 'Quiz',
  required: true,
  textEn: 'She ___ a book every week.',
  choices: [
    { choiceNo: 1, label: 'read' },
    { choiceNo: 2, label: 'reads' },
  ],
  key: 2,
};
const translation = {
  kind: 'Translation',
  required: true,
  textEn: 'The library opens today.',
  textVi: 'Thư viện mở cửa hôm nay.',
};
export function catalog(db) {
  db.assets = new Map();
  sample(db, word.headword, 'US', true, '6001');
  for (const [assetId, file, kind, type] of [
    ['6002', 'cafe.mp4', 'Video', 'video/mp4'],
    ['6003', 'work.mp4', 'Video', 'video/mp4'],
    ['6004', 'greetings.mp4', 'Video', 'video/mp4'],
  ]) {
    db.assets.set(assetId, {
      asset: {
        assetId,
        state: 'Ready',
        kind,
        purpose: 'Lesson',
        durationMs: null,
      },
      data: readFileSync('public/media/' + file),
      type,
    });
  }
  db.topics = [
    {
      topicId: '4',
      slug: 'daily',
      title: 'Cuộc sống hằng ngày',
      sortNo: 1,
      parentId: null,
    },
  ];
  db.lessons = [];
  function add(lessonId, title, module, availableModes, rule, blocks) {
    db.lessons.push({
      lessonId,
      versionId: lessonId === '42' ? '101' : db.id(),
      title,
      module,
      availableModes,
      defaultMode: availableModes[0],
      rule,
      blocks,
      topicIds: ['4'],
      minutes: 30,
      cefr: 'B1',
    });
  }
  const first = example('L02');
  add('42', first.title, 'Typing', ['Typing'], first.completionRule, [
    { ...first.blocks[0], key: example('L03', 'answer', 0).answerText },
  ]);
  add('43', 'Lời chào', 'Typing', ['Typing'], 'AllRequired', [
    {
      kind: 'Typing',
      textEn: "I'm fine.",
      textVi: 'Tôi khỏe.',
      required: true,
    },
  ]);
  add(
    '44',
    'Từ vựng hằng ngày',
    'Vocab',
    ['Flashcards', 'Deep', 'Quiz'],
    'CardsOrQuiz',
    [
      {
        kind: 'Card',
        senseId: '111',
        textEn: 'set',
        textVi: 'đặt',
        required: true,
      },
      quiz,
    ]
  );
  add('45', 'Hiện tại đơn', 'Grammar', ['Standard', 'Quiz'], 'AllRequired', [
    quiz,
  ]);
  add(
    '46',
    'Nghe và nhắc lại',
    'Pronounce',
    ['ListenSpeak', 'Shadowing'],
    'Manual',
    [{ kind: 'Sound', assetId: '6001', soundId: '1', required: false }]
  );
  add('47', 'Ở thư viện', 'Sentence', ['ViEn', 'EnVi'], 'AllRequired', [
    translation,
  ]);
  add(
    '48',
    'Đọc đoạn ngắn',
    'Passage',
    ['Read', 'EnVi', 'ViEn'],
    'AllRequired',
    [translation]
  );
  add(
    '49',
    'Bản tin thư viện',
    'News',
    ['Read', 'EnVi', 'ViEn'],
    'AllRequired',
    [
      translation,
      {
        ...translation,
        textEn: 'Admission is free.',
        textVi: 'Vào cửa miễn phí.',
      },
    ]
  );
  function video(
    lessonId,
    assetId,
    title,
    cefr,
    difficulty,
    topicTitle,
    question,
    answers,
    key
  ) {
    add(lessonId, title, 'Video', ['Standard', 'Quiz'], 'Manual', [
      { kind: 'Video', assetId, required: false },
      {
        kind: 'Quiz',
        required: false,
        textEn: question,
        key,
        choices: answers.map((label, i) => ({ choiceNo: i + 1, label })),
      },
    ]);
    const topicId = db.id();
    db.topics.push({
      topicId,
      title: topicTitle,
      slug: 'video-' + assetId,
      parentId: null,
      sortNo: db.topics.length + 1,
    });
    Object.assign(db.lessons.at(-1), {
      cefr,
      difficulty,
      minutes: 3,
      topicIds: [topicId],
    });
  }
  video(
    '9007199254740993',
    '6002',
    'Ở quán cà phê',
    'A1',
    2,
    'Ẩm thực',
    'What does the customer order?',
    ['Coffee', 'Tea', 'Water'],
    2
  );
  db.lessons.find(l => l.lessonId === '43').minutes = 25;
  db.lessons.find(l => l.lessonId === '45').minutes = 10;
  Object.assign(
    db.lessons.find(l => l.lessonId === '47'),
    { cefr: 'B2', minutes: 35 }
  );
  db.paths = ['Tiếng Anh B1', 'Oxford 3000', 'Oxford 5000'].map((title, i) => ({
    pathId: ['24', '25', '26'][i],
    pathKey: uuid(),
    title,
    versionNo: 1,
    minLevel: 'A2',
    maxLevel: 'B1',
    accent: null,
    topicId: '4',
    kind: i ? 'Vocabulary' : 'Level',
    lessonIds: i === 1 ? ['44'] : i === 2 ? [] : ['42'],
    vocabularyItems:
      i === 1
        ? [{ wordId: '51', level: 'B1', topicIds: ['4'], lessonIds: ['44'] }]
        : [],
    state: 'Live',
  }));
  db.paths.push({
    ...db.paths[0],
    pathKey: uuid(),
    pathId: '27',
    maxLevel: 'B2',
    title: 'Tiếng Anh B2',
    lessonIds: ['43', '45', '47'],
  });
  materials(db, word);
  video(
    db.id(),
    '6003',
    'Cuộc họp đầu tuần',
    'B1',
    3,
    'Công việc',
    'When does the meeting start?',
    ['At nine', 'At ten', 'At noon'],
    1
  );
  video(
    db.id(),
    '6004',
    'Chào hỏi và làm quen',
    'A1',
    1,
    'Giao tiếp',
    'How often does the speaker learn English?',
    ['Every week', 'On Mondays', 'Every day'],
    3
  );
}
export function asset(ctx, assetId) {
  const item = ctx.db.assets.get(assetId);
  if (item?.asset.state !== 'Ready') missing();
  let { data, type } = item;
  const { req, res } = ctx;
  res.setHeader('Content-Type', type);
  res.setHeader('Accept-Ranges', 'bytes');
  if (req.headers.range) {
    const range = /^bytes=(\d*)-(\d*)$/.exec(req.headers.range);
    if (!range) fail(416, 'media.invalid_range');
    const start = range[1]
      ? Number(range[1])
      : Math.max(0, data.length - Number(range[2]));
    const end =
      range[1] && range[2]
        ? Math.min(data.length - 1, Number(range[2]))
        : data.length - 1;
    if (start > end) fail(416, 'media.invalid_range');
    res.statusCode = 206;
    res.setHeader(
      'Content-Range',
      'bytes ' + start + '-' + end + '/' + data.length
    );
    data = data.subarray(start, end + 1);
  }
  res.setHeader('Content-Length', data.length);
  res.end(data);
}
function vocabularyRows(p) {
  const rows = new Map();
  for (const e of p.vocabularyItems ?? []) {
    const key = e.level + ':' + e.wordId;
    const current = rows.get(key);
    if (!current) rows.set(key, structuredClone(e));
    else current.topicIds = [...new Set([...current.topicIds, ...e.topicIds])];
  }
  return [...rows.values()];
}
export function pathInfo(p, user) {
  const entries = vocabularyRows(p);
  const done = e =>
    e.lessonIds.every(id =>
      user?.attempts.some(
        a =>
          a.view.attempt.lessonId === id &&
          a.view.attempt.state === 'Completed' &&
          a.view.countsForStudy
      )
    );
  const counts = rows => {
    const ids = [...new Set(rows.map(e => e.wordId))];
    return {
      wordCount: ids.length,
      completedWordCount: ids.filter(id =>
        rows.filter(e => e.wordId === id).every(done)
      ).length,
    };
  };
  const levels = [...new Set(entries.map(e => e.level))].map(level => ({
    level,
    ...counts(entries.filter(e => e.level === level)),
  }));
  return {
    ...pick(
      p,
      'pathId pathKey title versionNo minLevel maxLevel accent topicId kind'
    ),
    lessonCount: p.lessonIds.length,
    vocabulary: p.kind === 'Vocabulary' ? { ...counts(entries), levels } : null,
  };
}
export function explore(ctx) {
  const { id, db, user, query: q, path, reply, page } = ctx;
  const lessons = db.lessons.filter(
    l => !l.classId && !l.hidden && !db.blocked.has(l.versionId)
  );
  if (id === 'P01') {
    const related = lessons.filter(l => !q.module || l.module === q.module);
    return reply(
      page(
        db.topics.filter(
          t =>
            (!q.parentId || q.parentId === t.parentId) &&
            (!q.module ||
              related.some(
                l =>
                  l.topicIds.includes(t.topicId) ||
                  db.topics.some(
                    c =>
                      c.parentId === t.topicId && l.topicIds.includes(c.topicId)
                  )
              ))
        )
      )
    );
  }
  if (id === 'P04')
    return reply(
      page(
        lessons
          .filter(
            l =>
              match(l.title, q.q) &&
              (!q.cefr || q.cefr === l.cefr) &&
              (!q.difficulty || q.difficulty === l.difficulty) &&
              (!q.mode || l.availableModes.includes(q.mode)) &&
              (!q.module || l.module === q.module) &&
              (!q.topicId || l.topicIds.includes(q.topicId))
          )
          .map(card)
      )
    );
  const paths = db.paths.filter(p => p.state === 'Live');
  if (id === 'P02')
    return reply(
      page(
        paths
          .filter(
            p =>
              match(p.title, q.q) &&
              (!q.kind || p.kind === q.kind) &&
              (!q.cefr || (p.minLevel <= q.cefr && q.cefr <= p.maxLevel)) &&
              (!q.module ||
                lessons.some(
                  l => p.lessonIds.includes(l.lessonId) && l.module === q.module
                )) &&
              (!q.topicId || q.topicId === p.topicId)
          )
          .map(p => pathInfo(p, user))
      )
    );
  const p = paths.find(p => p.pathId === path.pathId);
  if (!p) missing();
  const info = pathInfo(p, user);
  if (id === 'V15' && !info.vocabulary) missing();
  if (id === 'V15')
    return reply(
      page(
        vocabularyRows(p)
          .filter(
            e =>
              (!q.topicId || e.topicIds.includes(q.topicId)) &&
              (!q.level || q.level === e.level)
          )
          .map(({ wordId, ...e }) => ({
            ...e,
            word: describe(
              db.words.find(w => w.wordId === wordId) ?? { ...summary, wordId }
            ),
            completed: e.lessonIds.every(x =>
              user.attempts.some(
                a =>
                  a.view.attempt.lessonId === x &&
                  a.view.attempt.state === 'Completed' &&
                  a.view.countsForStudy
              )
            ),
          })),
        { pathId: p.pathId, versionNo: p.versionNo, stats: info.vocabulary }
      )
    );
  return reply({
    ...info,
    groups: (
      p.groups ?? [
        { title: p.title, items: p.lessonIds.map(lessonId => ({ lessonId })) },
      ]
    ).map((g, i) => ({
      groupId: String(i + 1),
      title: g.title,
      sortNo: i + 1,
      items: g.items.flatMap((x, j) => {
        const l = lessons.find(l => l.lessonId === x.lessonId);
        return l
          ? [{ lesson: card(l), sortNo: j + 1, dayHint: x.dayHint ?? null }]
          : [];
      }),
    })),
  });
}
export function vocabulary(ctx) {
  const { id, user, db, page, reply, query: q, path, body: b, stamp } = ctx;
  const date = db.today();
  const due = c => !c.isPaused && c.dueAt && c.dueAt <= date + 'T02:00:00Z';
  const deck = user?.decks.find(d => d.deckId === path.deckId);
  const cards = user?.cards;
  const card = cards?.find(c => c.cardId === path.cardId);
  const copies = c =>
    !c.wordId || cards.filter(x => x.wordId === c.wordId).length === 1;
  const show = c => ({ ...c, isLastCopy: copies(c) });
  switch (id) {
    case 'V01':
      return reply(
        page(
          db.words
            .filter(w =>
              match(q.direction === 'ViEn' ? w.shortMeaningVi : w.headword, q.q)
            )
            .map(describe)
        )
      );
    case 'V02':
      return reply(
        page(
          [
            {
              wordId: '51',
              infinitive: 'set',
              pastSimple: ['set'],
              pastParticiple: ['set'],
              meaningVi: 'đặt',
            },
          ].filter(v => match(v.infinitive, q.q))
        )
      );
    case 'V03':
      return reply(
        page(
          [
            { affixId: '1', kind: 'Prefix', form: 're-', meaningVi: 'lại' },
          ].filter(a => match(a.form, q.q))
        )
      );
    case 'V04':
      return reply(
        page(
          path.affixId === '1' && match('reset', q.q)
            ? [
                {
                  ...summary,
                  wordId: '53',
                  headword: 'reset',
                  shortMeaningVi: 'đặt lại',
                },
              ]
            : []
        )
      );
    case 'V05':
      return reply({
        items: db.sounds
          .filter(
            s =>
              q.accent === 'UK' ||
              !['/ɒ/', '/ɪə/', '/eə/', '/ʊə/'].includes(s.symbol)
          )
          .map(({ samples, ...s }) => ({
            ...s,
            audioId:
              db.assets.get(samples[q.accent])?.asset.state === 'Ready'
                ? samples[q.accent]
                : null,
            symbol:
              q.accent === 'US' && s.symbol === '/əʊ/' ? '/oʊ/' : s.symbol,
            accent: q.accent,
          })),
      });
    case 'V06':
      if (!db.assets.get(path.assetId)?.dictionary) missing();
      return asset(ctx, path.assetId);
    case 'V07':
      return reply(
        page(
          user.decks.map(d => {
            const list = cards.filter(c => c.deckId === d.deckId);
            return {
              ...d,
              cardCount: list.length,
              dueCount: list.filter(due).length,
            };
          })
        )
      );
    case 'V08': {
      const d = { deckId: db.id(), title: b.title, cardCount: 0, dueCount: 0 };
      user.decks.push(d);
      return reply(d);
    }
    case 'V09':
      return reply(
        page(
          cards
            .filter(
              c =>
                (!q.deckId || c.deckId === q.deckId) && (!q.dueOnly || due(c))
            )
            .map(show)
        )
      );
    case 'V10': {
      if (!deck) missing();
      const old =
        b.wordId &&
        cards.find(c => c.deckId === deck.deckId && c.wordId === b.wordId);
      if (old) return reply(show(old), 200);
      const source = db.words.find(w => w.wordId === b.wordId);
      const c = {
        cardId: db.id(),
        deckId: deck.deckId,
        wordId: b.wordId ?? null,
        english:
          b.english ??
          (b.wordId === '53' ? 'reset' : (source?.headword ?? 'set')),
        vietnamese:
          b.vietnamese ??
          source?.shortMeaningVi ??
          (b.wordId === '53' ? 'đặt lại' : 'đặt'),
        stage: 0,
        dueAt: date + 'T02:00:00Z',
        isPaused: false,
        isLastCopy: true,
        stamp: uuid(),
      };
      cards.push(c);
      return reply(show(c), 201);
    }
    case 'V11':
      if (!deck || card?.deckId !== deck.deckId) missing();
      requireStamp(card, stamp, true);
      if (copies(card) && !q.confirmLastCard)
        fail(409, 'deck.last_card_confirmation_required');
      cards.splice(cards.indexOf(card), 1);
      return reply();
    case 'V12': {
      requireStamp(card, stamp);
      const grants = due(card) ? [grant(db, user, 'DueReview')] : [];
      update(card, {
        stage: b.rating === 'Again' ? 0 : card.stage + 1,
        dueAt:
          nextDay(date, { Again: 1, Hard: 2, Good: 3, Easy: 5 }[b.rating]) +
          'T02:00:00Z',
      });
      return reply({
        card: show(card),
        reviewId: db.id(),
        grants,
        xpAwarded: grants.length ? 2 : 0,
      });
    }
    case 'V13':
      requireStamp(card, stamp);
      return reply(show(update(card, { isPaused: b.isPaused })));
    case 'V14':
      if (path.wordId === '53')
        return reply({
          ...word,
          wordId: '53',
          headword: 'reset',
          shortMeaningVi: 'đặt lại',
          groups: [],
          family: [],
          forms: [],
          collocations: [],
          audioUsId: null,
        });
      if (path.wordId !== word.wordId) {
        const other = db.words.find(w => w.wordId === path.wordId);
        if (!other) missing();
        return reply({
          ...other,
          ...Object.fromEntries(
            ['audioUsId', 'audioUkId'].map(k => [
              k,
              db.assets.get(other[k])?.asset.state === 'Ready'
                ? other[k]
                : null,
            ])
          ),
        });
      }
      return reply({
        ...word,
        audioUsId:
          db.assets.get('6001').asset.state === 'Ready' ? '6001' : null,
      });
    case 'V15':
      return explore(ctx);
  }
}
