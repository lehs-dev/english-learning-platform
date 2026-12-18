import { sample } from './speech.mjs';

// The words and chunks introduce the sentences in the existing translation packs.
const starters = {
  'lo-trinh-a1': [
    'student',
    'học sinh',
    'a student',
    'một học sinh',
    'Động từ to be',
  ],
  'lo-trinh-a2': [
    'usually',
    'thường xuyên',
    'walk to work',
    'đi bộ đi làm',
    'Trạng từ tần suất',
  ],
  'lo-trinh-b1': [
    'years',
    'nhiều năm',
    'for three years',
    'trong ba năm',
    'Hiện tại hoàn thành',
  ],
  'lo-trinh-b2': [
    'time',
    'thời gian',
    'if I had more time',
    'nếu tôi có nhiều thời gian hơn',
    'Điều kiện loại 2',
  ],
  'lo-trinh-c1': [
    'earlier',
    'sớm hơn',
    'had we known earlier',
    'nếu chúng tôi biết sớm hơn',
    'Điều kiện hỗn hợp',
  ],
  'du-lich': [
    'station',
    'nhà ga',
    'the train station',
    'nhà ga xe lửa',
    'Câu hỏi Wh',
  ],
  'gia-dinh': [
    'parents',
    'cha mẹ',
    'with my parents',
    'cùng cha mẹ tôi',
    'Tính từ sở hữu',
  ],
  'mua-sam': [
    'shirt',
    'áo sơ mi',
    'this shirt',
    'chiếc áo sơ mi này',
    'This, that, these, those',
  ],
  'an-uong': [
    'menu',
    'thực đơn',
    'see the menu',
    'xem thực đơn',
    'Khả năng với can',
  ],
  'giao-tiep-hang-ngay': [
    'meet',
    'gặp',
    'to meet you',
    'được gặp bạn',
    'Đại từ nhân xưng',
  ],
  'suc-khoe': [
    'headache',
    'đau đầu',
    'have a headache',
    'bị đau đầu',
    'Mạo từ (a, an, the)',
  ],
  'ban-be': [
    'join',
    'tham gia',
    'join us',
    'tham gia cùng chúng tôi',
    'Đại từ nhân xưng',
  ],
  'nha-cua': [
    'kitchen',
    'nhà bếp',
    'a small kitchen',
    'một căn bếp nhỏ',
    'Động từ to be',
  ],
  'so-thich': [
    'novels',
    'tiểu thuyết (số nhiều)',
    'reading novels',
    'đọc tiểu thuyết',
    'Động từ theo sau bởi V-ing',
  ],
  'di-lai': [
    'bus',
    'xe buýt',
    'the city center',
    'trung tâm thành phố',
    'Câu hỏi Wh',
  ],
  'truong-hoc': [
    'book',
    'sách',
    'open your book',
    'mở sách của bạn',
    'Tính từ sở hữu',
  ],
  'thoi-tiet': [
    'sunny',
    'có nắng',
    'it is sunny',
    'trời có nắng',
    'Động từ to be',
  ],
  'van-phong': [
    'office',
    'văn phòng',
    'in an office',
    'trong một văn phòng',
    'Giới từ chỉ nơi chốn',
  ],
  'email-cong-viec': [
    'email',
    'thư điện tử',
    'for your email',
    'vì email của bạn',
    'Tính từ sở hữu',
  ],
  'phong-van': [
    'experience',
    'kinh nghiệm',
    'customer service',
    'dịch vụ khách hàng',
    'Danh từ không đếm được',
  ],
  'hop-hanh': [
    'discuss',
    'thảo luận',
    'the next steps',
    'các bước tiếp theo',
    'Danh từ số nhiều',
  ],
  'kinh-doanh': [
    'sales',
    'doanh số',
    'last month',
    'tháng trước',
    'Quá khứ đơn',
  ],
  'thuyet-trinh': [
    'findings',
    'kết quả nghiên cứu',
    'present our findings',
    'trình bày kết quả của chúng tôi',
    'Tính từ sở hữu',
  ],
  'dich-vu-khach-hang': [
    'help',
    'giúp đỡ',
    'help you today',
    'giúp bạn hôm nay',
    'Câu hỏi Wh',
  ],
  'cong-nghe': [
    'restart',
    'khởi động lại',
    'your computer',
    'máy tính của bạn',
    'Tính từ sở hữu',
  ],
};
const group = (title, ids) => ({
  title,
  items: ids.map(lessonId => ({ lessonId })),
});
export function typingChapters(db, lesson, paths) {
  for (const [key, p] of paths) {
    const [word, meaning, chunk, vi, rule] = starters[key];
    const short = lesson(
      'Typing',
      word + ' · ' + chunk,
      p.minLevel,
      p.topicId,
      ['Typing', 'Dictation', 'Shadowing'],
      [
        [word, meaning],
        [chunk, vi],
      ].map(([textEn, textVi], i) => ({
        kind: 'Typing',
        unit: i ? 'Phrase' : 'Word',
        textEn,
        textVi,
        required: true,
        assetId: sample(db, textEn),
      })),
      3
    );
    const grammar = db.lessons.find(
      l => l.module === 'Grammar' && l.title === rule
    );
    const related = paths
      .filter(
        ([, q]) => q !== p && q.minLevel === p.minLevel && p.kind !== q.kind
      )
      .map(([, q]) => q.lessonIds[0]);
    p.groups = [
      group('Gõ câu hoàn chỉnh', p.lessonIds),
      group('Từ vựng và mảnh câu', [short]),
      group('Ngữ pháp · ' + rule, [grammar.lessonId]),
    ];
    if (related.length)
      p.groups.push(
        group(
          p.kind === 'Guided'
            ? 'Áp dụng theo chủ đề'
            : 'Luyện theo cấp ' + p.minLevel,
          related
        )
      );
    p.lessonIds = p.groups.flatMap(g => g.items.map(i => i.lessonId));
  }
}

