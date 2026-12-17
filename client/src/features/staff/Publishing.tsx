import { useState } from 'react';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { fields, Remote, Status, List } from '../../shared/ui/Remote';
import { useAccount } from '../../shared/api/session';
import type { Schema } from '../../shared/api/v2';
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
export function Imports() {
  const job = useCommand(),
    [importId, set] = useState(''),
    [rev, change] = useState(0);
  return (
    <>
      <form
        onSubmit={e => {
          const file = new FormData(e.currentTarget).get('file'),
            collection = fields(e)('collection') as Schema['Collection'];
          if (file instanceof File)
            job.run('importVocabulary', { body: { file, collection } }, r =>
              set(r.importId)
            );
        }}
      >
        <label>
          Danh sách nguồn
          <select name="collection">
            <option>Oxford3000</option>
            <option>Oxford5000</option>
          </select>
        </label>
        <label>
          Tệp Excel
          <input
            type="file"
            name="file"
            required
            accept=".xlsx"
          />
        </label>
        <button disabled={job.busy}>Nhập danh sách</button>
      </form>
      <form
        className="bar"
        onSubmit={e => {
          set(fields(e)('id'));
          change(rev + 1);
        }}
      >
        <input
          required
          name="id"
          aria-label="Mã đợt nhập"
          placeholder="Mã đợt nhập"
        />
        <button>Mở đợt nhập</button>
      </form>
      <Status job={job} />
      {importId && (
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
export function Publishing() {
  const { can } = useAccount(),
    job = useCommand(),
    [path, set] = useState<Schema['PathVersion']>(),
    [kind, choose] = useState<Schema['PathKind']>('Level');
  return (
    <>
      <Status job={job} />
      {can('selfstudy.edit') && (
        <form
          onSubmit={e => {
            const get = fields(e),
              lessons = ids(get('lessons'));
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
                body: {
                  title: get('title'),
                  code: get('code'),
                  pathKey: get('key') || undefined,
                  kind,
                  minLevel: get('min') as Schema['Level'],
                  maxLevel: get('max') as Schema['Level'],
                  groups: [
                    {
                      title: get('group'),
                      items: lessons.map(lessonId => ({ lessonId })),
                    },
                  ],
                  vocabularyItems,
                },
              },
              set
            );
          }}
        >
          <label>
            Tên lộ trình
            <input
              name="title"
              required
            />
          </label>
          <label>
            Mã lộ trình
            <input
              name="code"
              required
            />
          </label>
          <label>
            Khóa lộ trình cũ nếu tạo phiên bản mới
            <input name="key" />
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
              label="Từ"
            />
            <Level
              name="max"
              label="Đến"
              value="B1"
            />
          </div>
          <label>
            Tên nhóm bài
            <input
              required
              name="group"
            />
          </label>
          <label>
            Mã bài theo thứ tự, cách nhau bằng dấu phẩy
            <input
              name="lessons"
              required
            />
          </label>
          {kind === 'Vocabulary' && (
            <label>
              Mỗi dòng một mục đã duyệt · mã từ | cấp | mã chủ đề | mã bài
              <textarea
                name="items"
                required
              />
            </label>
          )}
          <button disabled={job.busy}>Tạo phiên bản</button>
        </form>
      )}
      {path && (
        <p role="status">
          {path.title} · #{path.pathId} · {path.pathKey} · {path.stamp} ·{' '}
          {path.state}
        </p>
      )}
      {can('selfstudy.publish') && (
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
              set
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
