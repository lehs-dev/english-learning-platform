// Optional local teaching material. The application never imports this file.
import { randomUUID } from 'node:crypto';
import { pathToFileURL } from 'node:url';
import { request } from 'playwright';

const title = 'Thói quen mỗi ngày · Daily routines';
export async function publishRoutines(v2, v3) {
  if ((await v3('admin/editorial-topics')).items.some(x => x.title === title))
    throw Error(
      'Chủ đề Daily routines đã tồn tại. Kiểm tra các bản nháp trong Studio trước khi tiếp tục.'
    );
  const { topicId } = await v2(
    'admin/topics',
    { slug: 'demo-daily-routines', title, sortNo: 99 },
    201
  );
  const { unitId } = await v3('editor/knowledge', {
    kind: 'Grammar',
    label: 'Hiện tại đơn · Ngôi thứ ba số ít',
  });
  const lesson = async (module, name, block, mode, pattern) => {
    const { lessonId } = await v2('studio/lessons', { module }, 201);
    const base = 'studio/lessons/' + lessonId;
    const draft = await v2(
      base + '/drafts',
      {
        title: name,
        cefr: 'A1',
        minutes: 10,
        completionRule: 'AllRequired',
        topicIds: [topicId],
        blocks: [{ required: true, ...block }],
      },
      201
    );
    const path = '/versions/' + draft.versionId;
    const { stamp } = await v3(
      'editor/lessons/' + lessonId + path + '/knowledge',
      {
        position: 1,
        mode,
        unitId,
        relation: 'Target',
        errorPattern: pattern,
        expectedStamp: draft.stamp,
      }
    );
    await v2(base + path + '/publish', { expectedStamp: stamp });
    return lessonId;
  };
  const typing = await lesson(
    'Typing',
    'Buổi sáng của Mai',
    {
      kind: 'Typing',
      unit: 'Sentence',
      textVi: 'Cô ấy đi làm bằng xe buýt.',
      textEn: 'She goes to work by bus.',
      explanation: 'Chủ ngữ she đi với goes ở thì hiện tại đơn.',
    },
    'Typing',
    'She go to work by bus.'
  );
  const grammar = await lesson(
    'Grammar',
    'Chọn đúng dạng động từ',
    {
      kind: 'Quiz',
      textEn: 'My brother … to school at eight.',
      choices: [
        { label: 'go', isCorrect: false },
        { label: 'goes', isCorrect: true },
      ],
      explanation: 'My brother là ngôi thứ ba số ít.',
    },
    'Quiz'
  );
  const translate = await lesson(
    'Sentence',
    'Kể về một ngày của bạn',
    {
      kind: 'Translation',
      unit: 'Sentence',
      textVi: 'Anh ấy đọc sách mỗi tối.',
      textEn: 'He reads books every evening.',
      explanation: 'Với he, thêm s vào read.',
    },
    'ViEn',
    'He read books every evening.'
  );
  const practice = await lesson(
    'Typing',
    'Buổi chiều của Nam',
    {
      kind: 'Typing',
      unit: 'Sentence',
      textVi: 'Anh ấy chơi bóng đá sau giờ học.',
      textEn: 'He plays football after school.',
    },
    'Typing',
    'He play football after school.'
  );
  for (const kind of ['Level', 'Topic']) {
    const path = await v2(
      'admin/paths',
      {
        title: kind === 'Level' ? 'Bước đầu A1 · Thói quen mỗi ngày' : title,
        kind,
        code: 'daily-routines-' + kind.toLowerCase(),
        minLevel: 'A1',
        maxLevel: 'A1',
        ...(kind === 'Topic' ? { topicId } : {}),
        groups: [
          {
            title: 'Hiện tại đơn',
            items: (kind === 'Level'
              ? [typing]
              : [typing, grammar, translate, practice]
            ).map(lessonId => ({ lessonId })),
          },
        ],
      },
      201
    );
    await v2('admin/paths/' + path.pathId + '/publish', {
      pathKey: path.pathKey,
      expectedStamp: path.stamp,
    });
  }
  return { typing, grammar, translate, practice, unitId };
}

if (
  process.argv[1] &&
  import.meta.url === pathToFileURL(process.argv[1]).href
) {
  const { PlatformAdmin__Email: email, PlatformAdmin__Password: password } =
    process.env;
  const origin = new URL(
    process.env.ESTUDY_LOCAL_ORIGIN || 'http://127.0.0.1:5173'
  );
  if (
    !email ||
    !password ||
    !['localhost', '127.0.0.1'].includes(origin.hostname) ||
    origin.protocol !== 'http:'
  )
    throw Error(
      'Cần địa chỉ HTTP cục bộ và thông tin Admin của database demo.'
    );
  const api = await request.newContext({
    baseURL: origin.origin,
    maxRedirects: 0,
  });
  const call =
    version =>
    async (path, data, status = 200) => {
      const url = '/api/' + version + '/' + path;
      const response =
        data === undefined
          ? await api.get(url)
          : await api.post(url, {
              data,
              headers: {
                'Idempotency-Key': randomUUID(),
                'X-CSRF-TOKEN': (
                  await (await api.get('/api/v2/auth/csrf')).json()
                ).token,
              },
            });
      if (response.status() !== status)
        throw Error(path + ' · HTTP ' + response.status());
      return response.json();
    };
  try {
    const v2 = call('v2');
    await v2('auth/login', { email, password });
    if (process.argv.includes('--library')) {
      const { publishLibrary } = await import('./demo-library.mjs');
      await publishLibrary(v2, async (kind, name, buffer) => {
        const response = await api.post('/api/v2/studio/assets', {
          headers: { 'X-CSRF-TOKEN': (await v2('auth/csrf')).token },
          multipart: {
            kind,
            purpose: 'Lesson',
            file: {
              name,
              mimeType: kind === 'Audio' ? 'audio/wav' : 'video/mp4',
              buffer,
            },
          },
        });
        if (response.status() !== 202)
          throw Error(name + ' · HTTP ' + response.status());
        const asset = await response.json();
        if (asset.state !== 'Ready') throw Error(name + ' · ' + asset.state);
        return asset.assetId;
      });
    } else {
      const result = await publishRoutines(v2, call('v3'));
      console.log('Đã xuất bản bốn bài và hai lộ trình.', result);
    }
  } finally {
    await api.dispose();
  }
}