// Small, explicitly assigned demonstration releases. They are not the publisher's word lists.
const releases = [
  [
    '25',
    'A1',
    'B2',
    [
      ['A1', 'Du lịch', 'ticket station umbrella'],
      ['A1', 'Ẩm thực', 'menu meal bottle onion'],
      ['A2', 'Du lịch', 'luggage journey entrance'],
      ['A2', 'Công việc', 'meeting report'],
      ['B1', 'Công việc', 'confirm deadline'],
      ['B1', 'Giáo dục', 'feedback achieve'],
      ['B2', 'Công việc', 'efficient'],
      ['B2', 'Thiên nhiên', 'sustainable conservation'],
    ],
  ],
  [
    '26',
    'B2',
    'C1',
    [
      ['B2', 'Công việc', 'feasible trade-off'],
      ['B2', 'Giáo dục', 'rehearse subtle proportion'],
      ['C1', 'Công việc', 'allocate discrepancy contingent'],
      ['C1', 'Giáo dục', 'prerequisite nuance scrutiny'],
      ['C1', 'Sức khỏe', 'resilience precautionary'],
    ],
  ],
];
export function vocabularyChapters(db, lesson) {
  for (const [id, minLevel, maxLevel, chapters] of releases) {
    const p = db.paths.find(p => p.pathId === id);
    Object.assign(p, {
      minLevel,
      maxLevel,
      groups: id === '25' ? [group('B1 · Đời sống hằng ngày', ['44'])] : [],
    });
    for (const [level, title, terms] of chapters) {
      const topicId = db.paths.find(
        x => x.kind === 'Vocabulary' && x.title === title
      ).topicId;
      const words = terms
        .split(' ')
        .map(t => db.words.find(w => w.headword === t));
      const blocks = words.map(w => ({
        kind: 'Card',
        senseId: w.groups[0].senses[0].senseId,
        textEn: w.headword,
        textVi: w.shortMeaningVi,
        required: true,
      }));
      const lessonId = lesson(
        'Vocab',
        p.title + ' · ' + title,
        level,
        topicId,
        ['Flashcards', 'Deep'],
        blocks,
        5
      );
      p.groups.push(group(level + ' · ' + title, [lessonId]));
      p.vocabularyItems.push(
        ...words.map(w => ({
          wordId: w.wordId,
          level,
          lessonIds: [lessonId],
          topicIds: [topicId],
        }))
      );
    }
    p.groups.sort((a, b) => a.title.localeCompare(b.title));
    p.lessonIds = p.groups.flatMap(g => g.items.map(i => i.lessonId));
  }
}

// Published planning examples for new accounts, built from the existing skills.
export function levelPaths(db, path) {
  const chapters = [];
  for (const level of ['A2', 'B1', 'B2', 'C1']) {
    const guided = db.paths.find(
      p => p.kind === 'Guided' && p.minLevel === level
    );
    const grammar = db.paths.find(
      p => p.kind === 'Grammar' && p.minLevel === level
    );
    const vocabulary = db.paths
      .filter(p => p.kind === 'Vocabulary' && p.vocabularyItems.length)
      .flatMap(p => p.vocabularyItems)
      .filter(item => item.level === level)
      .flatMap(item => item.lessonIds);
    const ids = [
      ...new Set([
        ...guided.lessonIds.slice(0, 2),
        ...vocabulary,
        ...grammar.lessonIds,
      ]),
    ].filter(id => db.lessons.some(l => l.lessonId === id && l.cefr === level));
    chapters.push(group(level + ' · ' + guided.title, ids));
    const p = path(
      'Lộ trình đến ' + level,
      'Level',
      'A1',
      chapters.flatMap(g => g.items.map(i => i.lessonId))
    );
    p.maxLevel = level;
    p.groups = chapters.slice();
    // Keep the contract examples for A2 → B2 and the returning learner's B1 course.
    db.paths.unshift(db.paths.pop());
  }
}
