import { go } from '../../shared/navigation/useHashRoute';
import { SourceReview } from './SourceReview';
import { useState } from 'react';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { fields, Remote, Status, List } from '../../shared/ui/Remote';
import { useAccount } from '../../shared/api/session';
import type { Schema, Result } from '../../shared/api/v2';
import { levels } from '../learner/Library';
const ids = (s: string) => s.split(/[,\s]+/).filter(Boolean);
function Level({
  label,
  name,
  value,
}: {
  label: string;
  name: string;
  value?: string;
}) {
  return (
    <label>
      {label}
      <select
        name={name}
        defaultValue={value}
      >
        {levels.map(l => (
          <option key={l}>{l}</option>
        ))}
      </select>
    </label>
  );
}
export function Settings() {
  const data = useQuery('getPlanningSettings', {}),
    job = useCommand();
  return (
    <>
      <Status job={job} />
      <Remote data={data}>
        {s => (
          <form
            onSubmit={e =>
              job.run(
                'setPlanningSettings',
                {
                  body: {
                    expectedStamp: s.stamp,
                    minutesPerDayOptions: ids(fields(e)('minutes')).map(Number),
                  },
                },
                () => {
                  job.notify('Đã cập nhật mốc phút.');
                  data.reload();
                }
              )
            }
          >
            <label>
              Các mốc phút mỗi ngày
              <input
                name="minutes"
                required
                defaultValue={s.minutesPerDayOptions.join(', ')}
              />
            </label>
            <button>Lưu mốc phút</button>
          </form>
        )}
      </Remote>
      {[false, true].map(move => (
        <form
          key={String(move)}
          onSubmit={e => {
            const get = fields(e),
              sortNo = Number(get('order')),
              parentId = get('parent'),
              ok = (t: Schema['Topic']) =>
                job.notify('Đã lưu chủ đề ' + t.title + ' · #' + t.topicId);
            if (move)
              job.run(
                'moveTopic',
                {
                  path: { topicId: get('topic') },
                  body: { parentId: parentId || null, sortNo },
                },
                ok
              );
            else
              job.run(
                'createTopic',
                {
                  body: {
                    slug: get('slug'),
                    title: get('title'),
                    parentId: parentId || undefined,
                    sortNo,
                  },
                },
                ok
              );
          }}
        >
          {move ? (
            <label>
              Mã chủ đề
              <input
                required
                name="topic"
              />
            </label>
          ) : (
            <>
              <label>
                Tên chủ đề
                <input
                  name="title"
                  required
                />
              </label>
              <label>
                Slug
                <input
                  name="slug"
                  required
                />
              </label>
            </>
          )}
          <label>
            Mã chủ đề cha, để trống nếu ở gốc
            <input name="parent" />
          </label>
          <label>
            Thứ tự
            <input
              name="order"
              type="number"
              min="0"
              required
            />
          </label>
          <button>{move ? 'Di chuyển chủ đề' : 'Tạo chủ đề'}</button>
        </form>
      ))}
    </>
  );
}
export function Imports({ importId = '' }: { importId?: string }) {
  const recent = useQuery(
    'listVocabularyImports',
    import.meta.env.MODE !== 'mock' && !importId ? {} : null
  );
  const job = useCommand(),
    [source, selectSource] = useState<Schema['Collection']>('Oxford5000'),
    [rev, change] = useState(0);
  return (
    <>
      <form
        onSubmit={e => {
          const file = new FormData(e.currentTarget).get('file'),
            collection = fields(e)('collection') as Schema['Collection'];
          if (file instanceof File)
            job.run('importVocabulary', { body: { file, collection } }, r =>
              go('/imports/' + r.importId)
            );
        }}
      >
        <label>
          Danh sách nguồn
          <select
            name="collection"
            value={source}
            onChange={e => selectSource(e.target.value as Schema['Collection'])}
          >
            <option>Oxford3000</option>
            <option>Oxford5000</option>
          </select>
        </label>
        <div className="slip">
          <a
            href="/samples/EStudy-tu-vung.xlsx"
            download
          >
            Tải tệp Excel mẫu (.xlsx)
          </a>
          <p>
            Gồm 5 dòng để thử nhập, trong đó 1 dòng thiếu nghĩa để tập biên tập.
            Khi nhập danh sách riêng, thay các dòng mẫu và giữ hàng tiêu đề.
          </p>
        </div>
        <label>
          Tệp Excel
          <input
            type="file"
            name="file"
            onChange={e => {
              const name = e.target.files?.[0]?.name ?? '';
              if (/oxford[ _-]*5000/i.test(name)) selectSource('Oxford5000');
              else if (/oxford[ _-]*3000/i.test(name))
                selectSource('Oxford3000');
            }}
            required
            accept=".xlsx"
          />
        </label>
        <p>
          Trang tính đầu tiên · A–I gồm STT, từ, IPA Mỹ, loại từ, CEFR, nghĩa
          Việt, ví dụ, bản dịch và ghi chú. Nhập riêng từng bộ. Học viên chỉ
          thấy nội dung đã phát hành.
        </p>
        <button disabled={job.busy}>
          {job.busy ? 'Đang nhập…' : 'Nhập danh sách'}
        </button>
      </form>
      <Remote data={recent}>
        {({ items }) =>
          items.length ? (
            <section className="stack">
              <h2>Đợt nhập gần đây</h2>
              {items.map(b => (
                <a
                  key={b.importId}
                  className="slip"
                  href={'#/imports/' + b.importId}
                >
                  {b.collection} · Đợt #{b.importId} ·{' '}
                  {b.totalRows.toLocaleString('vi-VN')} dòng ·{' '}
                  {b.pendingRows.toLocaleString('vi-VN')} chờ duyệt →
                </a>
              ))}
            </section>
          ) : (
            <p>Chưa có đợt nhập. Tải tệp mẫu để thử.</p>
          )
        }
      </Remote>
      <form
        className="bar"
        onSubmit={e => {
          const batch = fields(e)('id');
          if (batch === importId) change(rev + 1);
          else go('/imports/' + batch);
        }}
      >
        <input
          required
          name="id"
          inputMode="numeric"
          pattern="[1-9][0-9]*"
          defaultValue={importId}
          aria-label="Mã đợt nhập"
          placeholder="Mã đợt nhập"
        />
        <button disabled={job.busy}>Mở đợt nhập</button>
      </form>
      <Status job={job} />
      {importId && (
        <small>Lưu đường dẫn này để tiếp tục duyệt đợt #{importId}.</small>
      )}
      {importId && import.meta.env.MODE !== 'mock' && (
        <SourceReview
          key={importId + ':' + rev}
          importId={importId}
        />
      )}
      {importId && import.meta.env.MODE === 'mock' && (
        <List
          key={rev}
          id="getVocabularyImport"
          input={{ path: { importId } }}
          header={({ batch: b }) => (
            <h2>
              #{b.importId} · {b.collection} · Đã duyệt {b.approvedRows}/
              {b.totalRows}
            </h2>
          )}
          render={r => (
            <form
              key={r.rowId}
              onSubmit={e => {
                const get = fields(e),
                  expectedStamp = r.stamp,
                  path = { importId, rowId: r.rowId };
                job.run(
                  'decideVocabularyRow',
                  {
                    path,
                    body:
                      (e.nativeEvent as SubmitEvent).submitter?.getAttribute(
                        'value'
                      ) === 'reject'
                        ? { decision: 'Reject', expectedStamp }
                        : {
                            decision: 'Approve',
                            expectedStamp,
                            wordId: get('word'),
                            topicIds: ids(get('topics')),
                            level: get('level') as Schema['Level'],
                          },
                  },
                  () => change(rev + 1)
                );
              }}
            >
              <h3>
                {r.sourceLabel} · {r.partOfSpeech} · {r.state}
              </h3>
              <p>{r.errors.join(', ')}</p>
              <label>
                Mã từ
                <input
                  name="word"
                  required
                  defaultValue={r.wordId ?? ''}
                />
              </label>
              <Level
                name="level"
                label="Trình độ"
                value={r.level}
              />
              <label>
                Mã chủ đề · Gợi ý {r.suggestedTopicIds.join(', ')}
                <input
                  name="topics"
                  required
                  defaultValue={(r.topicIds.length
                    ? r.topicIds
                    : r.suggestedTopicIds
                  ).join(', ')}
                />
              </label>
              <div className="bar">
                <button disabled={job.busy}>Duyệt mục</button>
                <button
                  value="reject"
                  formNoValidate
                  disabled={job.busy}
                >
                  Từ chối
                </button>
              </div>
            </form>
          )}
        />
      )}
    </>
  );
}
const skills: Record<Schema['Skill'], string> = {
  Typing: 'Gõ câu',
  Vocabulary: 'Từ vựng',
  Grammar: 'Ngữ pháp',
  Pronunciation: 'Phát âm',
  Reading: 'Đọc',
  Video: 'Video',
  Mixed: 'Tổng hợp',
};
function GroupLessons({ name, initial }: { name: string; initial?: string }) {
  const [text, set] = useState(initial ?? '');
  const [selecting, show] = useState(false);
  const [q, search] = useState('');
  const selected = ids(text);
  return (
    <>
      <label>
        Mã bài theo thứ tự, cách nhau bằng dấu phẩy
        <input
          name={name}
          required
          pattern="[1-9][0-9]{0,18}(?:[, ]+[1-9][0-9]{0,18})*"
          value={text}
          onChange={e => set(e.target.value)}
        />
      </label>
      <button
        type="button"
        aria-expanded={selecting}
        onClick={() => show(!selecting)}
      >
        {selecting ? 'Đóng danh sách' : 'Chọn từ kho học liệu'}
      </button>
      {selecting && (
        <>
          <label>
            Tìm bài học
            <input
              type="search"
              value={q}
              onKeyDown={e => {
                if (e.key === 'Enter') e.preventDefault();
              }}
              onChange={e => search(e.target.value)}
            />
          </label>
          <List
            id="listStudioLessons"
            input={{ query: { q, visibility: 'Active', limit: 8 } }}
            render={l => (
              <div
                className="bar"
                key={l.lessonId}
              >
                <span>
                  {l.title ?? 'Chưa đặt tên'} · #{l.lessonId}
                </span>
                {!l.liveVersionId || l.classId ? (
                  <small>{l.classId ? 'Bài trong lớp' : 'Chưa xuất bản'}</small>
                ) : (
                  <button
                    type="button"
                    aria-pressed={selected.includes(l.lessonId)}
                    onClick={() =>
                      set(
                        (selected.includes(l.lessonId)
                          ? selected.filter(x => x !== l.lessonId)
                          : [...selected, l.lessonId]
                        ).join(', ')
                      )
                    }
                  >
                    {selected.includes(l.lessonId)
                      ? 'Bỏ chọn'
                      : 'Thêm vào nhóm'}
                  </button>
                )}
              </div>
            )}
          />
        </>
      )}
    </>
  );
}
export function Publishing() {
  const { can } = useAccount(),
    job = useCommand(),
    [path, set] = useState<Schema['PathVersion']>(),
    [groups, arrange] = useState(['first']),
    [kind, choose] = useState<Schema['PathKind']>('Level');
  const real = import.meta.env.MODE !== 'mock';
  const [selected, open] =
    useState<Result<'listPathDrafts'>['items'][number]>();
  const [revision, reload] = useState(0);
  const [confirming, confirmPath] = useState<string>();
  const topics = useQuery(
    'listEditorialTopics',
    real && can('selfstudy.edit') ? {} : null
  );
  const selectedGroup = (key: string) => selected?.groups[Number(key)];
  function saved(row: Schema['PathVersion']) {
    confirmPath(undefined);
    set(row);
    reload(x => x + 1);
    open(undefined);
    arrange(['first']);
    choose('Level');
  }
  return (
    <>
      <Status job={job} />
      {real && (
        <section className="paper graph">
          <h2>Bản nháp lộ trình</h2>
          <List
            key={revision}
            id="listPathDrafts"
            input={{}}
            empty="Chưa có bản nháp."
            render={d => (
              <article
                className="slip"
                key={d.pathId}
              >
                <div className="bar">
                  <b>
                    {d.title} · {d.minLevel} → {d.maxLevel}
                  </b>
                  <small>
                    Bản {d.versionNo} · {d.groups.length} nhóm
                  </small>
                  {can('selfstudy.edit') && (
                    <button
                      onClick={() => {
                        open(d);
                        choose(d.kind as Schema['PathKind']);
                        arrange(d.groups.map((_, i) => String(i)));
                      }}
                    >
                      Sửa bản nháp
                    </button>
                  )}
                  {can('selfstudy.publish') && (
                    <button
                      disabled={job.busy}
                      className="primary"
                      onClick={() => {
                        if (confirming !== d.stamp) confirmPath(d.stamp);
                        else
                          job.run(
                            'publishPath',
                            {
                              path: { pathId: d.pathId },
                              body: {
                                pathKey: d.pathKey,
                                expectedStamp: d.stamp,
                              },
                            },
                            saved
                          );
                      }}
                    >
                      {confirming === d.stamp
                        ? 'Xác nhận xuất bản ' + d.title
                        : 'Xuất bản'}
                    </button>
                  )}
                </div>
                {confirming === d.stamp && (
                  <div
                    className="bar"
                    role="status"
                  >
                    Phiên bản này sẽ được phát hành cho học viên.{' '}
                    <button
                      disabled={job.busy}
                      onClick={() => confirmPath(undefined)}
                    >
                      Hủy
                    </button>
                  </div>
                )}
                <details>
                  <summary>Nội dung bản nháp</summary>
                  {d.groups.map((g, i) => (
                    <p key={i}>
                      {i + 1}. {g.title} · {g.cefr} ·{' '}
                      {g.items.map(r => '#' + r.lessonId).join(', ')}
                    </p>
                  ))}
                </details>
              </article>
            )}
          />
        </section>
      )}
      {selected && (
        <div className="bar">
          <h2>Đang sửa {selected.title}</h2>
          <button
            onClick={() => {
              open(undefined);
              arrange(['first']);
              choose('Level');
            }}
          >
            Tạo mới
          </button>
        </div>
      )}
      <datalist id="editorial-topics">
        {topics.value?.items.map(t => (
          <option
            value={t.topicId}
            key={t.topicId}
          >
            {t.title}
          </option>
        ))}
      </datalist>
      {can('selfstudy.edit') && (
        <form
          key={selected?.pathId ?? revision}
          onSubmit={e => {
            const get = fields(e);
            const vocabularyItems =
              kind === 'Vocabulary'
                ? get('items')
                    .split('\n')
                    .filter(Boolean)
                    .map(line => {
                      const [wordId, level, topics, lessonIds] = line
                        .split('|')
                        .map(s => s.trim());
                      return {
                        wordId,
                        level: level as Schema['Level'],
                        topicIds: ids(topics ?? ''),
                        lessonIds: ids(lessonIds ?? ''),
                      };
                    })
                : undefined;
            job.run(
              'createPathVersion',
              {
                stamp: selected?.stamp,
                body: {
                  title: get('title'),
                  code: get('code'),
                  pathKey: get('key') || undefined,
                  kind,
                  minLevel: get('min') as Schema['Level'],
                  maxLevel: get('max') as Schema['Level'],
                  topicId: get('topic') || undefined,
                  extendsPathId: get('extends') || undefined,
                  accent: (get('accent') ||
                    undefined) as Schema['PathInput']['accent'],
                  groups: groups.map(key => ({
                    title: get('group-' + key),
                    skill: (get('skill-' + key) ||
                      undefined) as Schema['GroupInput']['skill'],
                    cefr: (get('level-' + key) ||
                      undefined) as Schema['GroupInput']['cefr'],
                    topicId: get('topic-' + key) || undefined,
                    items: ids(get('lessons-' + key)).map(lessonId => ({
                      lessonId,
                      dayHint:
                        selectedGroup(key)?.items.find(
                          r => r.lessonId === lessonId
                        )?.dayHint ?? undefined,
                    })),
                  })),
                  vocabularyItems,
                },
              },
              saved
            );
          }}
        >
          <label>
            Tên lộ trình
            <input
              name="title"
              defaultValue={selected?.title ?? undefined}
              required
            />
          </label>
          <label>
            Mã lộ trình
            <input
              name="code"
              defaultValue={selected?.code ?? undefined}
              required
            />
          </label>
          <label>
            Khóa lộ trình cũ nếu tạo phiên bản mới
            <input
              name="key"
              defaultValue={selected?.pathKey ?? undefined}
            />
          </label>
          <select
            aria-label="Loại lộ trình"
            value={kind}
            onChange={e => choose(e.target.value as Schema['PathKind'])}
          >
            {[
              'Level',
              'Topic',
              'Grammar',
              'Core',
              'Vocabulary',
              'Pronunciation',
              'Guided',
            ].map((v, i) => (
              <option
                value={v}
                key={v}
              >
                {
                  [
                    'Trình độ',
                    'Chủ đề',
                    'Ngữ pháp',
                    'Cốt lõi',
                    'Từ vựng',
                    'Phát âm',
                    'Hướng dẫn',
                  ][i]
                }
              </option>
            ))}
          </select>
          <div className="bar">
            <Level
              name="min"
              value={selected?.minLevel ?? undefined}
              label="Từ"
            />
            <Level
              name="max"
              label="Đến"
              value={selected?.maxLevel ?? 'B1'}
            />
          </div>
          <div className="bar">
            <label>
              Mã chủ đề (nếu có)
              <input
                name="topic"
                list="editorial-topics"
                defaultValue={selected?.topicId ?? undefined}
                pattern="[1-9][0-9]{0,18}"
              />
            </label>
            <label>
              Mở rộng từ lộ trình (nếu có)
              <input
                name="extends"
                defaultValue={selected?.extendsPathId ?? undefined}
                pattern="[1-9][0-9]{0,18}"
              />
            </label>
            <label>
              Giọng đọc
              <select
                name="accent"
                defaultValue={selected?.accent ?? undefined}
              >
                <option value="">Không giới hạn</option>
                <option value="US">Anh – Mỹ</option>
                <option value="UK">Anh – Anh</option>
              </select>
            </label>
          </div>
          {groups.map((key, i) => (
            <section
              className="paper graph"
              key={key}
            >
              <div className="bar">
                <h2>Nhóm {i + 1}</h2>
                {i > 0 && (
                  <button
                    type="button"
                    onClick={() => {
                      const copy = groups.slice();
                      copy.splice(i, 1);
                      copy.splice(i - 1, 0, key);
                      arrange(copy);
                    }}
                  >
                    ↑ Đưa lên
                  </button>
                )}
                {groups.length > 1 && (
                  <button
                    type="button"
                    onClick={() => arrange(groups.filter(k => k !== key))}
                  >
                    Xóa nhóm
                  </button>
                )}
              </div>
              <label>
                Tên nhóm bài
                <input
                  required
                  name={'group-' + key}
                  defaultValue={selectedGroup(key)?.title ?? undefined}
                />
              </label>
              <div className="bar">
                <label>
                  Trình độ
                  <select
                    name={'level-' + key}
                    defaultValue={selectedGroup(key)?.cefr ?? undefined}
                  >
                    <option value="">Tất cả</option>
                    {levels.map(l => (
                      <option key={l}>{l}</option>
                    ))}
                  </select>
                </label>
                <label>
                  Kỹ năng
                  <select
                    name={'skill-' + key}
                    defaultValue={selectedGroup(key)?.skill ?? undefined}
                  >
                    <option value="">Tất cả</option>
                    {Object.entries(skills).map(([k, v]) => (
                      <option
                        key={k}
                        value={k}
                      >
                        {v}
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  Mã chủ đề của nhóm
                  <input
                    name={'topic-' + key}
                    list="editorial-topics"
                    defaultValue={selectedGroup(key)?.topicId ?? undefined}
                    pattern="[1-9][0-9]{0,18}"
                  />
                </label>
              </div>
              <GroupLessons
                initial={selectedGroup(key)
                  ?.items.map(i => i.lessonId)
                  .join(', ')}
                name={'lessons-' + key}
              />
            </section>
          ))}
          <button
            type="button"
            onClick={() => arrange([...groups, crypto.randomUUID()])}
          >
            Thêm nhóm bài
          </button>
          {kind === 'Vocabulary' && (
            <label>
              Mỗi dòng một mục đã duyệt · mã từ | cấp | mã chủ đề | mã bài
              <textarea
                name="items"
                defaultValue={selected?.vocabulary
                  .map(v =>
                    [
                      v.wordId,
                      v.level,
                      v.topicIds.join(','),
                      v.lessonIds.join(','),
                    ].join(' | ')
                  )
                  .join('\n')}
                required
              />
            </label>
          )}
          <button disabled={job.busy}>Tạo phiên bản</button>
        </form>
      )}
      {path && (
        <p role="status">
          {path.title} · Phiên bản {path.versionNo} · {path.lessonCount} bài ·{' '}
          {
            {
              Draft: 'Bản nháp',
              Live: 'Đã xuất bản',
              Hidden: 'Đã ẩn',
              Archived: 'Đã lưu trữ',
            }[path.state]
          }
          <br />
          {real ? (
            'Danh sách đã cập nhật.'
          ) : (
            <>
              Mã phiên bản #{path.pathId} · Khóa {path.pathKey} · Stamp{' '}
              {path.stamp}
            </>
          )}
        </p>
      )}
      {!real && can('selfstudy.publish') && path?.state !== 'Live' && (
        <form
          key={path?.stamp}
          onSubmit={e => {
            const get = fields(e);
            job.run(
              'publishPath',
              {
                path: { pathId: get('id') },
                body: { pathKey: get('key'), expectedStamp: get('stamp') },
              },
              saved
            );
          }}
        >
          <label>
            Mã phiên bản
            <input
              name="id"
              required
              defaultValue={path?.pathId}
            />
          </label>
          <label>
            Khóa lộ trình
            <input
              name="key"
              required
              defaultValue={path?.pathKey}
            />
          </label>
          <label>
            Stamp
            <input
              name="stamp"
              required
              defaultValue={path?.stamp}
            />
          </label>
          <button disabled={job.busy}>Xuất bản lộ trình</button>
        </form>
      )}
    </>
  );
}
