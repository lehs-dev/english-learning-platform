import test from 'node:test';
import assert from 'node:assert/strict';
import { Readable } from 'node:stream';
import { EventEmitter } from 'node:events';
import { mockServer } from '../scripts/mock/server.mjs';
import {
  definitions,
  example,
  schema,
  uuid,
} from '../scripts/mock/contract.mjs';
import { routes } from '../scripts/routes.mjs';
import { zipSync, strToU8 } from 'fflate';
const credentials = example('A03', 'firstLesson', 0);
const success = new Set();
function client(server) {
  let cookie = '',
    token = '';
  async function call(id, body, path = {}, options = {}) {
    const op = definitions.find(x => x.id === id);
    const headers = {
      cookie,
      'x-csrf-token': token,
      'content-type': 'application/json',
    };
    if (routes[op.operationId].key)
      headers['idempotency-key'] = options.key ?? uuid();
    if (options.stamp) headers['if-match'] = '"' + options.stamp + '"';
    if (options.range) headers.range = options.range;
    let content = JSON.stringify(body);
    if (body?.file) {
      const form = new FormData();
      for (const [k, v] of Object.entries(body)) form.append(k, v);
      const req = new Request('http://localhost', {
        method: 'POST',
        body: form,
      });
      content = Buffer.from(await req.arrayBuffer());
      headers['content-type'] = req.headers.get('content-type');
    }
    const req = Object.assign(
      Readable.from(content ? [Buffer.from(content)] : []),
      {
        headers,
        method: op.method,
        url:
          op.path.replace(/\{(\w+)\}/g, (_, key) => path[key]) +
          '?' +
          new URLSearchParams(options.query),
      }
    );
    const res = new EventEmitter();
    let value, type, location;
    res.statusCode = 200;
    res.setHeader = (name, data) => {
      if (name === 'Set-Cookie') cookie = data.split(';')[0];
      if (name === 'Content-Type') type = data;
    };
    res.writeHead = (status, h) => {
      type = h['Content-Type'];
      res.statusCode = status;
      location = h.Location;
    };
    res.end = data => {
      value = type?.includes('json') ? JSON.parse(data) : data;
    };
    res.write = () => {};
    await server(req, res, () => assert.fail('unmatched ' + id));
    res.emit('close');
    const status = res.statusCode;
    assert(op.responses[status], id + ' returned undeclared ' + status);
    if (status >= 400) {
      assert(schema('Problem' + status)(value), id + ' invalid problem');
      assert.equal(value.code, options.error, id + ' returned ' + value.code);
    } else {
      assert(!options.error, id + ' expected ' + options.error);
      success.add(id);
    }
    if (options.status) assert.equal(status, options.status, id);
    if (id === 'A01') token = value.token;
    return value ?? location;
  }
  call.get = (id, path = {}, query = {}, options = {}) =>
    call(id, undefined, path, { query, ...options });
  call.login = async name => {
    await call('A01');
    const session = await call('A03', {
      ...credentials,
      email: name + '@example.test',
    });
    await call('A01');
    return session;
  };
  call.upload = (kind, purpose) =>
    call('T16', {
      kind,
      purpose,
      file: new File(['sample'], 'asset', {
        type: kind === 'Video' ? 'video/mp4' : 'image/png',
      }),
    });
  call.mail = async () => {
    let token;
    await server(
      { url: '/__mail', headers: { cookie } },
      {
        writeHead() {},
        end(html) {
          token = html.match(/#token=([^"]+)/)?.[1];
        },
      }
    );
    return token;
  };
  return call;
}
const bad = error => ({ error });
const check = example('P06', 'checkIn', 0);
const classId = '12';
test('K11 K22 K24 K32 K35 K41 • firstLesson requests, responses and replay', async () => {
  const api = client(mockServer());
  await api('A01');
  await api('A02', example('A02', 'firstLesson', 0));
  await api('A03', credentials);
  await api('A01');
  await api('L06', {}, {}, bad('account.email_unverified'));
  await api('A05', {});
  await api('A01');
  const token = example('A06', 'firstLesson', 0);
  await api('A06', token);
  await api('A06', token, {}, bad('auth.invalid_token'));
  assert.deepEqual(await api.login('linh'), example('A03'));
  assert.deepEqual(await api('A04'), example('A04', 'onboarding'));
  await api('L06', {}, {}, bad('learner.onboarding_required'));
  assert.deepEqual(await api('P12'), example('P12', 'options'));
  const plan = example('P07', 'onboarding', 0),
    opts = { key: uuid() };
  for (let i = 0; i < 2; i++)
    assert.deepEqual(
      await api('P07', plan, {}, opts),
      example('P07', 'firstLesson', 201)
    );
  await api(
    'P07',
    { ...plan, minutesPerDay: 31 },
    {},
    bad('planning.invalid_minutes')
  );
  assert.deepEqual(await api('A04'), example('A04'));
  assert.deepEqual(await api('P05'), example('P05'));
  await api('P06', { expectedDate: '2026-12-17' }, {}, bad('day.changed'));
  assert.deepEqual(await api('P06', check), example('P06'));
  assert.equal((await api('P06', check)).xpAwarded, 0);
  const lease = await api('L06', {});
  assert.deepEqual(lease, example('L06'));
  const r = await api('L01', example('L01', 'firstLesson', 0));
  assert.deepEqual(r, example('L01', 'started', 201));
  const path = { attemptId: r.attemptId };
  assert.deepEqual(await api('L02', undefined, path), example('L02'));
  assert.deepEqual(
    await api('L03', example('L03', 'answer', 0), path),
    example('L03', 'afterAnswer')
  );
  const key = uuid();
  for (let i = 0; i < 2; i++)
    assert.deepEqual(
      await api('L03', example('L03', 'firstLesson', 0), path, { key }),
      example('L03')
    );
  await api('L03', example('L03', 'answer', 0), path, {
    key,
    error: 'request.key_conflict',
  });
  assert.deepEqual(await api('P10'), example('P10'));
  await api('P09', { expectedStamp: 'plan-v1' }, { planId: '90' });
  await api('L08', { leaseId: lease.leaseId });
  await api('A05', {});
});
test('K12 K15 K16 K19 K20 K27 K28 K43 K47–49 K51 K52 K68 K71–73 • learner', async () => {
  const server = mockServer(),
    api = client(server),
    second = client(server);
  const me = await api.login('learner');
  await api('A09', { displayName: 'An', expectedStamp: me.stamp });
  const { preferences } = await api('A10');
  await api('A11', { expectedStamp: preferences.stamp, inRanking: false });
  for (const period of ['Week', 'Month'])
    assert(!(await api.get('P11', {}, { period })).items.some(r => r.isMe));
  for (const id of ['P01', 'P02', 'P04', 'P08', 'L05', 'V02', 'V03', 'V07'])
    await api(id);
  await api.get('P03', { pathId: '25' });
  await api.get('V15', { pathId: '25' });
  await api.get('V04', { affixId: '1' });
  await api.get('V05', {}, { accent: 'US' });
  await api.get('V06', { assetId: '6001' });
  for (const [q, direction] of [
    ['set', 'EnVi'],
    ['đặt', 'ViEn'],
  ])
    assert.equal(
      (await api.get('V01', {}, { q, direction })).items[0].wordId,
      '51'
    );
  assert.deepEqual(
    await api.get('V14', { wordId: '51' }),
    example('V14', 'dictionary')
  );
  const { deckId } = await api('V08', { title: 'Ôn' });
  const c = await api('V10', { wordId: '51' }, { deckId });
  const paused = await api(
    'V13',
    { isPaused: true, expectedStamp: c.stamp },
    { cardId: c.cardId }
  );
  await api(
    'V11',
    undefined,
    { deckId, cardId: c.cardId },
    { stamp: c.stamp, error: 'resource.changed', status: 412 }
  );
  await api(
    'V11',
    undefined,
    { deckId, cardId: c.cardId },
    { stamp: paused.stamp }
  );
  const { items } = await api('V09');
  await api('L06', {});
  const review = { expectedStamp: items[1].stamp, rating: 'Good' },
    opt = { key: uuid() };
  for (let i = 0; i < 2; i++)
    assert.equal(
      (await api('V12', review, { cardId: '81' }, opt)).xpAwarded,
      2
    );
  const cards = (await api('V09')).items;
  assert.deepEqual(cards[0], items[0]);
  const remove = ({ cardId, deckId, stamp }, options) =>
    api('V11', undefined, { cardId, deckId }, { stamp, ...options });
  await remove(cards[0]);
  await remove(cards[1], bad('deck.last_card_confirmation_required'));
  await remove(cards[1], { query: { confirmLastCard: true } });
  await api(
    'L01',
    { lessonId: '42', mode: 'Dictation' },
    {},
    bad('learning.invalid_mode')
  );
  for (const [lessonId, mode, answerText, expected] of [
    ['43', 'Typing', 'im fine', false],
    ['43', 'Typing', "i'm fine", true],
    ['47', 'ViEn', 'Today, the library opens.', false],
    ['47', 'EnVi', 'Thư viện mở cửa hôm nay.', true],
    ['46', 'ListenSpeak'],
    ['49', 'Read'],
    ['9007199254740993', 'Standard'],
  ]) {
    let r = await api('L01', { lessonId, mode });
    assert.equal(r.lessonId, lessonId);
    const path = { attemptId: r.attemptId };
    const v = await api.get('L02', path);
    if (answerText) {
      const x = v.blocks[0];
      assert.equal(x.solution, null);
      r = await api(
        'L03',
        {
          kind: 'Answer',
          answerText,
          blockId: x.blockId,
          expectedStamp: r.stamp,
        },
        path
      );
      assert.equal(r.isCorrect, expected);
      if (expected === false && mode === 'Typing')
        assert.equal(r.solution, "I'm fine.");
    } else if (mode === 'Read') {
      assert.equal(v.countsForStudy, false);
      assert(v.blocks.every(b => b.textVi && b.textEn));
    }
    assert(r.canComplete);
    await api('L03', { kind: 'Complete', expectedStamp: r.stamp }, path);
  }
  await second.login('learner');
  const { transferToken } = await second(
    'L06',
    {},
    {},
    bad('learning.device_in_use')
  );
  await api('L06', {});
  await second('L07', { transferToken });
  await api('L01', { lessonId: '42' }, {}, bad('platform.forbidden'));
});
test('K03–06 K29–31 K56 K58 K59 K82 K83 • class access, manual credit and replies', async () => {
  const server = mockServer(),
    t = client(server),
    s = client(server);
  const teacher = await t.login('teacher'),
    me = await s.login('learner');
  await s('C01');
  await s.get('C02', { teacherId: teacher.userId });
  await s('C03');
  const path = { classId };
  await s.get('C04', path);
  await s(
    'C05',
    { code: 'oops' },
    { classId: '13' },
    bad('class.invalid_join_code')
  );
  await s('C05', { code: 'ESTUDY' }, { classId: '13' });
  const pending = await s('C05', {}, { classId: '14' }, { status: 202 });
  await s.get('C08', { classId: '14' }, {}, bad('content.not_found'));
  await t.get('T20', { classId: '14' });
  await t(
    'T10',
    { expectedStamp: pending.stamp, action: 'Approve' },
    { classId: '14', learnerId: me.userId }
  );
  const e = await s('C05', {}, path);
  await s('C06');
  const c = (await t('T03')).items[0];
  await t('T07', { gate: 'Closed', expectedStamp: c.stamp }, path);
  const last = (await s.get('C08', path)).lessons.at(-1);
  await s('L06', {});
  const start = { lessonId: last.lessonId };
  const opened = await s('L01', start);
  const attempt = { attemptId: opened.attemptId };
  const { blocks } = await s.get('L02', attempt);
  const file = { ...attempt, assetId: blocks[1].assetId };
  assert.equal(
    (await s.get('L04', file, {}, { range: 'bytes=0-19', status: 206 })).length,
    20
  );
  const after = await s(
    'L03',
    {
      kind: 'Navigate',
      expectedStamp: opened.stamp,
      blockId: blocks.at(-1).blockId,
    },
    attempt
  );
  assert.equal(after.state, 'Active');
  const opt = { key: uuid() },
    complete = { kind: 'Complete', expectedStamp: after.stamp };
  for (let i = 0; i < 2; i++)
    assert.equal((await s('L03', complete, attempt, opt)).xpAwarded, 0);
  assert.equal((await s.get('C08', path)).percent, 25);
  assert.equal((await t.get('T09', path)).items[0].progressPct, 25);
  const target = { ...path, ...start };
  const question = await s('C10', example('C10', 'question', 0), target);
  assert.equal((await t('T18')).unansweredCount, 1);
  const answer = await t(
    'C10',
    { body: 'Đã trả lời', parentId: question.commentId },
    target
  );
  assert.equal((await t('T18')).unansweredCount, 0);
  const comment = { ...target, commentId: question.commentId };
  const edit = await s(
    'C12',
    { body: 'Câu mới', expectedStamp: question.stamp },
    comment
  );
  await t('C11', { reason: 'Kiểm duyệt', expectedStamp: edit.stamp }, comment);
  await t(
    'C13',
    undefined,
    { ...target, commentId: answer.commentId },
    { stamp: answer.stamp }
  );
  assert((await s.get('C09', target)).items.every(x => x.body === null));
  await s(
    'C07',
    {
      enrollmentId: e.enrollmentId,
      expectedStamp: e.stamp,
      confirmProgressReset: true,
    },
    path
  );
  await s.get('L04', file, {}, bad('content.not_found'));
  await s('L03', complete, attempt, { ...opt, error: 'content.not_found' });
  await s('C10', { body: 'Không thể gửi' }, target, bad('platform.forbidden'));
  const current = (await t('T03')).items[0];
  await t('T07', { gate: 'Open', expectedStamp: current.stamp }, path);
  const again = await s('C05', {}, path);
  assert.notEqual(again.enrollmentId, e.enrollmentId);
  assert.equal((await s.get('C08', path)).percent, 0);
});
test('K02 K33 K53–55 K60 K61 K84 • teacher and administration', async () => {
  const server = mockServer(),
    t = client(server),
    a = client(server),
    s = client(server);
  await t.login('teacher');
  const admin = await a.login('admin'),
    user = await s.login('learner');
  const image = await s.upload('Image', 'Credential');
  await s('T01');
  const app = await s('T02', {
    expectedStamp: null,
    bio: 'Xin chào',
    education: 'Đại học',
    credentialAssetIds: [image.assetId],
  });
  await a('M01');
  await a.get('T22', { userId: user.userId, assetId: image.assetId });
  await a(
    'M02',
    { decision: 'Approve', expectedStamp: app.stamp },
    { userId: user.userId }
  );
  await s.get('A04', {}, {}, bad('session.expired'));
  assert.equal((await s.login('learner')).nextStep, 'Teach');
  const draft = await t('T04', {
    title: 'Lớp 1',
    description: '',
    minLevel: 'A1',
    maxLevel: 'B1',
    topicId: '4',
    joinMode: 'Code',
  });
  const path = { classId: draft.classId };
  let cls = await t(
    'T05',
    { title: 'Lớp mới', expectedStamp: draft.stamp },
    path
  );
  await t('T08', { title: 'Mở đầu', sortNo: 1 }, path);
  let first;
  for (const decision of ['ReturnForRevision', 'Approve']) {
    const r = await t('T06', { expectedStamp: cls.stamp }, path);
    first ??= r;
    assert.equal((await a('M15')).pendingClassReviews, 1);
    await a(
      'M04',
      { decision, reason: 'Kiểm tra', expectedStamp: r.stamp },
      { ...path, reviewId: r.reviewId }
    );
    cls = (await t('T03')).items.find(c => c.classId === path.classId);
  }
  assert.equal((await a('M03')).items.filter(r => r.isCurrent).length, 1);
  assert.equal(cls.gate, 'Closed');
  await a(
    'M04',
    { decision: 'Approve', expectedStamp: first.stamp },
    { ...path, reviewId: first.reviewId },
    bad('resource.invalid_state')
  );
  const code = await t('T21', { expectedStamp: cls.stamp }, path);
  await a(
    'M05',
    { hidden: true, expectedStamp: code.stamp, reason: 'Rà soát' },
    path
  );
  const asset = await t.upload('Video', 'Lesson');
  await t.get('T17', { assetId: asset.assetId });
  const l = await t('T11', { module: 'Class', classId });
  const input = example('T12', 'document', 0);
  input.blocks.push({ kind: 'Video', assetId: asset.assetId, required: false });
  const lp = { lessonId: l.lessonId };
  const v = await t('T12', input, lp),
    vp = { ...lp, versionId: v.versionId };
  const update = { ...input, expectedStamp: v.stamp };
  const saved = await t('T13', update, vp);
  await t('T13', update, vp, bad('resource.changed'));
  assert.deepEqual((await t.get('T14', vp)).draft, input);
  const live = await t('T15', { expectedStamp: saved.stamp }, vp);
  const published = (await t.get('T19', {}, { classId })).items.find(
    x => x.lessonId === l.lessonId
  );
  await a(
    'M06',
    { expectedStamp: published.stamp, visibility: 'Hidden', reason: 'Ẩn' },
    lp
  );
  await a('M07', { expectedStamp: live.stamp, reason: 'Gỡ' }, vp);
  await a('M18', { reason: 'Chặn' }, { assetId: asset.assetId });
  await a('M19', {
    email: 'new@example.test',
    handle: 'new',
    displayName: 'New',
    education: 'Đại học',
    bio: 'Giảng viên',
  });
  const accounts = await a('M10');
  const other = accounts.items.find(x => x.handle === 'new');
  await a(
    'M11',
    { state: 'Suspended', reason: 'Nội bộ', expectedStamp: other.stamp },
    { userId: other.userId }
  );
  await a('M13');
  const permissions = (await a('M12')).assignablePermissions;
  const g = await a('M20', { name: 'Nhóm', permissions });
  await a(
    'M21',
    {
      name: 'Thống kê',
      permissions: ['admin.access', 'analytics.read'],
      expectedStamp: g.stamp,
    },
    { groupId: g.groupId }
  );
  await a(
    'M22',
    { groupIds: [g.groupId], expectedStamp: admin.stamp },
    { userId: admin.userId }
  );
  const d = await a('M15');
  assert.equal(d.pendingTeacherApplications, null);
  assert.equal(d.learning.from, '2026-12-01');
  await a.get('M01', {}, {}, bad('platform.forbidden'));
});
test('K17 K34 K62 K63 K79 • message authorization and receipts', async () => {
  const server = mockServer(),
    t = client(server),
    s = client(server);
  const teacher = await t.login('teacher'),
    student = await s.login('learner');
  const path = { otherId: teacher.userId },
    recipient = { otherId: student.userId };
  for (const q of ['@teacher', teacher.publicCode])
    assert.equal(
      (await s.get('S01', {}, { q })).items[0].userId,
      teacher.userId
    );
  await s.get('S06', path, {}, bad('platform.forbidden'));
  const pending = await s('S03', {}, path);
  await s('S02');
  const friends = await t(
    'S04',
    { action: 'Accept', expectedStamp: pending.stamp },
    recipient
  );
  const key = uuid();
  await s('S11');
  for (let i = 0; i < 2; i++)
    assert.equal(
      (await s('S07', example('S07', 'send', 0), path, { key })).clientId,
      key
    );
  assert.equal((await t.get('S06', recipient)).items.length, 1);
  const note = (await t('S09')).items[0];
  await t('S10', {}, { notificationId: note.notificationId });
  let rel = friends;
  for (const action of ['Unfriend', 'Block', 'Unblock']) {
    rel = await s('S04', { action, expectedStamp: rel.stamp }, path);
    assert.equal((await s('S05')).items.length, 0);
    await s('S07', example('S07', 'send', 0), path, {
      key,
      error: 'platform.forbidden',
    });
  }
});

test('K23 K35 K77 • one-use email links, Google onboarding and collision', async () => {
  for (const collision of [false, true]) {
    const server = mockServer(),
      api = client(server);
    await api('A01');
    const email = 'google@example.test';
    if (collision) {
      await api('A02', { ...example('A02', 'firstLesson', 0), email });
      await api('A14', { email });
    }
    const redirect = await api('A12');
    const query = Object.fromEntries(
      new URL(redirect, 'http://localhost').searchParams
    );
    assert.equal(
      await api.get('A13', {}, query),
      collision ? '/auth/google/verify-account' : '/auth/google/register'
    );
    if (collision) {
      const old = await api.login('google');
      assert.equal((await api('A15', {})).userId, old.userId);
    } else {
      assert.equal(
        (await api('A16', { handle: 'google', displayName: 'G' })).nextStep,
        'Onboarding'
      );
    }
    await api('A01');
    await api('A05', {});
    await api('A01');
    await api('A07', { email: 'nobody@example.test' }, {}, { status: 202 });
    await api('A07', { email }, {}, { status: 202 });
    const token = await api.mail();
    const reset = { token, password: 'test-password' };
    await api('A08', reset);
    await api('A08', reset, {}, bad('auth.invalid_token'));
  }
});
function workbook() {
  const files = {
    'xl/workbook.xml':
      '<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Oxford" sheetId="1" r:id="rId1"/></sheets></workbook>',
    'xl/_rels/workbook.xml.rels':
      '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>',
    'xl/worksheets/sheet1.xml':
      '<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData><row r="1"><c r="A1"><v>1</v></c><c r="B1" t="inlineStr"><is><t>set</t></is></c><c r="D1" t="inlineStr"><is><t>verb</t></is></c><c r="E1" t="inlineStr"><is><t>B1</t></is></c></row></sheetData></worksheet>',
  };
  return new File(
    [
      zipSync(
        Object.fromEntries(
          Object.entries(files).map(([k, v]) => [k, strToU8(v)])
        )
      ),
    ],
    'oxford.xlsx',
    {
      type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
    }
  );
}
test('K50 K74 K81 • XLSX approval precedes publication, settings and reversal', async () => {
  const server = mockServer(),
    a = client(server),
    s = client(server);
  await a.login('admin');
  await s.login('learner');
  const settings = await a('M25');
  await a('M26', {
    minutesPerDayOptions: [15, 30],
    expectedStamp: settings.stamp,
  });
  assert.equal((await s('P05')).plan.dailyMinutes, 30);
  const t = await a('M16', { title: 'Thời gian', slug: 'time', sortNo: 1 });
  await a('M17', { parentId: '4', sortNo: 2 }, { topicId: t.topicId });
  const { importId } = await a('M27', {
    file: workbook(),
    collection: 'Oxford3000',
  });
  const r = (await a.get('M28', { importId })).items[0];
  const item = { wordId: '51', level: 'B1', topicIds: ['4'] };
  const p = await a('M08', {
    code: 'test',
    title: 'Oxford',
    minLevel: 'A1',
    maxLevel: 'B1',
    kind: 'Vocabulary',
    groups: [{ title: 'Bài', items: [{ lessonId: '44' }] }],
    vocabularyItems: [{ ...item, lessonIds: ['44'] }],
  });
  const publish = { expectedStamp: p.stamp, pathKey: p.pathKey };
  await a('M09', publish, { pathId: p.pathId }, bad('validation.failed'));
  await a(
    'M29',
    { ...item, expectedStamp: r.stamp, decision: 'Approve' },
    { importId, rowId: r.rowId }
  );
  assert.equal(
    (await a('M09', publish, { pathId: p.pathId })).vocabulary.wordCount,
    1
  );
  const entry = (await s('P06', check)).grants[0];
  await a('M14', { reason: 'Rà soát' }, { grantId: entry.eventId });
  assert.equal((await s('P10')).totalXp, 0);
});
test('Each frozen operation has a successful mock exchange', () => {
  assert.deepEqual(
    definitions.map(o => o.id).filter(id => !success.has(id)),
    []
  );
});
