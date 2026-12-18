import { useState } from 'react';
import { useCommand, useQuery } from '../../shared/api/useQuery';
import { useAccount } from '../../shared/api/session';
import { List, Status, fields } from '../../shared/ui/Remote';
import type { Result, Schema } from '../../shared/api/v2';
import { levels } from '../learner/Library';

type Row = Result<'reviewVocabularySource'>['items'][number];
const labels = {
  Pending: 'Chờ duyệt',
  Approved: 'Đã duyệt',
  Rejected: 'Đã từ chối',
};

export function SourceReview({ importId }: { importId: string }) {
  const { can } = useAccount();
  const topics = useQuery('listEditorialTopics', {});
  const [filter, set] = useState({ q: '', level: '', state: '' });
  const [revision, refresh] = useState(0);
  const [topic, choose] = useState('');
  const job = useCommand();
  function updated(message: string) {
    job.notify(message);
    refresh(r => r + 1);
  }
  function row(r: Row) {
    const path = { importId, rowId: r.rowId },
      expectedStamp = r.stamp;
    return (
      <article
        className="paper"
        key={r.rowId}
      >
        <div className="bar">
          <h3>
            {r.sourceNumber || '#' + r.rowId} · {r.sourceLabel} ·{' '}
            {r.originalPart || r.partOfSpeech} · {r.level}
          </h3>
          <b>{labels[r.state as keyof typeof labels]}</b>
        </div>
        <p>
          {r.ipaUs}{' '}
          {r.meaningVi ||
            'Chưa có nghĩa tiếng Việt. Ghép với mục từ đã phát hành hoặc từ chối dòng này.'}
        </p>
        {r.exampleEn && <p lang="en">{r.exampleEn}</p>}
        {r.exampleVi && <p>{r.exampleVi}</p>}
        {r.note && <p className="slip">{r.note}</p>}
        {can('selfstudy.publish') &&
          !r.wordId &&
          r.meaningVi &&
          r.state === 'Pending' && (
            <button
              disabled={job.busy}
              onClick={() =>
                job.run(
                  'publishVocabularyEntry',
                  { path, body: { expectedStamp } },
                  v =>
                    updated(
                      'Đã xuất bản mục từ #' +
                        v.wordId +
                        ' · mã nghĩa ' +
                        v.senseId +
                        '. Chọn chủ đề rồi duyệt để dùng trong lộ trình.'
                    )
                )
              }
            >
              Xuất bản mục từ vào từ điển
            </button>
          )}
        <form
          className="bar"
          onSubmit={e => {
            const get = fields(e);
            if (
              (e.nativeEvent as SubmitEvent).submitter?.getAttribute(
                'value'
              ) === 'reject'
            )
              job.run(
                'decideVocabularyRow',
                { path, body: { decision: 'Reject', expectedStamp } },
                () => updated('Đã từ chối ' + r.sourceLabel)
              );
            else
              job.run(
                'decideVocabularyRow',
                {
                  path,
                  body: {
                    decision: 'Approve',
                    expectedStamp,
                    wordId: get('word'),
                    topicIds: get('topics')
                      .split(/[,\s]+/)
                      .filter(Boolean),
                    level: get('level') as Schema['Level'],
                  },
                },
                () => updated('Đã duyệt ' + r.sourceLabel)
              );
          }}
        >
          <label>
            Mã từ
            <input
              name="word"
              required
              pattern="[1-9][0-9]*"
              defaultValue={r.wordId ?? ''}
            />
          </label>
          <label>
            Cấp độ
            <select
              name="level"
              defaultValue={r.level}
            >
              {levels.map(l => (
                <option key={l}>{l}</option>
              ))}
            </select>
          </label>
          <label>
            Mã chủ đề
            <input
              name="topics"
              required
              key={topic}
              defaultValue={r.topicIds.join(', ') || topic}
              placeholder="1, 2"
            />
          </label>
          <button
            className="primary"
            disabled={job.busy}
          >
            Duyệt mục
          </button>
          <button
            disabled={job.busy || r.state === 'Rejected'}
            value="reject"
            formNoValidate
          >
            Từ chối
          </button>
        </form>
      </article>
    );
  }
  return (
    <section className="stack">
      <form
        className="bar"
        onSubmit={e => {
          const get = fields(e);
          set({ q: get('q').trim(), level: get('level'), state: get('state') });
        }}
      >
        <input
          name="q"
          aria-label="Tìm trong Excel"
          placeholder="Tìm từ trong đợt nhập"
        />
        <select
          name="level"
          aria-label="Cấp độ"
        >
          <option value="">Mọi cấp độ</option>
          {levels.map(l => (
            <option key={l}>{l}</option>
          ))}
        </select>
        <select
          name="state"
          aria-label="Trạng thái"
        >
          <option value="">Mọi trạng thái</option>
          {Object.entries(labels).map(([v, s]) => (
            <option
              key={v}
              value={v}
            >
              {s}
            </option>
          ))}
        </select>
        <button>Lọc danh sách</button>
      </form>
      <label>
        Điền chủ đề cho các dòng chưa ghép
        <select
          value={topic}
          onChange={e => choose(e.target.value)}
        >
          <option value="">Chọn chủ đề</option>
          {topics.value?.items.map(t => (
            <option
              key={t.topicId}
              value={t.topicId}
            >
              {t.title} · #{t.topicId}
            </option>
          ))}
        </select>
      </label>
      {topics.error && <button onClick={topics.reload}>Tải lại chủ đề</button>}
      <Status job={job} />
      <List
        key={revision}
        id="reviewVocabularySource"
        input={{
          path: { importId },
          query: {
            q: filter.q || undefined,
            level: filter.level || undefined,
            state: filter.state || undefined,
            limit: 10,
          },
        }}
        header={b => (
          <div className="paper mint">
            <h2>
              #{importId} · {b.collection} · {b.totalRows} dòng
            </h2>
            <p>
              {b.totalRows - b.approvedRows - b.rejectedRows} chờ duyệt ·{' '}
              {b.approvedRows} đã duyệt · {b.rejectedRows} đã từ chối
            </p>
          </div>
        )}
        render={row}
      />
    </section>
  );
}
