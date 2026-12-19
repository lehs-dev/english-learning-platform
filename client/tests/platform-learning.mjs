import Ajv from 'ajv/dist/2020.js';
import { readFileSync } from 'node:fs';
import { publishRoutines } from '../scripts/daily-routines.mjs';
import { definitions, validate, schema } from '../scripts/mock/contract.mjs';
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
export async function firstLesson({
  browser,
  origin,
  page,
  email,
  password,
  adminPassword,
  letters,
  seen,
}) {
  const contract3 = JSON.parse(
    readFileSync(
      new URL('../../contracts/EStudy.Api.v3.json', import.meta.url),
      'utf8'
    )
  );
  const ajv = new Ajv({ strict: false });
  const covered = new Set();
  const validateExtra = (path, method, response) => {
    const operation = Object.entries(contract3.paths).find(([route]) =>
      new RegExp('^' + route.replace(/\{\w+\}/g, '[0-9]+') + '$').test(
        '/api/v3/' + path.split('?')[0]
      )
    )?.[1][method];
    assert.ok(operation, path);
    const validate = ajv.compile(
      operation.responses['200'].content['application/json'].schema
    );
    assert(
      validate(response),
      operation.operationId + ' ' + ajv.errorsText(validate.errors)
    );
    covered.add(operation.operationId);
  };
  const extra = async (ctx, path, data, status = 200, key = randomUUID()) => {
    const url = origin + '/api/v3/' + path;
    const token = (
      await (await ctx.request.get(origin + '/api/v2/auth/csrf')).json()
    ).token;
    const r =
      data === undefined
        ? await ctx.request.get(url)
        : await ctx.request.post(url, {
            data,
            headers: { 'X-CSRF-TOKEN': token, 'Idempotency-Key': key },
          });
    assert.equal(
      r.status(),
      status,
      path + ' ' + (await r.text()).slice(0, 150)
    );
    const response = await r.json();
    if (status === 200)
      validateExtra(path, data === undefined ? 'get' : 'post', response);
    return response;
  };
  const violations = [];
  const admin = await browser.newContext(),
    other = await browser.newContext();
  const api =
    ctx =>
    async (path, data, status = 200, key = randomUUID(), method = 'POST') => {
      const url = origin + '/api/v2/';
      let res;
      if (data === undefined) res = await ctx.request.get(url + path);
      else {
        const { token } = await (
          await ctx.request.get(url + 'auth/csrf')
        ).json();
        res = await ctx.request.fetch(url + path, {
          method,
          data: method === 'DELETE' ? undefined : data,
          headers: {
            ...(method === 'DELETE'
              ? { 'If-Match': '"' + data.stamp + '"' }
              : {}),
            'X-CSRF-TOKEN': token,
            'Idempotency-Key': key,
          },
        });
      }
      const body = res.headers()['content-type']?.includes('json')
        ? await res.json()
        : undefined;
      assert.equal(
        res.status(),
        status,
        path + ' ' + body?.code + ' ' + body?.title
      );
      const op = definitions.find(
        o =>
          o.method === (data === undefined ? 'GET' : method) &&
          o.match.test('/api/v2/' + path.split('?')[0])
      );
      try {
        if (status >= 400) {
          assert(op.responses[status]);
          const test = schema('Problem' + status);
          assert(test(body), op.operationId + JSON.stringify(test.errors));
        } else validate(op, status, body);
        if (res.ok() || ['A12', 'A15', 'A16'].includes(op.id)) seen.add(op.id);
      } catch (e) {
        violations.push(e.message);
        console.error('CONTRACT', e.message);
      }
      console.log(status, path);
      return body;
    };
  const staff = api(admin),
    learn = api(page),
    transfer = api(other);
  await staff('auth/login', {
    email: 'bootstrap@example.test',
    password: adminPassword,
  });
  await learn('auth/google/start', undefined, 503);
  assert.equal(
    (
      await page.request.get(
        origin + '/api/v2/auth/google/callback?error=access_denied',
        { maxRedirects: 0 }
      )
    ).headers().location,
    '/auth/error'
  );
  seen.add('A13');
  await learn(
    'auth/google/register',
    { handle: 'pending', displayName: 'New user' },
    409
  );
  await learn('auth/google/link', {}, 409);
  const group = await staff(
    'admin/permission-groups',
    { name: 'Analytics', permissions: ['admin.access', 'analytics.read'] },
    201
  );
  await staff(
    'admin/permission-groups/' + group.groupId,
    {
      name: 'Metrics',
      permissions: ['admin.access'],
      expectedStamp: group.stamp,
    },
    200,
    randomUUID(),
    'PUT'
  );
  assert.equal((await staff('admin/permissions')).groups.length, 2);
  const inviteBody = {
    email: 'second@example.test',
    handle: 'other-admin',
    displayName: 'Second admin',
    groupId: group.groupId,
  };
  await extra(admin, 'admin/invitations', inviteBody);
  const pending = (await extra(admin, 'admin/invitations')).items[0];
  const acceptToken = () =>
    Buffer.from(letters.at(-1).split('\n\n').slice(1).join('\n'), 'base64')
      .toString()
      .match(/invite-[A-F0-9]{64}/)[0];
  const cancelled = acceptToken();
  await extra(admin, 'admin/invitations/' + pending.id + '/revoke', {});
  await extra(other, 'invitations/accept', { token: cancelled, password }, 422);
  await extra(admin, 'admin/invitations', inviteBody);
  const secret = acceptToken();
  await extra(other, 'invitations/accept', { token: secret, password });
  await extra(other, 'invitations/accept', { token: secret, password }, 422);
  const admins = (await staff('admin/accounts')).items;
  const root = admins.find(a => a.handle === 'admin');
  const colleague = admins.find(a => a.handle === 'other-admin');
  assert.deepEqual(colleague.groupIds, [group.groupId]);
  const assigned = await staff(
    'admin/accounts/' + colleague.userId + '/permission-groups',
    { groupIds: [group.groupId], expectedStamp: colleague.stamp },
    200,
    randomUUID(),
    'PUT'
  );
  assert.deepEqual(assigned.groupIds, [group.groupId]);
  assert.notEqual(assigned.stamp, colleague.stamp);
  await staff(
    'admin/accounts/' + root.userId + '/permission-groups',
    { groupIds: [group.groupId], expectedStamp: root.stamp },
    403,
    randomUUID(),
    'PUT'
  );
  await staff('admin/audit');
  await staff('admin/dashboard');
  await staff('admin/teacher-applications');
  const settings = await staff('admin/planning-options');
  await staff(
    'admin/planning-options',
    { minutesPerDayOptions: [30, 60, 120], expectedStamp: settings.stamp },
    200,
    randomUUID(),
    'PUT'
  );
  await learn('auth/forgot-password', { email }, 202);
  await learn('classes');
  const setup = { currentLevel: 'A2', targetLevel: 'B1', minutesPerDay: 30 };
  assert.equal(
    (await learn('me/plans', setup, 422)).code,
    'planning.no_matching_path'
  );
  assert.equal((await learn('me')).nextStep, 'Onboarding');
  const { lessonId } = await staff('studio/lessons', { module: 'Typing' }, 201);
  const draft = await staff(
    'studio/lessons/' + lessonId + '/drafts',
    {
      title: 'Asking for directions',
      minutes: 30,
      cefr: 'B1',
      completionRule: 'AllRequired',
      topicIds: [],
      blocks: [
        {
          kind: 'Typing',
          unit: 'Sentence',
          required: true,
          textEn: 'Where is the station?',
          textVi: 'Nhà ga ở đâu?',
        },
      ],
    },
    201
  );
  const unit = await extra(admin, 'editor/knowledge', {
    kind: 'Phrase',
    label: 'Asking for directions',
  });
  const mappings =
    'editor/lessons/' +
    lessonId +
    '/versions/' +
    draft.versionId +
    '/knowledge';
  const binding = {
    position: 1,
    unitId: unit.unitId,
    expectedStamp: draft.stamp,
    mode: 'Typing',
    relation: 'Target',
    errorPattern: 'Where station?',
  };
  const assignedSkill = await extra(admin, mappings, binding);
  await extra(admin, mappings, binding, 409);
  assert.equal((await extra(admin, mappings)).items[0].unitId, unit.unitId);
  await staff(
    'studio/lessons/' + lessonId + '/versions/' + draft.versionId + '/publish',
    { expectedStamp: assignedSkill.stamp }
  );
  const path = await staff(
    'admin/paths',
    {
      title: 'Directions',
      kind: 'Level',
      code: 'directions',
      minLevel: 'A2',
      maxLevel: 'B1',
      groups: [{ title: 'First day', items: [{ lessonId }] }],
    },
    201
  );
  const inbox = await extra(admin, 'admin/path-drafts');
  assert.equal(inbox.items[0].pathId, path.pathId);
  assert.equal(inbox.items[0].groups[0].items[0].lessonId, lessonId);
  await staff('admin/paths/' + path.pathId + '/publish', {
    pathKey: path.pathKey,
    expectedStamp: path.stamp,
  });
  assert.deepEqual((await learn('me/planning-options')).targetsByLevel.A2, [
    'B1',
  ]);
  // The browser uses the real generated client. Replays below use its exact request key.
  const action = async (path, trigger, expected) => {
    const [response] = await Promise.all([
      page.waitForResponse(
        r =>
          r.request().method() === 'POST' &&
          r.url() === origin + '/api/v2/' + path
      ),
      trigger(),
    ]);
    const result = await response.json();
    assert.equal(response.status(), expected, path + ' ' + result.code);
    validate(
      definitions.find(
        o => o.method === 'POST' && o.match.test('/api/v2/' + path)
      ),
      expected,
      result
    );
    return { result, request: response.request() };
  };
  const click = name => page.getByRole('button', { name, exact: true }).click();
  await page.reload();
  await page.getByLabel('Trình độ hiện tại').selectOption('A2');
  await page.getByLabel('Trình độ mục tiêu').selectOption('B1');
  await page.locator('select[name=minutes]').selectOption('30');
  const { result: plan, request: create } = await action(
    'me/plans',
    () => click('Bắt đầu học'),
    201
  );
  const planKey = create.headers()['idempotency-key'];
  assert.deepEqual(create.postDataJSON(), setup);
  await page.getByText('Học ngay').first().waitFor();
  assert.deepEqual(await learn('me/plans', setup, 201, planKey), plan);
  assert.equal(
    (await learn('me/plans', { ...setup, minutesPerDay: 60 }, 409, planKey))
      .code,
    'request.key_conflict'
  );
  assert.equal((await learn('me')).nextStep, 'Learn');
  assert.equal(
    (await learn('lessons?module=Typing')).items[0].lessonId,
    lessonId
  );
  assert.equal((await learn('paths')).items[0].pathId, path.pathId);
  assert.equal(
    (await learn('paths/' + path.pathId)).groups[0].items[0].lesson.lessonId,
    lessonId
  );
  await learn('topics');
  await staff('studio/lessons');
  await staff('studio/lessons/' + lessonId + '/versions/' + draft.versionId);
  await learn('leaderboard?period=Week');
  const pref = (await learn('me/preferences')).preferences;
  await learn(
    'me/preferences',
    { accent: 'UK', expectedStamp: pref.stamp },
    200,
    randomUUID(),
    'PATCH'
  );
  const user = await learn('me');
  await learn(
    'me',
    { displayName: 'Linh B', expectedStamp: user.stamp },
    200,
    randomUUID(),
    'PATCH'
  );
  const station = (await learn('dictionary?q=station')).items[0];
  const entry = await learn('dictionary/words/' + station.wordId);
  assert.equal(entry.headword, 'station');
  const sound = await page.request.get(
    origin + '/api/v2/dictionary/audio/' + entry.audioUsId
  );
  assert.equal(sound.status(), 200);
  assert.equal(sound.headers()['content-type'], 'audio/wav');
  assert.equal((await sound.body()).subarray(0, 4).toString(), 'RIFF');
  seen.add('V06');
  await learn('dictionary/irregular-verbs');
  await learn('dictionary/affixes');
  await learn('dictionary/affixes/1/words');
  await learn('dictionary/audio/123', undefined, 404);
  await learn('sounds?accent=US');
  const deck = await learn('me/decks', { title: 'Travel' }, 201);
  const source = (
    await extra(admin, 'editor/sources?kind=Sense&q=station')
  ).items.find(x => x.sourceId === entry.groups[0].senses[0].senseId);
  const sense = await extra(admin, 'editor/knowledge', {
    kind: 'Sense',
    sourceId: source.sourceId,
    label: 'Station · nhà ga',
  });
  const card = await learn(
    'me/decks/' + deck.deckId + '/cards',
    { wordId: station.wordId },
    201
  );
  assert.equal((await learn('me/decks')).items[0].cardCount, 1);
  await learn(
    'me/cards/' + card.cardId,
    { isPaused: true, expectedStamp: card.stamp },
    200,
    randomUUID(),
    'PATCH'
  );
  assert.equal((await learn('me/cards')).items[0].isPaused, true);
  await learn('people?q=@nobody');
  await learn('me/friendships');
  await learn('me/conversations');
  await learn('me/notifications');
  const day = await learn('me/day');
  assert.equal(day.tasks[0].lessonId, lessonId);
  assert.equal(
    (await learn('me/check-ins', { expectedDate: '2001-01-01' }, 409)).code,
    'day.changed'
  );
  const check = { expectedDate: day.studyDate };
  const checks = await Promise.all([
    learn('me/check-ins', check),
    learn('me/check-ins', check),
  ]);
  assert.deepEqual(checks.map(x => x.xpAwarded).sort(), [0, 15]);
  const { result: started, request: begin } = await action(
    'attempts',
    () => page.getByText('Học ngay').first().click(),
    201
  );
  const start = begin.postDataJSON();
  assert.equal(start.lessonId, lessonId);
  assert.equal(start.studyTaskId, day.tasks[0].studyTaskId);
  await page.getByText('Nhà ga ở đâu?').first().waitFor();
  await page.evaluate(id => {
    location.hash = '#/study/' + id;
  }, lessonId);
  await click('Tiếp tục lượt cũ');
  await page.getByText('Nhà ga ở đâu?').first().waitFor();
  const url = 'attempts/' + started.attemptId;
  const view = await learn(url);
  assert.equal(view.blocks[0].textEn, null);
  assert.equal(view.blocks[0].solution, null);
  const answer = {
    kind: 'Answer',
    answerText: 'Where is the station?',
    blockId: view.blocks[0].blockId,
    expectedStamp: started.stamp,
  };
  await page.getByLabel('Câu trả lời').first().fill(answer.answerText);
  const { result: correct, request: submission } = await action(
    url + '/actions',
    () => click('Nộp câu'),
    200
  );
  assert.deepEqual(submission.postDataJSON(), answer);
  await page.getByText('Chính xác!').first().waitFor();
  assert.equal(correct.isCorrect, true);
  assert.equal(correct.canComplete, true);
  assert.equal(
    (await learn(url + '/actions', answer, 409)).code,
    'resource.changed'
  );
  const finish = { kind: 'Complete', expectedStamp: correct.stamp };
  const duplicate = page
    .waitForRequest(
      r =>
        r.url() === origin + '/api/v2/' + url + '/actions' &&
        r.method() === 'POST'
    )
    .then(request =>
      learn(
        url + '/actions',
        request.postDataJSON(),
        200,
        request.headers()['idempotency-key']
      )
    );
  const [{ result: a, request: complete }, b] = await Promise.all([
    action(url + '/actions', () => click('Hoàn thành'), 200),
    duplicate,
  ]);
  assert.deepEqual(complete.postDataJSON(), finish);
  await page.getByText('95 XP · Cấp 1').first().waitFor();
  if (process.env.ESTUDY_SHOTS)
    await page.screenshot({
      path: '/tmp/estudy-real-95xp.png',
      fullPage: true,
    });
  const recorded = (await extra(page, 'me/knowledge')).items;
  assert.equal(recorded.length, 1);
  assert.equal(recorded[0].unitId, unit.unitId);
  assert.equal(recorded[0].correct, 1);
  assert.equal(recorded[0].stage, 'Consolidate');
  await page.getByRole('link', { name: 'Kiến thức của tôi →' }).click();
  await page
    .getByRole('heading', { name: 'Asking for directions' })
    .first()
    .waitFor();
  if (process.env.ESTUDY_SHOTS) {
    const original = page.viewportSize();
    for (const width of [1892, 1280, 390]) {
      await page.setViewportSize({ width, height: width === 1892 ? 944 : 860 });
      await page.screenshot({
        path: '/tmp/estudy-knowledge-' + width + '.png',
        fullPage: true,
      });
      assert.equal(
        await page.evaluate(
          () => document.documentElement.scrollWidth <= innerWidth
        ),
        true
      );
    }
    if (original) await page.setViewportSize(original);
  }
  console.log('PASS plan, answer, completion and 95 XP in Chromium');
  await page.goto(origin + '/#/');
  assert.deepEqual(a, b);
  assert.equal(a.completedTaskId, start.studyTaskId);
  assert.equal(a.xpAwarded, 80);
  assert.equal((await learn(url)).attempt.xpAwarded, 80);
  assert.deepEqual(a.grants.map(g => g.points).sort(), [10, 20, 50]);
  const xp = await learn('me/xp');
  assert.equal(xp.totalXp, 95);
  assert.equal(xp.levelNo, 1);
  assert.equal(xp.entries.length, 4);
  assert.equal((await learn('me/tasks')).percent, 100);
  assert.equal((await learn('me/lesson-progress')).items[0].lessonId, lessonId);
  assert.equal((await learn('me/day')).dailyPlanAwarded, true);
  for (const intent of ['Study', 'Test']) {
    const opened = await learn(
      'attempts',
      { lessonId, mode: 'Typing', intent },
      201
    );
    const item = 'attempts/' + opened.attemptId;
    const submit = item + '/actions';
    const data = {
      blockId: view.blocks[0].blockId,
      expectedStamp: opened.stamp,
    };
    assert.equal(
      (
        await learn(
          submit,
          { kind: 'Complete', expectedStamp: opened.stamp },
          422
        )
      ).code,
      'learning.incomplete'
    );
    if (intent === 'Test')
      await learn(submit, { ...data, kind: 'Reveal' }, 422);
    if (intent === 'Study') {
      const help = await learn(submit, { ...data, kind: 'Hint' });
      assert.ok(help.feedback);
      assert.equal(help.solution, null);
      data.expectedStamp = help.stamp;
      assert.equal((await learn(item)).blocks[0].hint, help.feedback);
    } else await learn(submit, { ...data, kind: 'Hint' }, 422);
    const wrong = await learn(submit, {
      ...data,
      kind: 'Answer',
      answerText: intent === 'Test' ? 'Where station?' : 'Wrong answer.',
    });
    assert.equal(wrong.isCorrect, intent === 'Test' ? null : false);
    assert.equal(wrong.solution, intent === 'Test' ? null : answer.answerText);
    assert.equal((await learn(item)).blocks[0].solution, wrong.solution);
    if (intent === 'Test') {
      const hidden = await extra(page, 'me/knowledge');
      assert.equal(hidden.testId, opened.attemptId);
      assert.deepEqual(hidden.items, []);
      assert.deepEqual(
        (await extra(page, 'me/knowledge/' + unit.unitId)).items,
        []
      );
    }
    const final =
      intent === 'Test'
        ? wrong
        : await learn(submit, { ...answer, expectedStamp: wrong.stamp });
    const done = await learn(submit, {
      kind: 'Complete',
      expectedStamp: final.stamp,
    });
    assert.equal(done.scorePct, intent === 'Test' ? 0 : 100);
    assert.equal(done.xpAwarded, 0);
    assert.equal((await learn(item)).blocks[0].solution, answer.answerText);
  }
  const snapshot = (await extra(page, 'me/knowledge')).items[0];
  assert.equal(snapshot.misses, 1);
  assert.equal(snapshot.correct, 1);
  assert.equal(snapshot.stage, 'Learning');
  const sameTopic = await staff(
    'admin/topics',
    { slug: 'routine', title: 'Daily routines', sortNo: 9 },
    201
  );
  const versions = new Map();
  const publish = async (module, completionRule, blocks) => {
    const { lessonId } = await staff('studio/lessons', { module }, 201);
    const url = 'studio/lessons/' + lessonId;
    const draft = await staff(
      url + '/drafts',
      {
        title: 'Practice ' + module,
        cefr: 'A2',
        minutes: 10,
        completionRule,
        topicIds: [sameTopic.topicId],
        blocks,
      },
      201
    );
    let stamp = draft.stamp;
    if (module === 'Vocab') {
      for (const [position, mode, unitId] of [
        [1, 'Deep', sense.unitId],
        [1, 'Flashcards', sense.unitId],
        [2, 'Quiz', unit.unitId],
      ]) {
        stamp = (
          await extra(
            admin,
            'editor/lessons/' +
              lessonId +
              '/versions/' +
              draft.versionId +
              '/knowledge',
            { expectedStamp: stamp, mode, position, unitId, relation: 'Target' }
          )
        ).stamp;
      }
    }
    await staff(url + '/versions/' + draft.versionId + '/publish', {
      expectedStamp: stamp,
    });
    versions.set(lessonId, url + '/versions/' + draft.versionId);
    return lessonId;
  };
  const dictionary = await learn('dictionary/words/' + station.wordId);
  const vocabulary = await publish('Vocab', 'CardsOrQuiz', [
    {
      kind: 'Card',
      required: true,
      senseId: dictionary.groups[0].senses[0].senseId,
    },
    {
      kind: 'Quiz',
      required: true,
      textEn: 'Where is the …? Choose the place.',
      choices: [
        { label: 'Station', isCorrect: true },
        { label: 'Train', isCorrect: false },
      ],
    },
  ]);
  const proposed = await extra(page, 'me/suggestions');
  assert.equal(proposed.today.available, 0);
  assert.equal(proposed.today.items.length, 0);
  assert.equal(proposed.tomorrow.items[0].lessonId, vocabulary);
  assert.equal(proposed.tomorrow.items[0].reason, 'Repair');
  const theory = await publish('Grammar', 'Manual', [
    { kind: 'Document', required: false, markdown: '## Past tense' },
  ]);
  for (const mode of ['Flashcards', 'Deep', 'Quiz', 'Standard']) {
    let progress = await learn(
      'attempts',
      {
        lessonId: mode === 'Standard' ? theory : vocabulary,
        mode,
        intent: 'Practice',
      },
      201
    );
    const url = 'attempts/' + progress.attemptId;
    const item = await learn(url);
    assert.equal(item.countsForStudy, false);
    assert.equal(item.blocks.length, 1);
    const block = item.blocks[0];
    if (mode !== 'Standard') {
      assert.equal(progress.canComplete, false);
      if (mode !== 'Quiz') assert.equal(block.textEn, 'station');
      const next =
        mode === 'Quiz'
          ? { kind: 'Answer', choiceNo: 1 }
          : { kind: 'Progress' };
      progress = await learn(url + '/actions', {
        ...next,
        blockId: block.blockId,
        expectedStamp: progress.stamp,
      });
    }
    assert.equal(progress.canComplete, true);
    assert.equal(
      (
        await learn(url + '/actions', {
          kind: 'Complete',
          expectedStamp: progress.stamp,
        })
      ).xpAwarded,
      0
    );
  }
  const skills = (await extra(page, 'me/knowledge')).items;
  assert.equal(skills.find(x => x.skill === 'Recall').lastOutcome, 'Seen');
  assert.equal(
    skills.find(x => x.skill === 'Recognition').lastOutcome,
    'Practice'
  );
  assert.equal(skills.find(x => x.skill === 'Recognition').correct, 0);
  const paused = (await learn('me/cards')).items[0];
  const active = await learn(
    'me/cards/' + card.cardId,
    { isPaused: false, expectedStamp: paused.stamp },
    200,
    randomUUID(),
    'PATCH'
  );
  const reviewCard = await learn('me/cards/' + card.cardId + '/reviews', {
    rating: 'Good',
    expectedStamp: active.stamp,
  });
  assert.equal(reviewCard.xpAwarded, 2);
  const rating = (await extra(page, 'me/knowledge')).items.find(
    x => x.unitId === sense.unitId && x.skill === 'Review'
  );
  assert.equal(rating.lastOutcome, 'Good');
  assert.equal(rating.correct, 0);
  const undo = await staff(
    'admin/xp/' + reviewCard.grants[0].eventId + '/reverse',
    { reason: 'Correct duplicate exercise' },
    201
  );
  assert.equal(undo.points, -2);
  assert.equal((await learn('me/xp')).totalXp, 95);
  const remove = 'me/decks/' + deck.deckId + '/cards/' + card.cardId;
  await learn(remove, reviewCard.card, 409, randomUUID(), 'DELETE');
  await learn(
    remove + '?confirmLastCard=true',
    reviewCard.card,
    204,
    randomUUID(),
    'DELETE'
  );
  const another = await learn('me/decks', { title: 'Personal' }, 201);
  const saveTo = target =>
    learn(
      'me/decks/' + target.deckId + '/cards',
      { wordId: station.wordId },
      201
    );
  const one = await saveTo(deck),
    two = await saveTo(another);
  assert.notEqual(one.cardId, two.cardId);
  assert.equal(two.isLastCopy, false);
  await learn(
    'me/cards/' + one.cardId,
    { isPaused: true, expectedStamp: one.stamp },
    200,
    randomUUID(),
    'PATCH'
  );
  const untouched = (await learn('me/cards?deckId=' + another.deckId)).items[0];
  assert.equal(untouched.isPaused, false);
  assert.equal(untouched.dueAt, two.dueAt);
  const removeWord = async (d, c) =>
    learn(
      'me/decks/' + d.deckId + '/cards/' + c.cardId,
      c,
      204,
      randomUUID(),
      'DELETE'
    );
  const first = (await learn('me/cards?deckId=' + deck.deckId)).items.find(
    x => x.cardId === one.cardId
  );
  await removeWord(deck, first);
  assert.equal(
    (await learn('me/cards?deckId=' + another.deckId)).items[0].isLastCopy,
    true
  );
  console.log('PASS independent deck schedules');
  const article = await publish('Passage', 'AllRequired', [
    {
      kind: 'Translation',
      unit: 'Paragraph',
      textEn: 'At school.',
      textVi: 'Ở trường.',
      required: true,
    },
  ]);
  const reading = await learn(
    'attempts',
    { lessonId: article, mode: 'Read', intent: 'Practice' },
    201
  );
  const articleUrl = 'attempts/' + reading.attemptId;
  const readView = await learn(articleUrl);
  assert.equal(readView.countsForStudy, false);
  assert.equal(reading.canComplete, false);
  const readPart = await learn(articleUrl + '/actions', {
    kind: 'Progress',
    blockId: readView.blocks[0].blockId,
    expectedStamp: reading.stamp,
  });
  assert.equal(readPart.canComplete, true);
  const readDone = await learn(articleUrl + '/actions', {
    kind: 'Complete',
    expectedStamp: readPart.stamp,
  });
  assert.equal(readDone.xpAwarded, 0);
  console.log('PASS reading can finish without credit for translation');
  await transfer('auth/login', { email, password });
  const conflict = await transfer('me/study-device/claim', {}, 409);
  const moved = await transfer('me/study-device/transfer', {
    transferToken: conflict.transferToken,
  });
  await learn(url, undefined, 403);
  await transfer(url);
  await transfer('me/study-device/release', { leaseId: moved.leaseId }, 204);
  const finished = await learn('me/plans/' + plan.planId + '/finish', {
    expectedStamp: plan.stamp,
  });
  assert.equal(finished.state, 'Finished');
  const assessed = await extra(page, 'me/assessment');
  assert.equal(assessed.finished, true);
  assert.equal(assessed.stats.units, 1);
  assert.equal(assessed.stats.missing, 1);
  assert.equal(assessed.stats.testedUnits, 1);
  assert.equal(assessed.enough, false);
  assert.ok(
    assessed.items.some(x => x.lessonId === vocabulary && x.mode === 'Quiz')
  );
  assert.ok(!JSON.stringify(assessed).includes('Where station?'));
  console.log('PASS versioned assessment, no automatic promotion');

  assert.equal((await learn('me/day')).plan.stamp, finished.stamp);
  const nextPath = await staff(
    'admin/paths',
    {
      title: 'Grammar basics',
      kind: 'Level',
      code: 'a2-grammar',
      minLevel: 'A1',
      maxLevel: 'A2',
      groups: [{ title: 'Foundation', items: [{ lessonId: theory }] }],
    },
    201
  );
  await staff('admin/paths/' + nextPath.pathId + '/publish', {
    pathKey: nextPath.pathKey,
    expectedStamp: nextPath.stamp,
  });
  const nextSetup = {
    currentLevel: 'A1',
    targetLevel: 'A2',
    minutesPerDay: 60,
  };
  assert.equal(
    (await learn('me/plans', { ...nextSetup, expectedStamp: plan.stamp }, 409))
      .code,
    'resource.changed'
  );
  const upcoming = await learn(
    'me/plans',
    { ...nextSetup, expectedStamp: finished.stamp },
    201
  );
  const after = await learn('me/day');
  assert.equal(after.plan.planId, finished.planId);
  assert.equal(after.upcomingPlan.planId, upcoming.planId);
  assert.equal(after.upcomingPlan.state, 'Scheduled');
  assert.equal(
    Date.parse(upcoming.startsOn) - Date.parse(day.studyDate),
    86400000
  );
  assert.equal((await learn('me/xp')).totalXp, 95);
  console.log(
    'PASS replan after finish, stale revision rejected, today preserved'
  );
  const alternative = await publish('Grammar', 'Manual', [
    { kind: 'Document', required: false, markdown: '## Daily routine' },
  ]);
  const beforeChange = await learn('me/tasks?planId=' + upcoming.planId);
  const hidden = await staff(versions.get(theory));
  await staff(
    'admin/lessons/' + theory + '/visibility',
    {
      visibility: 'Hidden',
      reason: 'Unavailable material',
      expectedStamp: hidden.lesson.stamp,
    },
    204
  );
  const changed = await learn('me/tasks?planId=' + upcoming.planId);
  assert.equal(
    changed.items[0].replacesTaskId,
    beforeChange.items[0].studyTaskId
  );
  assert.equal(changed.items[0].lessonId, alternative);
  assert.equal(changed.items[0].studyDate, beforeChange.items[0].studyDate);
  const replacement = await staff(versions.get(alternative));
  await staff(
    'admin/lessons/' + alternative + '/visibility',
    {
      visibility: 'Hidden',
      reason: 'Unavailable replacement',
      expectedStamp: replacement.lesson.stamp,
    },
    204
  );
  const amended = await learn('me/tasks?planId=' + upcoming.planId);
  assert.equal(amended.total, 0);
  assert.equal(amended.items[0].timing, 'Exempt');
  assert.equal((await learn('me/xp')).totalXp, 95);
  const noTasks = (await learn('me/day')).upcomingPlan;
  assert.equal(noTasks.totalMinutes, 0);
  assert.equal(noTasks.scheduledDays, 0);
  await page.goto(origin + '/#/schedule');
  await page.getByText('Chặng này không còn bài bắt buộc').waitFor();
  await page
    .getByRole('button', { name: 'Xác nhận kết thúc lộ trình' })
    .click();
  await page.getByText('Đã kết thúc lộ trình.').waitFor();
  assert.equal((await learn('me/day')).upcomingPlan, null);
  assert.equal((await learn('me/xp')).totalXp, 95);
  await page.goto(origin + '/#/');
  console.log(
    'PASS removed lesson exempt, scheduled plan closed without artificial XP'
  );
  const teacher = await browser.newContext(),
    teach = api(teacher);
  const teacherEmail = 'teacher@example.test';
  const invited = await staff(
    'admin/teachers',
    {
      email: teacherEmail,
      handle: 'teacher',
      displayName: 'Teacher Mai',
      education: 'English teaching degree',
      bio: 'English teacher for beginners.',
    },
    201
  );
  assert.equal(invited.accountKind, 'Teacher');
  const body = Buffer.from(
    letters.at(-1).split('\n\n').slice(1).join('\n'),
    'base64'
  ).toString();
  const reset = new URL(
    body.split(/\s+/).find(x => x.startsWith(origin + '/reset-password#'))
  );
  const token = new URLSearchParams(reset.hash.slice(1)).get('token');
  await teach('auth/reset-password', { token, password }, 204);
  await teach('auth/login', { email: teacherEmail, password });
  const topic = await staff(
    'admin/topics',
    { slug: 'travel', title: 'Travel', sortNo: 1 },
    201
  );
  await staff('admin/topics/' + topic.topicId + '/move', {
    parentId: null,
    sortNo: 2,
  });
  const uploaded = await admin.request.post(
    origin + '/api/v2/admin/vocabulary-imports',
    {
      headers: { 'X-CSRF-TOKEN': (await staff('auth/csrf')).token },
      multipart: {
        collection: 'Oxford3000',
        file: {
          name: 'words.xlsx',
          mimeType:
            'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
          buffer: Buffer.from(process.env.ESTUDY_SHEET, 'base64'),
        },
      },
    }
  );
  assert.equal(uploaded.status(), 201);
  const batch = await uploaded.json();
  validate(
    definitions.find(x => x.id === 'M27'),
    201,
    batch
  );
  seen.add('M27');
  const imports = await extra(admin, 'admin/vocabulary-imports');
  assert.equal(imports.items[0].importId, batch.importId);
  assert.equal(imports.items[0].pendingRows, 8);
  await extra(page, 'admin/vocabulary-imports', undefined, 403);
  const base = 'admin/vocabulary-imports/' + batch.importId;
  assert.equal(batch.totalRows, 8);
  const oxfordSource = base + '/source?q=ticket&level=A1';
  await extra(page, oxfordSource, undefined, 403);
  const imported = (await extra(admin, oxfordSource)).items[0];
  assert.equal(imported.partOfSpeech, 'noun');
  assert.equal(imported.exampleVi, 'Một vé.');
  assert.equal(imported.note, 'Check');
  const reviewPage = await admin.newPage();
  reviewPage.on('pageerror', e => console.error('Admin import', e.message));
  try {
    await reviewPage.goto(origin + '/#/imports');
    await reviewPage.getByLabel('Mã đợt nhập').fill(batch.importId);
    await reviewPage.getByRole('button', { name: 'Mở đợt nhập' }).click();
    await reviewPage.waitForURL('**/#/imports/' + batch.importId);
    await reviewPage.reload();
    await reviewPage.getByText('Một vé.', { exact: true }).waitFor();
    await reviewPage.setViewportSize({ width: 390, height: 860 });
    await reviewPage.getByRole('button', { name: 'Cần xử lý · 5' }).click();
    await reviewPage.getByText('Thiếu IPA Mỹ', { exact: true }).waitFor();
    assert.equal(
      await reviewPage.getByRole('button', { name: /Duyệt hàng loạt/ }).count(),
      0
    );
    await reviewPage.getByRole('button', { name: 'Sẵn sàng · 3' }).click();
    await reviewPage
      .getByLabel('Chủ đề cho các dòng sẵn sàng')
      .selectOption(topic.topicId);
    await reviewPage
      .getByRole('button', { name: 'Duyệt hàng loạt · 3' })
      .click();
    await reviewPage.getByRole('button', { name: 'Hủy', exact: true }).click();
    await reviewPage
      .getByRole('button', { name: 'Tất cả', exact: true })
      .click();
    await reviewPage.getByLabel('Tìm trong Excel').fill('ticket');
    const reviewResponse = reviewPage.waitForResponse(
      r => r.url().includes('/source?') && r.url().includes('q=ticket')
    );
    await reviewPage.getByRole('button', { name: 'Lọc danh sách' }).click();
    assert.equal((await reviewResponse).status(), 200);
    await reviewPage.getByText('Một vé.', { exact: true }).waitFor();
    assert.equal(
      await reviewPage.getByLabel('Mã đợt nhập').inputValue(),
      batch.importId
    );
    console.log('PASS Admin reopens an Excel batch and filters on mobile');
  } finally {
    await reviewPage.close();
  }
  const ready = await extra(
    admin,
    base + '/source?state=Ready&level=A1&limit=1'
  );
  assert.equal(ready.readyRows, 2);
  assert.equal(ready.items.length, 1);
  assert.equal(ready.newEntries, 2);
  const manual = await extra(admin, base + '/source?state=NeedsReview');
  assert.equal(manual.needsReviewRows, 5);
  assert(manual.items.every(r => r.issues.length && r.state === 'Pending'));
  assert(
    manual.items
      .find(r => r.sourceLabel === 'gate')
      .issues.includes('Thiếu IPA Mỹ')
  );
  const approval = base + '/approval';
  const approve = {
    q: '',
    level: 'A1',
    topicId: topic.topicId,
    expectedStamp: ready.reviewStamp,
  };
  await extra(page, approval, approve, 403);
  await extra(admin, approval, { ...approve, level: '' }, 409);
  const requestKey = randomUUID();
  const approved = await extra(admin, approval, approve, 200, requestKey);
  assert.deepEqual(approved, { approvedRows: 2, createdEntries: 2 });
  assert.deepEqual(
    await extra(admin, approval, approve, 200, requestKey),
    approved
  );
  await extra(admin, approval, approve, 409);
  const remaining = await extra(admin, base + '/source?state=Ready');
  assert.equal(remaining.readyRows, 1);
  assert.equal(remaining.items[0].sourceLabel, 'platform');
  assert.equal(remaining.approvedRows, 2);
  assert.equal(remaining.needsReviewRows, 5);
  const readyAction = {
    ...approve,
    level: '',
    expectedStamp: remaining.reviewStamp,
  };
  const approveOnce = async () => {
    const token = (await staff('auth/csrf')).token;
    const res = await admin.request.post(origin + '/api/v3/' + approval, {
      data: readyAction,
      headers: { 'X-CSRF-TOKEN': token, 'Idempotency-Key': randomUUID() },
    });
    return res.status();
  };
  assert.deepEqual(
    (await Promise.all([approveOnce(), approveOnce()])).sort(),
    [200, 409]
  );
  const finalReview = await extra(admin, base + '/source?state=Approved');
  assert.equal(finalReview.approvedRows, 3);
  assert.equal(finalReview.readyRows, 0);
  assert(
    finalReview.items.every(r => r.topicIds.includes(topic.topicId) && r.wordId)
  );
  const batchWord = await learn(
    'dictionary/words/' + finalReview.items[0].wordId
  );
  assert.equal(batchWord.headword, 'coach');
  console.log(
    'PASS batch approval across pages, exclusions, filters, replay and concurrent approvals'
  );
  const publishEntry = base + '/rows/' + imported.rowId + '/entry';
  const linkedEntry = await extra(admin, publishEntry, {
    expectedStamp: imported.stamp,
  });
  const afterEntry = (await extra(admin, oxfordSource)).items[0];
  assert.equal(afterEntry.wordId, linkedEntry.wordId);
  assert.equal(afterEntry.state, 'Pending');
  await extra(admin, publishEntry, { expectedStamp: imported.stamp }, 409);
  const line = (await staff(base)).items[0];
  assert.equal(line.wordId, station.wordId);
  const mapping = {
    wordId: line.wordId,
    level: line.level,
    topicIds: [topic.topicId],
  };
  await staff(
    base + '/rows/' + line.rowId,
    { decision: 'Approve', expectedStamp: line.stamp, ...mapping },
    200,
    randomUUID(),
    'PUT'
  );
  const words = await staff(
    'admin/paths',
    {
      title: 'Travel words',
      kind: 'Vocabulary',
      code: 'travel-words',
      minLevel: 'A2',
      maxLevel: 'B1',
      groups: [{ title: 'Travel', items: [{ lessonId }] }],
      vocabularyItems: [{ ...mapping, lessonIds: [lessonId] }],
    },
    201
  );
  await staff('admin/paths/' + words.pathId + '/publish', {
    pathKey: words.pathKey,
    expectedStamp: words.stamp,
  });
  assert.equal(
    (await learn('paths/' + words.pathId + '/vocabulary')).stats
      .completedWordCount,
    1
  );
  const teacherTopics = await extra(teacher, 'teacher/topics');
  assert(teacherTopics.items.some(t => t.topicId === topic.topicId));
  await extra(page, 'teacher/topics', undefined, 403);
  const info = await teach(
    'teacher/classes',
    {
      topicId: topic.topicId,
      title: 'Travel English',
      description: 'Short conversations',
      minLevel: 'A1',
      maxLevel: 'B1',
      joinMode: 'Direct',
    },
    201
  );
  const pc = 'teacher/classes/' + info.classId;
  assert.equal(
    (await extra(admin, 'admin/classes/' + info.classId + '/profile')).title,
    info.title
  );
  await extra(
    page,
    'admin/classes/' + info.classId + '/profile',
    undefined,
    403
  );
  await teach(pc + '/submissions', { expectedStamp: info.stamp }, 409);
  const section = await teach(
    pc + '/sections',
    { title: 'Travel', sortNo: 1 },
    201
  );
  const cl = await teach(
    'studio/lessons',
    {
      module: 'Class',
      classId: info.classId,
      sectionKey: section.sectionKey,
      sortNo: 1,
    },
    201
  );
  const catalog = await staff('studio/lessons');
  assert.ok(catalog.items.length && catalog.items.every(item => !item.classId));
  const classroom = await staff('studio/lessons?classId=' + info.classId);
  assert.ok(classroom.items.some(item => item.lessonId === cl.lessonId));
  const wave = Buffer.alloc(16044);
  wave.write('RIFF');
  wave.writeUInt32LE(wave.length - 8, 4);
  wave.write('WAVEfmt ', 8);
  wave.writeUInt32LE(16, 16);
  wave.writeUInt16LE(1, 20);
  wave.writeUInt16LE(1, 22);
  wave.writeUInt32LE(8000, 24);
  wave.writeUInt32LE(16000, 28);
  wave.writeUInt16LE(2, 32);
  wave.writeUInt16LE(16, 34);
  wave.write('data', 36);
  wave.writeUInt32LE(16000, 40);
  const audio = await teacher.request.post(origin + '/api/v2/studio/assets', {
    headers: { 'X-CSRF-TOKEN': (await teach('auth/csrf')).token },
    multipart: {
      kind: 'Audio',
      purpose: 'Lesson',
      file: { name: 'clip.wav', mimeType: 'audio/wav', buffer: wave },
    },
  });
  assert.equal(audio.status(), 202, await audio.text());
  const clip = await audio.json();
  assert.equal(clip.durationMs, 1000);
  validate(
    definitions.find(x => x.id === 'T16'),
    202,
    clip
  );
  seen.add('T16');
  const material = {
    title: 'Getting around',
    cefr: 'A1',
    minutes: 5,
    completionRule: 'Manual',
    topicIds: [],
    blocks: [
      { kind: 'Document', markdown: '## Read this', required: false },
      { kind: 'Audio', assetId: clip.assetId, required: false },
    ],
  };
  const initial = await teach(
    'studio/lessons/' + cl.lessonId + '/drafts',
    material,
    201
  );
  const ver = await teach(
    'studio/lessons/' + cl.lessonId + '/versions/' + initial.versionId,
    { ...material, title: 'Getting around town', expectedStamp: initial.stamp },
    200,
    randomUUID(),
    'PUT'
  );
  const preview = await teach(
    'studio/lessons/' + cl.lessonId + '/versions/' + ver.versionId
  );
  assert.deepEqual(preview.draft.blocks, material.blocks);
  const review = await teach(
    pc + '/submissions',
    { expectedStamp: info.stamp },
    201
  );
  assert.equal(
    (await staff('admin/class-reviews')).items[0].reviewId,
    review.reviewId
  );
  const pendingClass = await extra(
    admin,
    'admin/classes/' + info.classId + '/profile'
  );
  assert.equal(pendingClass.lessons, 1, 'Count the valid draft during review');
  await staff(
    'admin/classes/' +
      info.classId +
      '/reviews/' +
      review.reviewId +
      '/decisions',
    { expectedStamp: review.stamp, decision: 'Approve' }
  );
  const updated = (await teach('teacher/classes')).items[0];
  await teach(
    pc + '/gate',
    { gate: 'Open', expectedStamp: updated.stamp },
    409,
    randomUUID(),
    'PUT'
  );
  const live = await teach(
    'studio/lessons/' + cl.lessonId + '/versions/' + ver.versionId + '/publish',
    { expectedStamp: ver.stamp }
  );
  await teach(
    pc + '/gate',
    { gate: 'Open', expectedStamp: updated.stamp },
    200,
    randomUUID(),
    'PUT'
  );
  const noAccess = await extra(page, 'me/workspace');
  assert.equal(noAccess.alternative, null);
  await extra(
    page,
    'me/workspace',
    { destination: 'Teacher', expectedStamp: noAccess.stamp },
    403
  );
  const oldTeacher = await browser.newContext({
    storageState: await teacher.storageState(),
  });
  const workspace = await extra(teacher, 'me/workspace');
  assert.equal(workspace.alternative, 'Learner');
  await extra(teacher, 'me/workspace', {
    destination: 'Learner',
    expectedStamp: workspace.stamp,
  });
  assert.equal(
    (await oldTeacher.request.get(origin + '/api/v2/me')).status(),
    401
  );
  await oldTeacher.close();
  assert.equal((await teach('me')).accountKind, 'Learner');
  if ((await teach('me')).onboardingRequired)
    await extra(teacher, 'me/setup', { mode: 'Free' });
  assert.equal((await teach('me')).nextStep, 'Learn');
  assert.equal((await teach('me/day')).plan, null);
  assert.equal((await teach('me/xp')).totalXp, 0);
  const freeProfile = (await extra(teacher, 'me/study-settings')).preferences;
  assert.equal(freeProfile.currentLevel, null);
  await teach(
    'me/preferences',
    { accent: 'UK', expectedStamp: freeProfile.stamp },
    409,
    randomUUID(),
    'PATCH'
  );
  const freeSettings = (await extra(teacher, 'me/study-settings')).preferences;
  assert.equal(freeSettings.stamp, freeProfile.stamp);
  await extra(teacher, 'me/study-settings', {
    accent: 'UK',
    inRanking: false,
    allowFriendRequests: true,
    expectedStamp: freeSettings.stamp,
  });
  assert.equal(
    (await extra(teacher, 'me/study-settings')).preferences.accent,
    'UK'
  );
  assert.equal(
    (await teacher.request.get(origin + '/api/v2/teacher/classes')).status(),
    403
  );
  const own = await teach('classes/' + info.classId);
  assert.deepEqual(own.allowedActions, []);
  const denied = await teacher.request.post(
    origin + '/api/v2/classes/' + info.classId + '/enrollments',
    {
      data: {},
      headers: {
        'X-CSRF-TOKEN': (await teach('auth/csrf')).token,
        'Idempotency-Key': randomUUID(),
      },
    }
  );
  assert.equal(denied.status(), 403);
  assert.ok(
    (await learn('classes')).items.some(x => x.classId === info.classId)
  );
  const createRoutines = () =>
    publishRoutines(staff, (...args) => extra(admin, ...args));
  const routines = await createRoutines();
  await assert.rejects(createRoutines(), /đã tồn tại/);
  assert.ok((await extra(teacher, 'me/setup')).beginnerTargets.includes('A1'));
  await extra(teacher, 'me/setup', {
    mode: 'Beginner',
    minutesPerDay: 30,
    targetLevel: 'A1',
  });
  const firstDay = await teach('me/day');
  assert.equal(firstDay.tasks[0].lessonId, routines.typing);
  await teach('me/study-device/claim', {});
  const run = async (lessonId, mode, intent, data, studyTaskId) => {
    const start = await teach(
      'attempts',
      { lessonId, mode, intent, studyTaskId },
      201
    );
    const url = 'attempts/' + start.attemptId;
    const [block] = (await teach(url)).blocks;
    const { stamp } = await teach(url + '/actions', {
      kind: 'Answer',
      blockId: block.blockId,
      ...data,
      expectedStamp: start.stamp,
    });
    return teach(url + '/actions', { kind: 'Complete', expectedStamp: stamp });
  };
  const mistake = await run(
    routines.typing,
    'Typing',
    'Test',
    { answerText: 'She go to work by bus.' },
    firstDay.tasks[0].studyTaskId
  );
  assert.equal(mistake.xpAwarded, 20);
  const editorUnits = await extra(admin, 'editor/knowledge');
  assert.equal(
    editorUnits.items.find(x => x.unitId === routines.unitId).assessable,
    4
  );
  const recommended = await extra(teacher, 'me/suggestions');
  assert.equal(recommended.today.available, 20);
  assert.equal(recommended.today.items.length, 1);
  assert.equal(recommended.today.items[0].unitId, routines.unitId);
  const learnerTab = await teacher.newPage();
  learnerTab.setDefaultTimeout(12000);
  await learnerTab.goto(origin + '/#/knowledge');
  const skip = learnerTab.getByRole('button', { name: 'Để hôm khác' });
  await skip.waitFor();
  if (process.env.ESTUDY_SHOTS) {
    for (const width of [1892, 1280, 390]) {
      await learnerTab.setViewportSize({
        width,
        height: width === 1892 ? 944 : 860,
      });
      await learnerTab.screenshot({
        path: '/tmp/estudy-routines-' + width + '.png',
        fullPage: true,
      });
      assert.equal(
        await learnerTab.evaluate(
          () => document.documentElement.scrollWidth <= innerWidth
        ),
        true
      );
    }
  }
  const dismissed = learnerTab.waitForResponse(r =>
    r.url().endsWith('/dismiss')
  );
  await skip.click();
  validateExtra(
    'me/suggestions/' + routines.unitId + '/dismiss',
    'post',
    await (await dismissed).json()
  );
  await learnerTab.getByText('Đã bỏ qua gợi ý hôm nay.').waitFor();
  await learnerTab.getByText('Xem căn cứ và luyện thêm').click();
  const grammarLink = learnerTab.getByRole('link', {
    name: /Chọn đúng dạng động từ/,
  });
  await grammarLink.waitFor();
  assert.match(
    await grammarLink.getAttribute('href'),
    /intent=Practice&mode=Quiz/
  );
  if (process.env.ESTUDY_SHOTS)
    await learnerTab.screenshot({
      path: '/tmp/estudy-history-390.png',
      fullPage: true,
    });
  await learnerTab.close();
  const detail = await extra(teacher, 'me/knowledge/' + routines.unitId);
  assert.equal(detail.items[0].outcome, 'Miss');
  assert.equal(detail.lessons.length, 4);
  assert.deepEqual(
    (await extra(page, 'me/knowledge/' + routines.unitId)).items,
    []
  );
  assert.equal((await extra(teacher, 'me/suggestions')).today.items.length, 0);
  assert.equal(
    (await run(routines.grammar, 'Quiz', 'Practice', { choiceNo: 2 }))
      .xpAwarded,
    0
  );
  assert.equal(
    (
      await run(routines.translate, 'ViEn', 'Practice', {
        answerText: 'He reads books every evening.',
      })
    ).xpAwarded,
    0
  );
  assert.equal((await teach('me/xp')).totalXp, 20);
  console.log(
    'PASS free → beginner A1 → missed rule → dismiss → grammar → translation, 20 XP'
  );
  const back = await extra(teacher, 'me/workspace');
  assert.equal(back.alternative, 'Teacher');
  await extra(teacher, 'me/workspace', {
    destination: 'Teacher',
    expectedStamp: back.stamp,
  });
  assert.equal((await teach('me')).nextStep, 'Teach');
  assert.equal(
    (await teacher.request.get(origin + '/api/v2/me/day')).status(),
    403
  );
  console.log(
    'PASS workspace switch, old session revoked, self-enrollment denied, class still public'
  );
  await learn('teachers');
  await learn('teachers/' + invited.userId);
  const open = 'classes/' + info.classId;
  await learn(open);
  const initialKey = randomUUID();
  const enrolled = await learn(open + '/enrollments', {}, 201, initialKey);
  await learn('me/enrollments');
  await learn(open + '/progress');
  await learn('me/study-device/claim', {});
  const chapter = await learn('attempts', { lessonId: cl.lessonId }, 201);
  const session = 'attempts/' + chapter.attemptId;
  const opened = await learn(session);
  assert.equal(opened.enrollmentId, enrolled.enrollmentId);
  assert.equal(opened.blocks[0].markdown, material.blocks[0].markdown);
  const file = await page.request.get(
    origin + '/api/v2/' + session + '/assets/' + clip.assetId,
    { headers: { Range: 'bytes=0-3' } }
  );
  assert.equal(file.status(), 206);
  assert.equal((await file.body()).toString(), 'RIFF');
  seen.add('L04');
  const marked = await learn(session + '/actions', {
    kind: 'Complete',
    expectedStamp: chapter.stamp,
  });
  assert.equal(marked.xpAwarded, 0);
  assert.equal((await learn(open + '/progress')).percent, 100);
  assert.equal(
    (await learn('me/lesson-progress?module=Class')).items[0].enrollmentId,
    enrolled.enrollmentId
  );
  await teach(pc + '/learners');
  const comments = open + '/lessons/' + cl.lessonId + '/comments';
  const discarded = await learn(
    comments,
    { body: 'Test comment', isQuestion: false },
    201
  );
  await learn(
    comments + '/' + discarded.commentId,
    discarded,
    204,
    randomUUID(),
    'DELETE'
  );
  const question = await learn(
    comments,
    { body: 'Question?', isQuestion: true },
    201
  );
  const edited = await learn(
    comments + '/' + question.commentId,
    { expectedStamp: question.stamp, body: 'A question?' },
    200,
    randomUUID(),
    'PATCH'
  );
  assert.equal((await teach('teacher/dashboard')).unansweredCount, 1);
  await teach(comments);
  await teach(comments + '/' + question.commentId + '/hide', {
    reason: 'Moderation',
    expectedStamp: edited.stamp,
  });
  assert.equal((await learn(comments)).items[0].body, null);
  const decisions = pc + '/learners/' + user.userId + '/decisions';
  const removed = await teach(decisions, {
    action: 'Remove',
    expectedStamp: enrolled.stamp,
    reason: 'Pause access',
  });
  await learn(session, undefined, 404);
  assert.equal(
    (await extra(teacher, pc + '/removed')).items[0].stamp,
    removed.stamp
  );
  await teach(decisions, {
    action: 'AllowRejoin',
    expectedStamp: removed.stamp,
    reason: 'Resume access',
  });
  const restored = await learn(open + '/enrollments', {}, 201);
  assert.notEqual(restored.enrollmentId, enrolled.enrollmentId);
  assert.equal((await learn(open + '/progress')).percent, 100);
  await learn(session, undefined, 404);
  await learn(open + '/leave', {
    enrollmentId: restored.enrollmentId,
    expectedStamp: restored.stamp,
    confirmProgressReset: true,
  });
  const joinedAgain = await learn(open + '/enrollments', {}, 201);
  assert.notEqual(joinedAgain.enrollmentId, restored.enrollmentId);
  assert.equal(
    (await learn(open + '/enrollments', {}, 409, initialKey)).code,
    'class.enrollment_changed'
  );
  assert.equal((await learn(open + '/progress')).percent, 0);
  assert.deepEqual((await learn('me/lesson-progress?module=Class')).items, []);
  await learn(session, undefined, 404);
  await learn(session + '/assets/' + clip.assetId, undefined, 404);
  await staff(
    'admin/lessons/' + cl.lessonId + '/visibility',
    {
      visibility: 'Hidden',
      reason: 'Remove old version',
      expectedStamp: preview.lesson.stamp,
    },
    204
  );
  await staff(
    'admin/lessons/' + cl.lessonId + '/versions/' + live.versionId + '/block',
    { reason: 'Remove outdated materials', expectedStamp: live.stamp },
    204
  );
  for (const joinMode of ['Approval', 'Code']) {
    const created = await teach(
      'teacher/classes',
      {
        topicId: topic.topicId,
        title: 'Practice ' + joinMode,
        description: 'Class exercises',
        minLevel: 'A1',
        maxLevel: 'B1',
        joinMode,
      },
      201
    );
    const manage = 'teacher/classes/' + created.classId;
    const modified = await teach(
      manage,
      { title: 'Travel ' + joinMode, expectedStamp: created.stamp },
      200,
      randomUUID(),
      'PATCH'
    );
    const intro = await teach(
      'studio/lessons',
      { module: 'Class', classId: created.classId },
      201
    );
    assert.equal(intro.sortNo, 1);
    const second = await teach(
      'studio/lessons',
      { module: 'Class', classId: created.classId },
      201
    );
    assert.equal(second.sortNo, 2);
    const base = 'studio/lessons/' + intro.lessonId;
    const prepared = await teach(
      base + '/drafts',
      { ...material, blocks: [material.blocks[0]] },
      201
    );
    const pending = await teach(
      manage + '/submissions',
      { expectedStamp: modified.stamp },
      201
    );
    await staff(
      'admin/classes/' +
        created.classId +
        '/reviews/' +
        pending.reviewId +
        '/decisions',
      { expectedStamp: pending.stamp, decision: 'Approve' }
    );
    await teach(base + '/versions/' + prepared.versionId + '/publish', {
      expectedStamp: prepared.stamp,
    });
    const current = async () =>
      (await teach('teacher/classes')).items.find(
        x => x.classId === created.classId
      );
    const gate = await teach(
      manage + '/gate',
      { gate: 'Open', expectedStamp: (await current()).stamp },
      200,
      randomUUID(),
      'PUT'
    );
    const enroll = 'classes/' + created.classId + '/enrollments';
    if (joinMode === 'Approval') {
      await learn(enroll, {}, 202);
      const request = (await teach(manage + '/enrollment-requests')).items[0];
      await teach(manage + '/learners/' + request.learnerId + '/decisions', {
        action: 'Approve',
        expectedStamp: request.stamp,
      });
    } else {
      const { code } = await teach(manage + '/join-code', {
        expectedStamp: gate.stamp,
      });
      await learn(enroll, { code: 'wrong-code' }, 422);
      await learn(enroll, { code }, 201);
    }
    await staff('admin/classes/' + created.classId + '/visibility', {
      hidden: true,
      reason: 'Archive practice',
      expectedStamp: (await current()).stamp,
    });
  }
  const friend = await learn(
    'me/friendships/' + invited.userId + '/requests',
    {},
    201
  );
  await teach('me/friendships/' + user.userId + '/actions', {
    action: 'Accept',
    expectedStamp: friend.stamp,
  });
  await learn(
    'me/conversations/' + invited.userId + '/messages',
    { body: 'Hello!' },
    201
  );
  assert.equal(
    (await teach('me/conversations/' + user.userId + '/messages')).items[0]
      .body,
    'Hello!'
  );
  await page.evaluate(
    () =>
      new Promise((resolve, reject) => {
        const events = new EventSource('/api/v2/me/events');
        const timeout = setTimeout(() => {
          events.close();
          reject(Error('Event stream timeout'));
        }, 12000);
        events.onopen = () => {
          globalThis.incoming = new Promise(done => {
            events.addEventListener(
              'MessageCreated',
              event => {
                clearTimeout(timeout);
                events.close();
                done(JSON.parse(event.data));
              },
              { once: true }
            );
            setTimeout(() => done(null), 13000);
          });
          resolve();
        };
        events.onerror = () => {
          events.close();
          reject(Error('Could not open event stream'));
        };
      })
  );
  await teach(
    'me/conversations/' + user.userId + '/messages',
    { body: 'Welcome' },
    201
  );
  const event = await page.evaluate(() => globalThis.incoming);
  assert.equal(event?.message?.body, 'Welcome');
  const valid = schema('LiveEvent');
  assert(valid(event), JSON.stringify(valid.errors));
  seen.add('S11');
  const notice = (await teach('me/notifications')).items[0];
  await teach('me/notifications/' + notice.notificationId + '/read', {});
  const upload = await page.request.post(origin + '/api/v2/studio/assets', {
    headers: { 'X-CSRF-TOKEN': (await learn('auth/csrf')).token },
    multipart: {
      kind: 'Image',
      purpose: 'Credential',
      file: {
        name: 'proof.png',
        mimeType: 'image/png',
        buffer: Buffer.from(
          'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=',
          'base64'
        ),
      },
    },
  });
  assert.equal(upload.status(), 202);
  const { assetId } = await upload.json();
  assert.equal((await learn('studio/assets/' + assetId)).state, 'Ready');
  await learn(
    'me/teacher-application',
    {
      education: 'Bachelor of English',
      bio: 'English teacher and learner',
      credentialAssetIds: [assetId],
      expectedStamp: null,
    },
    201
  );
  const proof =
    origin +
    '/api/v2/teacher-applications/' +
    user.userId +
    '/credentials/' +
    assetId;
  assert.equal((await teacher.request.get(proof)).status(), 404);
  assert.equal(
    (
      await admin.request.get(proof, { headers: { Range: 'bytes=0-3' } })
    ).status(),
    206
  );
  seen.add('T22');
  const app = (await learn('me/teacher-application')).application;
  await staff('admin/teachers/' + user.userId + '/decisions', {
    decision: 'Reject',
    reason: 'Insufficient credentials',
    expectedStamp: app.stamp,
  });
  await staff('admin/assets/' + assetId + '/block', {
    reason: 'Invalid certificate',
  });
  const account = (await staff('admin/accounts')).items.find(
    x => x.userId === invited.userId
  );
  await staff('admin/accounts/' + invited.userId + '/state', {
    state: 'Suspended',
    reason: 'Account verification',
    expectedStamp: account.stamp,
  });
  await teacher.close();

  const operations3 = Object.values(contract3.paths)
    .flatMap(Object.values)
    .map(x => x.operationId);
  assert.deepEqual(
    operations3.filter(x => !covered.has(x)),
    []
  );
  console.log(
    'PASS ' + covered.size + ' V3 operations with response validation'
  );
  assert.deepEqual(violations, []);
  await other.close();
  await admin.close();
  console.log(
    'PASS firstLesson, concurrent replay, 95 XP level 1, device transfer'
  );
}
