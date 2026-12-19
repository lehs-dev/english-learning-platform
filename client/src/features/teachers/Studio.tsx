import { KnowledgeEditor } from '../staff/KnowledgeEditor';
import { SkillArt } from '../../shared/ui/SkillArt';
import { artFor } from '../learner/lessonLabels';
import { useRef, useState, useEffect } from 'react';
import { List, Remote, Status, fields, Search } from '../../shared/ui/Remote';
import { Document } from '../../shared/ui/Document';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { useAccount } from '../../shared/api/session';
import type { Schema } from '../../shared/api/v2';
import { levels, modules } from '../learner/Library';

export function Upload({
  kind,
  purpose,
  done,
}: {
  kind: Schema['AssetKind'];
  purpose: Schema['AssetPurpose'];
  done: (assetId: string) => void;
}) {
  const job = useCommand(),
    [asset, set] = useState<Schema['Asset']>();
  const latest = useRef(done);
  useEffect(() => {
    latest.current = done;
  }, [done]);
  const data = useQuery(
    'getAssetStatus',
    asset?.state === 'Pending' ? { path: { assetId: asset.assetId } } : null
  );
  function receive(a: Schema['Asset']) {
    set(a);
    if (a.state === 'Ready') latest.current(a.assetId);
  }
  useEffect(() => {
    if (!data.value) return;
    if (data.value.state !== 'Pending') receive(data.value);
    else {
      const timer = setTimeout(data.reload, 2000);
      return () => clearTimeout(timer);
    }
  }, [data.value]);
  return (
    <div>
      <label>
        Tải {kind === 'Image' ? 'ảnh' : kind === 'Audio' ? 'âm thanh' : 'video'}{' '}
        từ máy
        <input
          type="file"
          accept={kind.toLowerCase() + '/*'}
          disabled={job.busy || (asset?.state === 'Pending' && !data.error)}
          onChange={e => {
            const file = e.target.files?.[0];
            if (file) {
              set(undefined);
              e.target.value = '';
              job.run(
                'uploadAsset',
                { body: { file, kind, purpose } },
                receive
              );
            }
          }}
        />
      </label>
      <Status job={job} />
      {asset && (
        <p role="status">
          {
            {
              Ready: 'Sẵn sàng',
              Pending: 'Đang xử lý',
              Blocked: 'Tệp bị chặn',
            }[asset.state]
          }
        </p>
      )}
      {data.error && (
        <button
          type="button"
          onClick={data.reload}
        >
          Kiểm tra lại
        </button>
      )}
    </div>
  );
}
type Lesson = Schema['Lesson'];
type Block = Schema['BlockDraft'];
type Draft = Schema['DraftInput'];
export function Studio({
  course,
  classId = course?.classId,
}: {
  course?: Schema['ManagedClass'];
  classId?: string;
}) {
  const { can } = useAccount(),
    job = useCommand(),
    [selected, set] = useState<Lesson>(),
    [changing, changeVisibility] = useState<string>(),
    [q, search] = useState(''),
    [module, filter] = useState<Schema['Module']>(),
    [visibility, display] = useState<Schema['Visibility']>(),
    editor = useRef<HTMLDivElement>(null),
    [blockedRevision, refreshList] = useState(0),
    [rev, refresh] = useState(0);
  const readOnlyClass =
    !!course && ['Archived', 'Hidden'].includes(course.effectiveState);
  const edit =
      !readOnlyClass &&
      can(
        course
          ? 'lesson.edit.own'
          : classId
            ? 'lesson.edit.all'
            : 'selfstudy.edit'
      ),
    publish = can(
      course
        ? 'lesson.publish.own'
        : classId
          ? 'lesson.publish.all'
          : 'selfstudy.publish'
    );
  useEffect(() => {
    if (selected) editor.current?.scrollIntoView({ block: 'start' });
  }, [selected?.lessonId, rev]);
  function open(l: Lesson) {
    set(l);
    refresh(v => v + 1);
  }
  return (
    <section className="sheet studio">
      <header className="paper mint graph bar">
        <h2>
          <SkillArt kind={classId ? 'Teacher' : 'Vocabulary'} />
          {classId ? 'Bài học trong lớp #' + classId : 'Biên soạn học liệu'}
        </h2>
        {edit && (
          <form
            className="bar"
            onSubmit={e => {
              const get = fields(e);
              job.run(
                'createLesson',
                {
                  body: classId
                    ? {
                        module: 'Class',
                        classId,
                        sectionKey: get('section') || undefined,
                        sortNo: course ? undefined : Number(get('order')),
                      }
                    : { module: get('module') as Schema['Module'] },
                },
                open
              );
            }}
          >
            {course ? (
              <select
                aria-label="Chương"
                name="section"
              >
                <option value="">Không chia chương</option>
                {course.sections.map(s => (
                  <option
                    key={s.sectionKey}
                    value={s.sectionKey}
                  >
                    {s.title}
                  </option>
                ))}
              </select>
            ) : classId ? (
              <label>
                Thứ tự bài
                <input
                  type="number"
                  name="order"
                  required
                  min="1"
                />
              </label>
            ) : (
              <select
                aria-label="Kỹ năng"
                name="module"
              >
                {Object.entries(modules)
                  .filter(([k]) => k !== 'Class')
                  .map(([k, v]) => (
                    <option
                      key={k}
                      value={k}
                    >
                      {v}
                    </option>
                  ))}
              </select>
            )}
            <button
              className="primary"
              disabled={job.busy}
            >
              Tạo bài học
            </button>
          </form>
        )}
      </header>
      <Status job={job} />
      {readOnlyClass && (
        <p>Lớp đã ẩn hoặc lưu trữ. Bạn chỉ có thể xem lại học liệu.</p>
      )}
      {selected && (
        <div
          className="studio-editor"
          ref={editor}
        >
          <Editor
            key={selected.lessonId + ':' + rev}
            lesson={selected}
            classState={course?.effectiveState}
            edit={edit && (!course || selected.visibility === 'Active')}
            publish={
              (!course || selected.visibility === 'Active') &&
              publish &&
              (!course || ['Open', 'Closed'].includes(course.effectiveState))
            }
            saved={open}
            onBlocked={() => refreshList(v => v + 1)}
          />
        </div>
      )}
      <div className="bar studio-search">
        <h2>
          <SkillArt kind="Reading" />
          Danh sách bài học.
        </h2>
        <Search
          label="Tìm theo tên bài"
          onSearch={search}
        />
        {!classId && (
          <select
            aria-label="Lọc theo kỹ năng"
            value={module ?? ''}
            onChange={e =>
              filter((e.target.value as Schema['Module']) || undefined)
            }
          >
            <option value="">Tất cả kỹ năng</option>
            {Object.entries(modules)
              .filter(([m]) => m !== 'Class')
              .map(([m, label]) => (
                <option
                  key={m}
                  value={m}
                >
                  {label}
                </option>
              ))}
          </select>
        )}
        <select
          aria-label="Lọc hiển thị"
          value={visibility ?? ''}
          onChange={e =>
            display((e.target.value as Schema['Visibility']) || undefined)
          }
        >
          <option value="">Mọi trạng thái</option>
          <option value="Active">Đang hiện</option>
          <option value="Hidden">Đã ẩn</option>
          <option value="Archived">Lưu trữ</option>
        </select>
      </div>
      <List
        key={rev + ':' + blockedRevision}
        id="listStudioLessons"
        input={{ query: { classId, q: q || undefined, module, visibility } }}
        empty="Không có bài học phù hợp."
        render={l => (
          <div
            className="bar catalog-lesson"
            key={l.lessonId}
            aria-current={
              selected?.lessonId === l.lessonId ? 'true' : undefined
            }
          >
            <div className="byline">
              <SkillArt kind={artFor(l.module)} />
              <div>
                <b>{l.title ?? 'Chưa đặt tên'}</b>
                <small>
                  {modules[l.module]} · #{l.lessonId}
                </small>
              </div>
            </div>
            <span
              className={
                'state ' +
                (l.visibility !== 'Active'
                  ? 'Hidden'
                  : l.draftVersionId
                    ? 'Pending'
                    : l.liveVersionId
                      ? 'Open'
                      : 'Draft')
              }
            >
              {l.visibility === 'Archived'
                ? 'Lưu trữ'
                : l.visibility === 'Hidden'
                  ? 'Đã ẩn'
                  : l.draftVersionId
                    ? 'Bản nháp'
                    : l.liveVersionId
                      ? 'Đã phát hành'
                      : 'Chưa soạn'}
            </span>
            {(edit || l.draftVersionId || l.liveVersionId) && (
              <button onClick={() => set(l)}>Mở bài</button>
            )}
            {can('lesson.hide') &&
              l.visibility !== 'Archived' &&
              (changing === l.lessonId ? (
                <form
                  className="bar visibility-form"
                  onSubmit={e => {
                    const reason = fields(e)('reason').trim();
                    if (!reason || job.busy) return;
                    job.run(
                      'setLessonVisibility',
                      {
                        path: { lessonId: l.lessonId },
                        body: {
                          expectedStamp: l.stamp,
                          visibility:
                            l.visibility === 'Active' ? 'Hidden' : 'Active',
                          reason,
                        },
                      },
                      () => {
                        changeVisibility(undefined);
                        set(undefined);
                        refresh(v => v + 1);
                        job.notify('Đã cập nhật hiển thị.');
                      }
                    );
                  }}
                >
                  <label>
                    Lý do thay đổi hiển thị
                    <input
                      name="reason"
                      required
                      pattern=".*\S.*"
                      maxLength={400}
                      autoFocus
                    />
                  </label>
                  <button
                    className="primary"
                    disabled={job.busy}
                  >
                    {l.visibility === 'Active'
                      ? 'Xác nhận ẩn'
                      : 'Xác nhận hiện'}
                  </button>
                  <button
                    type="button"
                    disabled={job.busy}
                    onClick={() => changeVisibility(undefined)}
                  >
                    Hủy
                  </button>
                  <Status job={job} />
                </form>
              ) : (
                <button
                  disabled={job.busy}
                  onClick={() => changeVisibility(l.lessonId)}
                >
                  {l.visibility === 'Active' ? 'Ẩn bài' : 'Hiện bài'}
                </button>
              ))}
            {classId &&
              l.visibility === 'Active' &&
              (course
                ? ['Open', 'Closed'].includes(course.effectiveState)
                : can('comment.moderate.all')) &&
              l.liveVersionId && (
                <a href={'#/comments/' + classId + '/' + l.lessonId}>
                  Thảo luận
                </a>
              )}
          </div>
        )}
      />
    </section>
  );
}
function requiresSubmission(block: Block) {
  return (
    block.required && ['Typing', 'Translation', 'Quiz'].includes(block.kind)
  );
}

