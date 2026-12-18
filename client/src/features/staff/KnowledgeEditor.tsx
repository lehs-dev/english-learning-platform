import { useState } from 'react';
import { useCommand, useQuery } from '../../shared/api/useQuery';
import { fields, Remote, Status } from '../../shared/ui/Remote';
import type { Schema } from '../../shared/api/v2';
import { modes } from '../learner/Library';

function choices(b: Schema['BlockDraft'], module: string): Schema['Mode'][] {
  switch (b.kind) {
    case 'Typing':
      return b.assetId ? ['Typing', 'Dictation', 'Shadowing'] : ['Typing'];
    case 'Translation':
      return module === 'Sentence'
        ? ['ViEn', 'EnVi']
        : ['ViEn', 'EnVi', 'Read'];
    case 'Quiz':
      return module === 'Vocab' ? ['Quiz'] : ['Quiz', 'Standard'];
    case 'Card':
      return ['Flashcards', 'Deep'];
    case 'Audio':
    case 'Sound':
      return module === 'Pronounce'
        ? ['ListenSpeak', 'Shadowing']
        : ['Standard'];
    default:
      return module === 'Passage' || module === 'News'
        ? ['Read']
        : ['Standard'];
  }
}
export function KnowledgeEditor({
  lessonId,
  versionId,
  blocks,
  stamp,
  module,
  refresh,
}: {
  lessonId: string;
  versionId: string;
  blocks: Schema['BlockDraft'][];
  stamp: string;
  module: string;
  refresh: () => void;
}) {
  const path = { lessonId, versionId },
    catalog = useQuery('listKnowledgeUnits', {}),
    links = useQuery('getDraftKnowledge', { path });
  const job = useCommand(),
    [index, pick] = useState(0),
    [kind, choose] = useState<'Grammar' | 'Phrase' | 'Sense' | 'Sound'>(
      'Grammar'
    );
  const [term, find] = useState('');
  const sources = useQuery(
    'listKnowledgeSources',
    kind === 'Sense' || kind === 'Sound' ? { query: { kind, q: term } } : null
  );
  const [unit, select] = useState('');
  const loaded = () => {
    links.reload();
    refresh();
    job.notify('Đã lưu liên kết kiến thức.');
  };
  return (
    <details className="paper sky">
      <summary>
        Kiến thức trong bài · {links.value?.items.length ?? 0} liên kết
      </summary>
      <p>
        Một mục tiêu chấm cho mỗi phần và chế độ. Liên kết thuộc bản nháp này.
        Nếu sửa và lưu lại nội dung, hãy gắn lại mục tiêu trước khi xuất bản.
      </p>
      <Status job={job} />
      <Remote data={catalog}>
        {({ items }) => (
          <>
            <details>
              <summary>Thêm kiến thức mới</summary>
              <form
                onSubmit={e => {
                  const f = fields(e),
                    form = e.currentTarget;
                  job.run(
                    'createKnowledgeUnit',
                    {
                      body: {
                        label: f('label'),
                        kind,
                        sourceId: f('source') || undefined,
                        prerequisiteId: f('prior') || undefined,
                      },
                    },
                    x => {
                      catalog.reload();
                      select(x.unitId);
                      form.reset();
                      choose('Grammar');
                      find('');
                      job.notify(
                        'Đã tạo kiến thức. Chọn phần bài học để liên kết.'
                      );
                    }
                  );
                }}
              >
                <label>
                  Tên dễ hiểu
                  <input
                    name="label"
                    maxLength={180}
                    required
                  />
                </label>
                <label>
                  Loại
                  <select
                    value={kind}
                    onChange={e => {
                      choose(e.target.value as typeof kind);
                      find('');
                    }}
                  >
                    <option value="Grammar">Ngữ pháp</option>
                    <option value="Phrase">Cụm từ</option>
                    <option value="Sense">Nghĩa từ</option>
                    <option value="Sound">Âm IPA</option>
                  </select>
                </label>
                {(kind === 'Sense' || kind === 'Sound') && (
                  <label>
                    {kind === 'Sense'
                      ? 'Tìm theo từ hoặc nghĩa tiếng Việt'
                      : 'Tìm ký hiệu IPA'}
                    <input
                      type="search"
                      value={term}
                      onChange={e => find(e.target.value)}
                    />
                    <Remote data={sources}>
                      {({ items, nextCursor }) => (
                        <>
                          <select
                            name="source"
                            required
                            key={term + kind}
                          >
                            <option value="">
                              {items.length
                                ? 'Chọn nguồn chưa liên kết'
                                : 'Chưa có nguồn phù hợp'}
                            </option>
                            {items.map(x => (
                              <option
                                key={x.sourceId}
                                value={x.sourceId}
                              >
                                {x.label}
                              </option>
                            ))}
                          </select>
                          {nextCursor && (
                            <small>Nhập cụ thể hơn để thu hẹp kết quả.</small>
                          )}
                        </>
                      )}
                    </Remote>
                  </label>
                )}
                <label>
                  Cần học trước
                  <select name="prior">
                    <option value="">Không bắt buộc</option>
                    {items.map(x => (
                      <option
                        key={x.unitId}
                        value={x.unitId}
                      >
                        {x.label}
                      </option>
                    ))}
                  </select>
                </label>
                <button disabled={job.busy}>Lưu kiến thức</button>
              </form>
            </details>
            <Remote data={links}>
              {l => (
                <>
                  {l.items.map(x => (
                    <div
                      className="bar slip"
                      key={x.position + x.mode + x.unitId}
                    >
                      <b>{items.find(k => k.unitId === x.unitId)?.label}</b> ·
                      Phần {x.position} · {modes[x.mode as Schema['Mode']]} ·{' '}
                      {x.relation === 'Target'
                        ? 'Mục tiêu'
                        : x.relation === 'Support'
                          ? 'Bổ trợ'
                          : 'Xuất hiện'}
                      <button
                        disabled={job.busy}
                        onClick={() =>
                          job.run(
                            'setDraftKnowledge',
                            {
                              path,
                              body: {
                                unitId: x.unitId,
                                mode: x.mode as Schema['Mode'],
                                position: x.position,
                                relation: 'Remove',
                                expectedStamp: stamp,
                              },
                            },
                            loaded
                          )
                        }
                      >
                        Gỡ liên kết
                      </button>
                    </div>
                  ))}
                </>
              )}
            </Remote>
            {blocks.length > 0 && items.length > 0 && (
              <form
                onSubmit={e => {
                  const f = fields(e);
                  job.run(
                    'setDraftKnowledge',
                    {
                      path,
                      body: {
                        position: index + 1,
                        unitId: f('unit'),
                        mode: f('mode') as Schema['Mode'],
                        relation: f('relation') as
                          | 'Target'
                          | 'Support'
                          | 'Mention',
                        errorPattern: f('pattern').trim() || undefined,
                        expectedStamp: stamp,
                      },
                    },
                    loaded
                  );
                }}
              >
                <label>
                  Kiến thức
                  <select
                    required
                    name="unit"
                    value={unit}
                    onChange={e => select(e.target.value)}
                  >
                    <option value="">Chọn kiến thức</option>
                    {items.map(x => (
                      <option
                        key={x.unitId}
                        value={x.unitId}
                      >
                        {x.label} · {x.assessable}/{x.lessons} bài có kiểm tra
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  Phần trong bài
                  <select
                    onChange={e => pick(Number(e.target.value))}
                    value={index}
                  >
                    {blocks.map((b, i) => (
                      <option
                        key={i}
                        value={i}
                      >
                        Phần {i + 1} · {b.kind}
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  Chế độ
                  <select
                    name="mode"
                    key={index}
                  >
                    {choices(blocks[index], module).map(m => (
                      <option
                        value={m}
                        key={m}
                      >
                        {modes[m]}
                      </option>
                    ))}
                  </select>
                </label>
                <label>
                  Vai trò
                  <select name="relation">
                    <option value="Target">Mục tiêu chính</option>
                    <option value="Support">Bổ trợ</option>
                    <option value="Mention">Chỉ xuất hiện</option>
                  </select>
                </label>
                {['Typing', 'Translation'].includes(blocks[index].kind) && (
                  <label>
                    Câu sai mẫu chỉ chứa lỗi đang kiểm tra
                    <input
                      key={index}
                      name="pattern"
                      maxLength={500}
                    />
                  </label>
                )}
                <button disabled={job.busy}>Gắn vào bản nháp</button>
              </form>
            )}
          </>
        )}
      </Remote>
    </details>
  );
}
