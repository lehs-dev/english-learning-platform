import {
  uuid,
  now,
  example,
  update,
  requireStamp,
  missing,
  deny,
  fail,
  invalid,
  pick,
} from './contract.mjs';
import { asset, match } from './catalog.mjs';
export function rights(ctx, lesson, action) {
  const { user, account, db } = ctx;
  const can = k => user.session.permissions.includes(k);
  if (lesson?.classId) {
    const c = db.classes.find(c => c.classId === lesson.classId);
    return (
      c &&
      (can('lesson.' + action + '.all') ||
        (c.teacherId === account && can('lesson.' + action + '.own')))
    );
  }
  return can('selfstudy.' + action);
}
function draftBlock(b) {
  const view = pick(b, 'kind required');
  for (const k of [
    'assetId',
    'soundId',
    'senseId',
    'textEn',
    'textVi',
    'markdown',
    'startMs',
    'endMs',
  ])
    if (k in b) view[k] = b[k];
  if (b.kind === 'Quiz') {
    view.choices = b.choices.map((x, i) => ({
      label: x.label,
      choiceNo: i + 1,
    }));
    view.key = b.choices.findIndex(c => c.isCorrect) + 1;
  }
  return view;
}
function check(db, lesson, blocks) {
  if (!blocks.length) fail(422, 'validation.failed');
  for (const b of blocks) {
    if (lesson.classId && !['Document', 'Video', 'Quiz'].includes(b.kind))
      fail(422, 'validation.failed');
    if (b.markdown && /(<\/?[a-z]|!\[)/i.test(b.markdown))
      fail(422, 'validation.failed');
    if (b.assetId) {
      const a = db.assets.get(b.assetId)?.asset;
      if (
        a?.state !== 'Ready' ||
        a.purpose === 'Credential' ||
        a.kind !== (b.kind === 'Video' ? 'Video' : 'Audio')
      )
        fail(422, 'studio.invalid_asset');
    }
  }
}
export async function studio(ctx) {
  const {
    db,
    user,
    account,
    id,
    body: b,
    path,
    reply,
    query: q,
    page,
    stamp,
  } = ctx;
  const can = k => user.session.permissions.includes(k);
  const l = db.studio.find(l => l.lessonId === path.lessonId);
  const v = db.versions.find(
    x =>
      x.version.versionId === path.versionId &&
      x.version.lessonId === path.lessonId
  );
  if (['T12', 'T13', 'T14', 'T15'].includes(id)) {
    if (!l) missing();
    if (
      id === 'T14'
        ? !rights(ctx, l, 'edit') &&
          !rights(ctx, l, 'publish') &&
          !can('lesson.read.all')
        : !rights(ctx, l, id === 'T15' ? 'publish' : 'edit')
    )
      deny();
    if (id !== 'T12' && !v) missing();
  }
  switch (id) {
    case 'T11': {
      if (!rights(ctx, b, 'edit')) deny();
      const lesson = {
        lessonId: db.id(),
        module: b.module,
        classId: b.classId ?? null,
        sectionKey: b.sectionKey ?? null,
        sortNo: b.sortNo ?? null,
        visibility: 'Active',
        stamp: uuid(),
        title: null,
        draftVersionId: null,
        liveVersionId: null,
      };
      db.studio.unshift(lesson);
      return reply(lesson);
    }
    case 'T19':
      return reply(
        page(
          db.studio.filter(
            l =>
              (q.classId ? l.classId === q.classId : !l.classId) &&
              (!q.module || l.module === q.module) &&
              (!q.visibility || l.visibility === q.visibility) &&
              match(l.title, q.q) &&
              (rights(ctx, l, 'edit') ||
                rights(ctx, l, 'publish') ||
                can('lesson.read.all'))
          )
        )
      );
    case 'T12': {
      if (l.draftVersionId) invalid();
      check(db, l, b.blocks);
      const version = {
        versionId: db.id(),
        lessonId: l.lessonId,
        versionNo:
          db.versions.filter(x => x.version.lessonId === l.lessonId).length + 1,
        state: 'Draft',
        publishedAt: null,
        stamp: uuid(),
      };
      db.versions.push({ version, draft: b });
      update(l, { draftVersionId: version.versionId, title: b.title });
      return reply(version);
    }
    case 'T13': {
      requireStamp(v.version, stamp);
      if (v.version.state !== 'Draft') invalid();
      const { expectedStamp, ...draft } = b;
      check(db, l, b.blocks);
      v.draft = draft;
      update(l, { title: b.title });
      return reply(update(v.version, {}));
    }
    case 'T14':
      return reply({ lesson: l, ...v });
    case 'T15': {
      requireStamp(v.version, stamp);
      if (
        v.version.state !== 'Draft' ||
        (l.classId &&
          !['Open', 'Closed'].includes(
            db.classes.find(x => x.classId === l.classId)?.effectiveState
          ))
      )
        invalid();
      check(db, l, v.draft.blocks);
      const old = db.versions.find(
        x => x.version.versionId === l.liveVersionId
      );
      if (old) old.version.state = 'Retired';
      update(l, {
        liveVersionId: v.version.versionId,
        draftVersionId: null,
        title: v.draft.title,
      });
      const modes = {
        Typing: 'Typing',
        Pronounce: 'ListenSpeak',
        Sentence: 'ViEn',
        Passage: 'Read',
        News: 'Read',
        Vocab: 'Flashcards',
      };
      const defaultMode = modes[l.module] ?? 'Standard';
      const hasQuiz = v.draft.blocks.some(b => b.kind === 'Quiz');
      const availableModes = [defaultMode];
      const typing = v.draft.blocks.filter(b => b.kind === 'Typing');
      if (
        l.module === 'Typing' &&
        typing.length &&
        typing.every(b => b.assetId)
      )
        availableModes.push('Dictation', 'Shadowing');
      if (!l.classId && hasQuiz) availableModes.push('Quiz');
      if (v.draft.blocks.some(b => b.kind === 'Translation') && !l.classId)
        availableModes.push('ViEn', 'EnVi');
      const lesson = {
        ...pick(l, 'lessonId module classId title'),
        ...pick(v.draft, 'cefr minutes topicIds'),
        versionId: l.liveVersionId,
        rule: v.draft.completionRule,
        blocks: v.draft.blocks.map(draftBlock),
        availableModes: [...new Set(availableModes)],
        defaultMode,
      };
      db.lessons = [
        ...db.lessons.filter(x => x.lessonId !== l.lessonId),
        lesson,
      ];
      return reply(update(v.version, { state: 'Live', publishedAt: now() }));
    }
    case 'T16': {
      if (
        b.purpose === 'Credential'
          ? !can('teacher.apply')
          : !can('selfstudy.edit') &&
            !can('lesson.edit.own') &&
            !can('lesson.edit.all')
      )
        deny();
      if (
        !b.file.type.startsWith(b.kind.toLowerCase() + '/') ||
        b.file.type.includes('svg') ||
        !b.file.size
      )
        fail(415, 'media.unsupported');
      const a = {
        assetId: db.id(),
        kind: b.kind,
        purpose: b.purpose,
        state: 'Ready',
        durationMs: null,
      };
      db.assets.set(a.assetId, {
        asset: a,
        owner: account,
        data: Buffer.from(await b.file.arrayBuffer()),
        type: b.file.type,
      });
      return reply(a);
    }
    case 'T17': {
      const a = db.assets.get(path.assetId);
      if (!a || (a.owner !== account && !can('teacher.manage'))) missing();
      return reply(a.asset);
    }
    case 'T22': {
      const u = db.applications.find(x => x.userId === path.userId);
      if (
        !u?.credentialAssetIds.includes(path.assetId) ||
        (u.userId !== account && !can('teacher.manage'))
      )
        missing();
      return asset(ctx, path.assetId);
    }
  }
}