function draftGuidance(
  publish: boolean,
  classState: Schema['ClassState'] | undefined,
  visibility: Lesson['visibility']
) {
  if (classState === 'Hidden' || classState === 'Archived')
    return 'Bạn chỉ có thể xem lại bài trong lớp đã ẩn hoặc lưu trữ.';
  if (classState && visibility !== 'Active')
    return 'Bài cần được hiển thị trong lớp trước khi xuất bản.';
  if (classState === 'Draft' || classState === 'Returned')
    return 'Vào Tổng quan của lớp → Gửi duyệt. Khi lớp được duyệt, mở lại bài để xuất bản.';
  if (classState === 'Pending')
    return 'Lớp đang chờ duyệt. Khi lớp được duyệt, mở lại bài để xuất bản.';
  return publish
    ? 'Lưu thay đổi rồi chọn Xuất bản.'
    : 'Cần người có quyền xuất bản bài này.';
}

function Editor({
  lesson,
  classState,
  edit,
  publish,
  saved,
  onBlocked,
}: {
  lesson: Lesson;
  classState?: Schema['ClassState'];
  edit: boolean;
  publish: boolean;
  saved: (l: Lesson) => void;
  onBlocked: () => void;
}) {
  const { can } = useAccount();
  const job = useCommand(),
    versionId = lesson.draftVersionId ?? lesson.liveVersionId,
    lessonId = lesson.lessonId;
  const data = useQuery(
    'previewDraft',
    versionId ? { path: { lessonId, versionId } } : null
  );
  const topics = useQuery(
    'listEditorialTopics',
    !lesson.classId && edit ? {} : null
  );
  const [draft, set] = useState<Draft>(),
    [conflict, mark] = useState(false);
  const base = draft ??
    data.value?.draft ?? {
      title: '',
      minutes: 10,
      cefr: 'B1',
      completionRule:
        lesson.module === 'Vocab'
          ? 'CardsOrQuiz'
          : ['Typing', 'Sentence'].includes(lesson.module)
            ? 'AllRequired'
            : 'Manual',
      topicIds: [],
      blocks: [],
    };
  const blocks = base.blocks;
  const graded = !lesson.classId && blocks.some(requiresSubmission);
  const publicationIssue =
    base.completionRule === 'Manual' && graded
      ? 'Có câu bắt buộc. Chọn “Nộp đủ câu” rồi lưu lại bản nháp.'
      : base.completionRule === 'AllRequired' && !blocks.some(b => b.required)
        ? 'Đánh dấu ít nhất một phần bắt buộc trước khi xuất bản.'
        : base.completionRule === 'CardsOrQuiz' &&
            !blocks.some(b => b.kind === 'Card' || b.kind === 'Quiz')
          ? 'Thêm thẻ từ hoặc trắc nghiệm trước khi xuất bản.'
          : '';
  const path = { lessonId },
    expectedStamp = data.value?.version.stamp;
  function save(v: Schema['Version']) {
    saved({
      ...lesson,
      title: base.title,
      draftVersionId: v.state === 'Draft' ? v.versionId : null,
      liveVersionId: v.state === 'Live' ? v.versionId : lesson.liveVersionId,
    });
  }
  function patch(p: Partial<Draft>) {
    const next = { ...base, ...p };
    if (
      !lesson.classId &&
      p.blocks &&
      next.completionRule === 'Manual' &&
      p.blocks.some(requiresSubmission)
    ) {
      next.completionRule = 'AllRequired';
    }
    set(next);
  }
  function replace(i: number, b: Block) {
    patch({ blocks: blocks.map((x, j) => (i === j ? b : x)) });
  }
  if (versionId && !data.value)
    return <Remote data={data}>{() => null}</Remote>;
  return (
    <>
      {import.meta.env.MODE !== 'mock' &&
        edit &&
        !draft &&
        !lesson.classId &&
        lesson.draftVersionId &&
        expectedStamp &&
        can('selfstudy.edit') && (
          <KnowledgeEditor
            key={lesson.draftVersionId}
            lessonId={lessonId}
            versionId={lesson.draftVersionId}
            blocks={blocks}
            stamp={expectedStamp}
            module={lesson.module}
            refresh={data.reload}
          />
        )}
      <form
        onSubmit={e => {
          e.preventDefault();
          if (!edit || conflict) return;
          const body = {
            ...base,
            blocks: blocks.map(block => {
              const copy = { ...block };
              if ('textEn' in copy && !copy.textEn?.trim()) delete copy.textEn;
              if ('textVi' in copy && !copy.textVi?.trim()) delete copy.textVi;
              return copy;
            }),
          };
          if (lesson.draftVersionId && expectedStamp)
            job.run(
              'replaceDraft',
              {
                path: { lessonId, versionId: lesson.draftVersionId },
                body: { ...body, expectedStamp },
              },
              save,
              e => {
                if (e.code === 'resource.changed') mark(true);
                return false;
              }
            );
          else job.run('createDraft', { path, body }, save);
        }}
      >
        <div className="bar">
          <h2>
            <SkillArt kind={artFor(lesson.module)} />
            {base.title || 'Bài học mới'}
          </h2>
          <small>
            Bài #{lessonId} · {base.cefr} · {blocks.length} phần{' '}
            {data.value && ' · Phiên bản ' + data.value.version.versionNo}
          </small>
        </div>
        {data.value?.version.state === 'Draft' && (
          <p
            role="status"
            className="slip"
          >
            Bản nháp chưa hiển thị cho học viên.{' '}
            {draftGuidance(publish, classState, lesson.visibility)}
          </p>
        )}
        {data.value?.version.state === 'Live' && !lesson.classId && (
          <div
            className="slip"
            role="status"
          >
            {lesson.visibility === 'Active' ? (
              <>
                Đã phát hành · {base.cefr}. Lượt học mới dùng phiên bản này.
                Lượt đang học giữ phiên bản cũ.
                <br />
                Đường dẫn học viên{' '}
                <code style={{ overflowWrap: 'anywhere' }}>
                  {location.origin}/#/study/{lessonId}
                </code>
              </>
            ) : (
              'Bài đang ẩn với học viên.'
            )}
          </div>
        )}
        <fieldset
          className="stack"
          disabled={!edit || job.busy}
        >
          <label>
            Tiêu đề
            <input
              required
              value={base.title}
              onChange={e => patch({ title: e.target.value })}
            />
          </label>
          {lesson.module === 'News' && (
            <div className="bar">
              <label>
                Tên nguồn
                <input
                  maxLength={180}
                  value={base.sourceName ?? ''}
                  onChange={e =>
                    patch({ sourceName: e.target.value || undefined })
                  }
                />
              </label>
              <label>
                Đường dẫn nguồn
                <input
                  type="url"
                  maxLength={900}
                  pattern="https?://.+"
                  value={base.sourceUrl ?? ''}
                  onChange={e =>
                    patch({ sourceUrl: e.target.value || undefined })
                  }
                />
              </label>
            </div>
          )}
          <div className="bar">
            <label>
              Trình độ
              <select
                value={base.cefr}
                onChange={e =>
                  patch({ cefr: e.target.value as Schema['Level'] })
                }
              >
                {levels.map(l => (
                  <option key={l}>{l}</option>
                ))}
              </select>
            </label>
            <label>
              Phút dự kiến
              <input
                type="number"
                required
                min="1"
                max="32767"
                value={base.minutes}
                onChange={e => patch({ minutes: Number(e.target.value) })}
              />
            </label>
            {!lesson.classId && (
              <>
                {' '}
                <label>
                  Hoàn thành
                  <select
                    aria-label="Hoàn thành"
                    value={base.completionRule}
                    onChange={e =>
                      patch({
                        completionRule: e.target
                          .value as Schema['CompletionRule'],
                      })
                    }
                  >
                    {!['Typing', 'Sentence', 'Vocab'].includes(
                      lesson.module
                    ) && (
                      <option
                        value="Manual"
                        disabled={graded}
                      >
                        Tự xác nhận
                      </option>
                    )}
                    <option value="AllRequired">Nộp đủ câu</option>
                    {lesson.module === 'Vocab' && (
                      <option value="CardsOrQuiz">Thẻ hoặc trắc nghiệm</option>
                    )}
                  </select>
                </label>
                {edit && (
                  <Remote data={topics}>
                    {({ items }) => (
                      <details>
                        <summary>
                          Chủ đề ·{' '}
                          {items
                            .filter(t => base.topicIds.includes(t.topicId))
                            .map(t => t.title)
                            .join(', ') || 'Chọn chủ đề'}
                        </summary>
                        <div className="bar">
                          {items.map(t => (
                            <label
                              key={t.topicId}
                              className="option"
                            >
                              <input
                                type="checkbox"
                                checked={base.topicIds.includes(t.topicId)}
                                onChange={e =>
                                  patch({
                                    topicIds: e.target.checked
                                      ? [...base.topicIds, t.topicId]
                                      : base.topicIds.filter(
                                          id => id !== t.topicId
                                        ),
                                  })
                                }
                              />
                              {t.title}
                            </label>
                          ))}
                        </div>
                      </details>
                    )}
                  </Remote>
                )}
              </>
            )}
          </div>
          {blocks.map((b, i) => (
            <article key={i + b.kind}>
              <div className="bar">
                <h3>
                  <SkillArt
                    kind={
                      b.kind === 'Quiz'
                        ? 'Grammar'
                        : b.kind === 'Video'
                          ? 'Video'
                          : b.kind === 'Document'
                            ? 'Reading'
                            : artFor(lesson.module)
                    }
                  />
                  Phần {i + 1} · {types[b.kind]}
                </h3>
                {edit && (
                  <>
                    <button
                      type="button"
                      disabled={!i}
                      onClick={() => {
                        const copy = blocks.slice();
                        copy.splice(i, 1);
                        copy.splice(i - 1, 0, b);
                        patch({ blocks: copy });
                      }}
                    >
                      ↑ Đưa lên
                    </button>
                    <button
                      type="button"
                      onClick={() =>
                        patch({ blocks: blocks.filter((_, j) => j !== i) })
                      }
                    >
                      Xóa phần
                    </button>
                  </>
                )}
              </div>
              <BlockEditor
                block={b}
                change={x => replace(i, x)}
                edit={edit}
              />
              {!lesson.classId && (
                <label className="option">
                  <input
                    type="checkbox"
                    checked={b.required}
                    onChange={e =>
                      replace(i, { ...b, required: e.target.checked })
                    }
                  />
                  Bắt buộc
                </label>
              )}
            </article>
          ))}
          {edit && (
            <div className="bar add-block">
              {(Object.keys(types) as Block['kind'][])
                .filter(
                  k =>
                    !lesson.classId || ['Document', 'Video', 'Quiz'].includes(k)
                )
                .map(k => (
                  <button
                    type="button"
                    key={k}
                    onClick={() => patch({ blocks: [...blocks, blank(k)] })}
                  >
                    + {types[k]}
                  </button>
                ))}
            </div>
          )}
        </fieldset>
        <Status job={job} />
        {publicationIssue && blocks.length > 0 && (
          <p role="alert">{publicationIssue}</p>
        )}
        {conflict && (
          <>
            <p>Bản đang soạn được giữ tại đây. Đối chiếu trước khi lưu lại.</p>
            <button
              type="button"
              onClick={() => {
                data.reload();
                mark(false);
              }}
            >
              Đọc phiên bản mới để đối chiếu
            </button>
          </>
        )}
        {draft && data.value && (
          <details>
            <summary>Nội dung đã lưu trên máy chủ</summary>
            {data.value.draft.title}
            {data.value.draft.blocks.map((b, i) => (
              <BlockEditor
                key={i}
                block={b}
                edit={false}
                change={() => {}}
              />
            ))}
          </details>
        )}
        {edit && (
          <button
            className="primary"
            disabled={
              job.busy ||
              !blocks.length ||
              conflict ||
              blocks.some(b => 'assetId' in b && b.assetId === '')
            }
          >
            Lưu bản nháp
          </button>
        )}
        {can('lesson.hide') &&
          versionId &&
          expectedStamp &&
          data.value?.version.state === 'Live' && (
            <button
              type="button"
              disabled={job.busy || !!draft}
              onClick={() => {
                const reason = prompt(
                  'Chặn truy cập phiên bản này kể cả với lượt đang học. Nhập lý do để xác nhận.'
                )?.trim();
                if (reason)
                  job.run(
                    'blockVersion',
                    {
                      path: { lessonId, versionId },
                      body: { expectedStamp, reason },
                    },
                    () => {
                      data.reload();
                      onBlocked();
                      job.notify('Đã chặn phiên bản.');
                    }
                  );
              }}
            >
              Chặn phiên bản
            </button>
          )}
        {data.value?.version.state === 'Blocked' && (
          <p role="status">Phiên bản đã bị chặn.</p>
        )}
        {publish && lesson.draftVersionId && expectedStamp && (
          <button
            type="button"
            disabled={job.busy || !!draft || !!publicationIssue}
            onClick={() =>
              job.run(
                'publishLesson',
                {
                  path: { lessonId, versionId: lesson.draftVersionId! },
                  body: { expectedStamp },
                },
                save
              )
            }
          >
            Xuất bản
          </button>
        )}
      </form>
    </>
  );
}
const types = {
  Document: 'Tài liệu',
  Video: 'Video',
  Quiz: 'Trắc nghiệm',
  Typing: 'Gõ câu',
  Translation: 'Dịch',
  Sound: 'Âm mẫu',
  Audio: 'Âm thanh',
  Card: 'Thẻ từ',
  Text: 'Văn bản',
};
function blank(kind: Block['kind']): Block {
  switch (kind) {
    case 'Document':
      return { kind, required: false, markdown: '' };
    case 'Quiz':
      return {
        kind,
        required: false,
        textEn: '',
        choices: [
          { label: '', isCorrect: true },
          { label: '', isCorrect: false },
        ],
      };
    case 'Typing':
    case 'Translation':
      return { kind, required: true, textEn: '', textVi: '', unit: 'Sentence' };
    case 'Sound':
      return { kind, required: false, soundId: '', assetId: '' };
    case 'Card':
      return { kind, required: true, senseId: '' };
    case 'Text':
      return { kind, required: false, textEn: '' };
    default:
      return { kind, required: false, assetId: '' };
  }
}
function BlockEditor({
  block: b,
  change,
  edit,
}: {
  block: Block;
  change: (x: Block) => void;
  edit: boolean;
}) {
  const ref = useRef<HTMLTextAreaElement>(null);
  if (b.kind === 'Document') {
    const format = (prefix: string, end = '') => {
      const el = ref.current!;
      const { selectionStart: start, selectionEnd: stop, value } = el;
      const selected = value.slice(start, stop);
      const lineBreak =
        !end && start > 0 && value[start - 1] !== '\n' ? '\n' : '';
      const text =
        prefix === '- ' ? selected.replace(/\n(?=.)/g, '\n- ') : selected;
      const before = lineBreak + prefix;
      el.setRangeText(before + text + end, start, stop, 'end');
      change({ ...b, markdown: el.value });
      el.focus();
      // With no selection the next keystroke belongs inside the formatting.
      const cursor = start + before.length + text.length;
      el.setSelectionRange(cursor, cursor);
    };
    return (
      <>
        {edit && (
          <>
            <div className="bar">
              <button
                type="button"
                onClick={() => format('## ')}
              >
                Tiêu đề
              </button>
              <button
                type="button"
                onClick={() => format('**', '**')}
              >
                In đậm
              </button>
              <button
                type="button"
                onClick={() => format('- ')}
              >
                Danh sách
              </button>
            </div>
            <label>
              Markdown
              <textarea
                ref={ref}
                required
                value={b.markdown}
                onChange={e => change({ ...b, markdown: e.target.value })}
              />
            </label>
          </>
        )}
        <Document text={b.markdown} />
      </>
    );
  }
  if (b.kind === 'Video' || b.kind === 'Audio')
    return (
      <>
        {b.assetId && <p>Tệp #{b.assetId}</p>}
        {edit && (
          <Upload
            purpose="Lesson"
            kind={b.kind}
            done={assetId => change({ ...b, assetId })}
          />
        )}
      </>
    );
  return (
    <div className="stack">
      <fieldset
        disabled={!edit}
        className="stack"
      >
        {(b.kind === 'Typing' || b.kind === 'Translation') && (
          <label>
            Đơn vị luyện tập
            <select
              value={b.unit}
              onChange={e =>
                change({ ...b, unit: e.target.value as Schema['Unit'] })
              }
            >
              <option value="Word">Từ</option>
              <option value="Phrase">Mảnh câu</option>
              <option value="Sentence">Câu</option>
              <option value="Paragraph">Đoạn văn</option>
            </select>
          </label>
        )}
        {b.kind === 'Typing' && edit && (
          <details>
            <summary>
              Âm mẫu nghe chép {b.assetId ? '· #' + b.assetId : ''}
            </summary>
            <Upload
              purpose="Lesson"
              kind="Audio"
              done={assetId => change({ ...b, assetId })}
            />
          </details>
        )}
        <label>
          Tiếng Anh
          <input
            required={
              b.kind === 'Typing' ||
              b.kind === 'Translation' ||
              (b.kind !== 'Card' && b.kind !== 'Sound' && !b.textVi)
            }
            value={'textEn' in b ? (b.textEn ?? '') : ''}
            onChange={e => change({ ...b, textEn: e.target.value })}
          />
        </label>
        <label>
          Tiếng Việt
          <input
            required={b.kind === 'Typing' || b.kind === 'Translation'}
            value={b.textVi ?? ''}
            onChange={e => change({ ...b, textVi: e.target.value })}
          />
        </label>
        {['Quiz', 'Typing', 'Translation'].includes(b.kind) && (
          <label>
            Gợi ý riêng (tùy chọn)
            <input
              maxLength={800}
              value={b.hint ?? ''}
              onChange={e =>
                change({
                  ...b,
                  hint: e.target.value.trim() ? e.target.value : undefined,
                })
              }
            />
          </label>
        )}
        {b.kind === 'Quiz' && (
          <>
            {b.choices.map((c, i) => (
              <div
                key={i}
                className="bar quiz-choice"
              >
                <span aria-hidden="true">
                  {i < 26 ? String.fromCharCode(65 + i) : i + 1}
                </span>
                <input
                  aria-label={'Lựa chọn ' + (i + 1)}
                  required
                  value={c.label}
                  onChange={e =>
                    change({
                      ...b,
                      choices: b.choices.map((x, n) =>
                        i === n ? { ...x, label: e.target.value } : x
                      ),
                    })
                  }
                />
                <label className="option">
                  <input
                    type="radio"
                    checked={c.isCorrect}
                    onChange={() =>
                      change({
                        ...b,
                        choices: b.choices.map((x, n) => ({
                          ...x,
                          isCorrect: i === n,
                        })),
                      })
                    }
                  />
                  Đáp án đúng
                </label>
                {edit && b.choices.length > 2 && (
                  <button
                    type="button"
                    aria-label={'Xóa lựa chọn ' + (i + 1)}
                    onClick={() => {
                      const choices = b.choices.filter((_, n) => n !== i);
                      if (c.isCorrect)
                        choices[0] = { ...choices[0], isCorrect: true };
                      change({ ...b, choices });
                    }}
                  >
                    ×
                  </button>
                )}
              </div>
            ))}
            {edit && (
              <button
                type="button"
                onClick={() =>
                  change({
                    ...b,
                    choices: [...b.choices, { label: '', isCorrect: false }],
                  })
                }
              >
                Thêm lựa chọn
              </button>
            )}
          </>
        )}
        {b.kind === 'Card' && edit && (
          <SensePicker
            pick={(senseId, textEn, textVi) =>
              change({ ...b, senseId, textEn, textVi })
            }
          />
        )}
        {b.kind === 'Card' && (
          <label>
            Mã nghĩa
            <input
              required
              value={b.senseId}
              onChange={e => change({ ...b, senseId: e.target.value })}
            />
          </label>
        )}
        {b.kind === 'Sound' && (
          <SoundPicker
            value={b.soundId}
            onPick={soundId => change({ ...b, soundId })}
          />
        )}
        {b.kind === 'Sound' && b.assetId && <p>Tệp #{b.assetId}</p>}
        {edit && b.kind === 'Sound' && (
          <Upload
            purpose="Pronunciation"
            kind="Audio"
            done={assetId => change({ ...b, assetId })}
          />
        )}
      </fieldset>
    </div>
  );
}

function SensePicker({
  pick,
}: {
  pick: (senseId: string, headword: string, meaning: string) => void;
}) {
  const [term, type] = useState(''),
    [q, find] = useState(''),
    [id, select] = useState('');
  const matches = useQuery(
    'searchDictionary',
    q ? { query: { q, direction: 'EnVi', limit: 8 } } : null
  );
  const word = useQuery('getWord', id ? { path: { wordId: id } } : null);
  return (
    <details>
      <summary>Chọn nghĩa từ từ điển</summary>
      <div className="bar">
        <input
          placeholder="Tìm từ tiếng Anh"
          aria-label="Tìm từ tiếng Anh"
          value={term}
          onChange={e => type(e.target.value)}
          onKeyDown={e => {
            if (e.key === 'Enter') {
              e.preventDefault();
              select('');
              find(term.trim());
            }
          }}
        />
        <button
          type="button"
          disabled={!term.trim()}
          onClick={() => {
            select('');
            find(term.trim());
          }}
        >
          Tra từ
        </button>
      </div>
      {q && (
        <Remote data={matches}>
          {r => (
            <div className="bar">
              {!r.items.length && 'Không có từ đã xuất bản.'}
              {r.items.map(w => (
                <button
                  type="button"
                  key={w.wordId}
                  onClick={() => select(w.wordId)}
                >
                  {w.headword} · #{w.wordId}
                </button>
              ))}
            </div>
          )}
        </Remote>
      )}
      {id && (
        <Remote data={word}>
          {w => (
            <div className="stack">
              {w.groups.flatMap(g =>
                g.senses.map(s => (
                  <button
                    type="button"
                    key={s.senseId}
                    onClick={() => pick(s.senseId, w.headword, s.meaningVi)}
                  >
                    {g.partOfSpeech} · {s.meaningVi} · #{s.senseId}
                  </button>
                ))
              )}
            </div>
          )}
        </Remote>
      )}
    </details>
  );
}

function SoundPicker({
  value,
  onPick,
}: {
  value: string;
  onPick: (id: string) => void;
}) {
  const us = useQuery('listSounds', { query: { accent: 'US' } });
  const uk = useQuery('listSounds', { query: { accent: 'UK' } });
  const sounds = [...(us.value?.items ?? []), ...(uk.value?.items ?? [])];
  return (
    <>
      <label>
        Âm IPA
        <select
          required
          value={value}
          onChange={e => onPick(e.target.value)}
        >
          <option value="">Chọn âm và giọng</option>
          {value && !sounds.some(s => s.soundId === value) && (
            <option value={value}>Âm #{value}</option>
          )}
          {sounds.map(s => (
            <option
              key={s.soundId}
              value={s.soundId}
            >
              {s.symbol} · {s.accent} · {s.category}
            </option>
          ))}
        </select>
      </label>
      {(us.error || uk.error) && (
        <button
          type="button"
          onClick={() => {
            us.reload();
            uk.reload();
          }}
        >
          Tải lại bảng IPA
        </button>
      )}
      {!sounds.length && !us.loading && !uk.loading && (
        <label>
          Mã âm
          <input
            required
            value={value}
            onChange={e => onPick(e.target.value)}
          />
        </label>
      )}
    </>
  );
}
