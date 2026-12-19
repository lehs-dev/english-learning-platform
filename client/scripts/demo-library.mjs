import { readFile } from 'node:fs/promises';
export async function publishLibrary(v2, upload) {
  const sounds = (await v2('sounds?accent=US')).items;
  const cards = [],
    samples = [];
  for (const name of ['ship', 'sheep']) {
    const w = (await v2('dictionary?q=' + name)).items.find(
      x => x.headword === name
    );
    const s =
      w && (await v2('dictionary/words/' + w.wordId)).groups[0]?.senses[0];
    const sound = sounds.find(x => x.exampleSenseId === s?.senseId);
    if (!s || !sound?.audioId)
      throw Error(
        'Thiếu mục từ hoặc âm mẫu ' +
          name +
          '. Cần nạp demo-reference trước khi phát hành thư viện.'
      );
    cards.push({
      kind: 'Card',
      textEn: name,
      textVi: s.meaningVi,
      senseId: s.senseId,
      required: true,
    });
    samples.push({
      kind: 'Sound',
      soundId: sound.soundId,
      assetId: sound.audioId,
      textEn: name,
      required: false,
    });
  }
  const { topicId } = await v2(
    'admin/topics',
    { slug: 'demo-school-life', title: 'Một ngày ở trường', sortNo: 98 },
    201
  );
  const audio = async n =>
    upload(
      'Audio',
      String(n) + '.wav',
      await readFile(
        new URL('../public/media/speech/' + n + '.wav', import.meta.url)
      )
    );
  const video = await upload(
    'Video',
    'school-intro.mp4',
    await readFile(new URL('../public/media/school-intro.mp4', import.meta.url))
  );
  async function lesson(
    module,
    title,
    blocks,
    completionRule = 'AllRequired',
    extra = {}
  ) {
    const { lessonId } = await v2('studio/lessons', { module }, 201);
    const url = 'studio/lessons/' + lessonId;
    const d = await v2(
      url + '/drafts',
      {
        title,
        cefr: 'A1',
        minutes: 5,
        topicIds: [topicId],
        completionRule,
        blocks,
        ...extra,
      },
      201
    );
    await v2(url + '/versions/' + d.versionId + '/publish', {
      expectedStamp: d.stamp,
    });
    console.log('Đã phát hành', module, lessonId);
  }
  function quiz(textEn, yes, no) {
    return {
      kind: 'Quiz',
      required: true,
      textEn,
      choices: [
        { label: no, isCorrect: false },
        { label: yes, isCorrect: true },
      ],
    };
  }
  const typing = [];
  for (const [id, unit, textEn, textVi] of [
    ['05', 'Word', 'book', 'sách'],
    ['07', 'Phrase', 'on time', 'đúng giờ'],
    ['10', 'Sentence', 'They are at school.', 'Họ đang ở trường.'],
  ]) {
    typing.push({
      kind: 'Typing',
      unit,
      textEn,
      textVi,
      required: true,
      assetId: await audio(id),
    });
  }
  await lesson('Typing', 'Đúng giờ vào lớp', typing);
  await lesson('Video', 'Chào bạn mới', [
    { kind: 'Video', assetId: video, required: false },
    quiz('What do we learn every day?', 'English', 'French'),
  ]);
  const pair = (textEn, textVi, unit = 'Sentence') => ({
    kind: 'Translation',
    unit,
    textEn,
    textVi,
    required: true,
  });
  await lesson('Passage', 'Thư gửi Mai', [
    pair(
      'I am at school. I have two books.',
      'Tôi đang ở trường. Tôi có hai quyển sách.',
      'Paragraph'
    ),
  ]);
  await lesson(
    'News',
    'Thư viện mở cửa',
    [
      pair('The library opens today.', 'Thư viện mở cửa hôm nay.'),
      pair('Students can borrow books.', 'Học sinh có thể mượn sách.'),
    ],
    'AllRequired',
    { sourceName: 'Bản tin mẫu EStudy' }
  );
  await lesson('Grammar', 'Dùng is và are', [
    {
      kind: 'Document',
      required: false,
      markdown:
        '## Hiện tại đơn\nDùng **is** với he, she, it. Dùng **are** với you, we, they.',
    },
    quiz('They … in class.', 'are', 'is'),
  ]);
  await lesson(
    'Vocab',
    'Ship và sheep',
    [...cards, quiz('Which one is an animal?', 'sheep', 'ship')],
    'CardsOrQuiz'
  );
  await lesson('Pronounce', 'Phân biệt ship và sheep', samples, 'Manual');
}
