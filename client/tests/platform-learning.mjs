import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';
export async function firstLesson({
  browser,
  origin,
  page,
  email,
  password,
  adminPassword,
}) {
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
          data,
          headers: { 'X-CSRF-TOKEN': token, 'Idempotency-Key': key },
        });
      }
      const body = status === 204 && res.ok() ? null : await res.json();
      assert.equal(
        res.status(),
        status,
        path + ' ' + body?.code + ' ' + body?.title
      );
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
  await staff(
    'studio/lessons/' + lessonId + '/versions/' + draft.versionId + '/publish',
    { expectedStamp: draft.stamp }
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
  await staff('admin/paths/' + path.pathId + '/publish', {
    pathKey: path.pathKey,
    expectedStamp: path.stamp,
  });
  assert.deepEqual((await learn('me/planning-options')).targetsByLevel.A2, [
    'B1',
  ]);
  const planKey = randomUUID();
  const plan = await learn('me/plans', setup, 201, planKey);
  assert.deepEqual(await learn('me/plans', setup, 201, planKey), plan);
  assert.equal(
    (await learn('me/plans', { ...setup, minutesPerDay: 60 }, 409, planKey))
      .code,
    'request.key_conflict'
  );
  assert.equal((await learn('me')).nextStep, 'Learn');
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
  await learn('me/study-device/claim', {});
  const start = {
    lessonId,
    studyTaskId: day.tasks[0].studyTaskId,
    mode: 'Typing',
    intent: 'Study',
  };
  const started = await learn('attempts', start, 201);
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
  const correct = await learn(url + '/actions', answer);
  assert.equal(correct.isCorrect, true);
  assert.equal(correct.canComplete, true);
  assert.equal(
    (await learn(url + '/actions', answer, 409)).code,
    'resource.changed'
  );
  const finish = { kind: 'Complete', expectedStamp: correct.stamp };
  const same = randomUUID();
  const [a, b] = await Promise.all([
    learn(url + '/actions', finish, 200, same),
    learn(url + '/actions', finish, 200, same),
  ]);
  assert.deepEqual(a, b);
  assert.equal(a.completedTaskId, start.studyTaskId);
  assert.equal(a.xpAwarded, 80);
  assert.deepEqual(a.grants.map(g => g.points).sort(), [10, 20, 50]);
  const xp = await learn('me/xp');
  assert.equal(xp.totalXp, 95);
  assert.equal(xp.levelNo, 1);
  assert.equal(xp.entries.length, 4);
  assert.equal((await learn('me/tasks')).percent, 100);
  assert.equal((await learn('me/lesson-progress')).items[0].lessonId, lessonId);
  assert.equal((await learn('me/day')).dailyPlanAwarded, true);
  await transfer('auth/login', { email, password });
  const conflict = await transfer('me/study-device/claim', {}, 409);
  const moved = await transfer('me/study-device/transfer', {
    transferToken: conflict.transferToken,
  });
  await learn(url, undefined, 403);
  await transfer(url);
  await transfer('me/study-device/release', { leaseId: moved.leaseId }, 204);
  await learn('me/plans/' + plan.planId + '/finish', {
    expectedStamp: plan.stamp,
  });
  await other.close();
  await admin.close();
  console.log(
    'PASS firstLesson, concurrent replay, 95 XP level 1, device transfer'
  );
}
