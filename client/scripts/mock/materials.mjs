// Reuse EStudy's authored exercises only in the development HTTP adapter.
import {
  packs,
  grammarLessons,
  readingLessons,
  addedWords,
  pronunciationDetails,
} from '../../src/features/self-study/catalog.js';
import { contentDefault } from '../../src/features/self-study/data/authoredCatalog.js';
import { sample } from './speech.mjs';
import { levelPaths, typingChapters, vocabularyChapters } from './paths.mjs';
import { grammarPaths } from './grammar.mjs';
import { schedule } from './calendar.mjs';
import { uuid } from './contract.mjs';

const names = {
  'Daily life': 'Đời sống hằng ngày',
  Travel: 'Du lịch',
  Work: 'Công việc',
  Education: 'Giáo dục',
  People: 'Con người',
  Health: 'Sức khỏe',
  Nature: 'Thiên nhiên',
  'Food and drink': 'Ẩm thực',
};
export function materials(db, word) {
  function topic(title, slug, parentId = null) {
    const topicId = db.id();
    db.topics.push({
      title,
      slug,
      topicId,
      parentId,
      sortNo: db.topics.length + 1,
    });
    return topicId;
  }
  function lesson(
    module,
    title,
    cefr,
    topicId,
    availableModes,
    blocks,
    minutes = 8
  ) {
    const lessonId = db.id();
    db.lessons.push({
      lessonId,
      title,
      cefr,
      versionId: db.id(),
      topicIds: [topicId],
      module,
      minutes,
      availableModes,
      defaultMode: availableModes[0],
      blocks,
      rule: module === 'Vocab' ? 'CardsOrQuiz' : 'AllRequired',
    });
    return lessonId;
  }
  function path(title, kind, level, lessonIds, topicId = '4') {
    const p = {
      versionNo: 1,
      accent: null,
      state: 'Live',
      vocabularyItems: [],
      title,
      pathKey: uuid(),
      pathId: db.id(),
      minLevel: level,
      maxLevel: level,
      kind,
      lessonIds,
      topicId,
    };
    db.paths.push(p);
    return p;
  }
  const work = topic('Môi trường công việc', 'workplace');
  const typing = [];
  for (const [i, p] of packs.entries()) {
    const guided = p.id.startsWith('lo-trinh-');
    const id = guided ? '4' : topic(p.title, p.id, i < 18 ? '4' : work);
    const blocks = p.pairs.map(({ en, vi }) => ({
      kind: 'Typing',
      required: true,
      textEn: en,
      textVi: vi,
    }));
    const l = lesson(
      'Typing',
      p.title,
      p.level,
      id,
      ['Typing', 'Dictation', 'Shadowing'],
      blocks.map(b => ({ ...b, assetId: sample(db, b.textEn) }))
    );
    if (!guided || p.level !== 'C2')
      typing.push([
        p.id,
        path(p.title, guided ? 'Guided' : 'Topic', p.level, [l], id),
      ]);
    if (!guided)
      blocks.forEach((block, index) =>
        lesson(
          'Sentence',
          p.title + ' · Câu ' + (index + 1),
          p.level,
          id,
          ['ViEn', 'EnVi'],
          [{ ...block, kind: 'Translation' }],
          2
        )
      );
  }
  const grammar = [],
    grammarTopic = topic('Cấu trúc câu', 'grammar');
  for (const g of grammarLessons) {
    const blocks = g.items
      .filter(q => q.type === 'choice')
      .map(q => ({
        kind: 'Quiz',
        textEn: q.prompt,
        required: true,
        key: q.options.indexOf(q.correct) + 1,
        choices: q.options.map((label, i) => ({ choiceNo: i + 1, label })),
      }));
    grammar.push(
      lesson(
        'Grammar',
        g.title,
        g.level,
        grammarTopic,
        ['Standard', 'Quiz'],
        blocks,
        6
      )
    );
  }

  for (const r of readingLessons) {
    const blocks = r.paragraphs.map(([textEn, textVi]) => ({
      kind: 'Translation',
      textEn,
      textVi,
      required: true,
    }));
    lesson(
      r.level === 'B2' || r.level === 'C1' || r.level === 'B1'
        ? 'News'
        : 'Passage',
      r.title,
      r.level,
      '4',
      ['Read', 'ViEn', 'EnVi'],
      blocks
    );
  }
  db.words = [word];
  for (const [group, title] of Object.entries(names)) {
    const rows = addedWords.filter(w => w.topic === group);
    const topicId = topic(
      title,
      'words-' + group.toLowerCase().replaceAll(' ', '-')
    );
    const blocks = rows.map(w => {
      const senseId = db.id(),
        wordId = db.id();
      db.words.push({
        wordId,
        headword: w.en,
        displayLevel: w.level,
        partsOfSpeech: [w.type],
        shortMeaningVi: w.vi,
        ipaUk: w.ipa,
        ipaUs: w.ipaUS,
        explanationVi: null,
        audioUkId: sample(db, w.en, 'UK', true),
        audioUsId: sample(db, w.en, 'US', true),
        forms: w.forms.map(form => ({ form, label: 'Biến thể' })),
        groups: [
          {
            partOfSpeech: w.type,
            senses: [
              {
                senseId,
                cefr: w.level,
                meaningVi: w.vi,
                definitionEn: null,
                explanationVi: null,
                examples: [{ textEn: w.example, textVi: w.trans }],
                synonyms: [],
                antonyms: [],
              },
            ],
          },
        ],
        family: [],
        collocations: w.collocation
          ? [{ textEn: w.collocation, textVi: null, senseId, wordId: null }]
          : [],
        affixes: [],
      });
      return {
        kind: 'Card',
        senseId,
        textEn: w.en,
        textVi: w.vi,
        required: true,
        wordId,
      };
    });
    const levels = rows.map(w => w.level).sort();
    const l = lesson(
      'Vocab',
      title,
      levels[0],
      topicId,
      ['Flashcards', 'Deep'],
      blocks.map(({ wordId, ...b }) => b),
      10
    );
    const p = path(title, 'Vocabulary', levels[0], [l], topicId);
    p.maxLevel = levels.at(-1);
    p.vocabularyItems = blocks.map(({ wordId }, i) => ({
      wordId,
      lessonIds: [l],
      level: rows[i].level,
      topicIds: [topicId],
    }));
  }
  // A populated schedule for the returning learner, independent of firstLesson.
  const returning = db.users.find(u => u.session.handle === 'learner');
  const lessons = db.lessons.filter(
    l => l.cefr === 'B1' && l.topicIds[0] !== '4'
  );
  const chapters = lessons.reduce((map, l) => {
    const t = db.topics.find(t => t.topicId === l.topicIds[0]);
    l.minutes = l.module === 'Grammar' ? 6 : 4;
    if (!map.has(t.topicId)) map.set(t.topicId, { title: t.title, items: [] });
    map.get(t.topicId).items.push({ lessonId: l.lessonId });
    return map;
  }, new Map());
  const groups = [...chapters.values()].reverse();
  const roadmap = path(
    'Tiếng Anh trong công việc',
    'Level',
    'B1',
    groups.flatMap(g => g.items.map(i => i.lessonId))
  );
  roadmap.minLevel = 'A2';
  roadmap.groups = groups;
  returning.day = undefined;
  schedule(db, returning, {
    currentLevel: 'A2',
    targetLevel: 'B1',
    minutesPerDay: 30,
  });
  // Preserve the fixture's Level path when creating a fresh plan.
  db.paths.unshift(db.paths.pop());
  grammarPaths({
    lesson,
    path,
    grammarTopic,
    existing: db.lessons.filter(l => grammar.includes(l.lessonId)),
  });
  typingChapters(db, lesson, typing);
  vocabularyChapters(db, lesson);
  levelPaths(db, path);
  const endings = [
    ['-ed', 'worked', 'Sau âm /k/ vô thanh, đọc đuôi -ed là /t/.'],
    ['-(e)s', 'cats', 'Sau âm /t/ vô thanh, đọc đuôi số nhiều là /s/.'],
    ['-t', 'cat', 'Chạm đầu lưỡi vào lợi trên rồi ngắt hơi.'],
    ['-k', 'back', 'Nâng phần sau của lưỡi để chặn hơi.'],
    ['-s', 'rice', 'Để hơi thoát nhẹ giữa hai hàm răng.'],
    ['-st', 'past', 'Nối âm /s/ với /t/ mà không thêm nguyên âm.'],
  ];
  db.sounds = [...contentDefault.sounds.slice(0, 44), ...endings].map(
    ([symbol, example, category], i) => ({
      soundId: symbol === 'e' ? '1' : db.id(),
      symbol: i >= 44 ? symbol : '/' + symbol + '/',
      category: i >= 44 ? 'Âm cuối' : i >= 20 ? 'Phụ âm' : category,
      row: Math.floor(i / 8),
      column: i % 8,
      guideVi:
        example +
        ' · ' +
        (i >= 44
          ? category
          : (pronunciationDetails[symbol]?.[0] ?? 'Tập đọc từ mẫu thật chậm.')),
      samples: {
        UK: sample(db, example, 'UK', true),
        US: sample(db, example, 'US', true),
      },
      exampleSenseId: symbol === 'e' ? '111' : null,
    })
  );
}
