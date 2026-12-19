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
  const [filter, set] = useState<{ q: string; level: Schema['Level'] | '' }>({
    q: '',
    level: '',
  });
  const [state, show] = useState('');
  const [edited, editing] = useState(false);
  const [confirmation, confirm] = useState('');
  const [topic, choose] = useState('');
  const selected = topics.value?.items.find(t => t.topicId === topic);
  const count = (n: number) => n.toLocaleString('vi-VN');
  const [revision, refresh] = useState(0);
  const job = useCommand();
  function updated(message: string) {
    confirm('');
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
        {!!r.issues?.length && (
          <div className="source-issues">
            {r.issues.map(reason => (
              <span key={reason}>{reason}</span>
            ))}
          </div>
        )}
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
            else if (!new FormData(e.currentTarget).has('topics')) {
              const first =
                e.currentTarget.querySelector<HTMLInputElement>(
                  'input[name=topics]'
                );
              first?.setCustomValidity('Chọn ít nhất một chủ đề.');
              first?.reportValidity();
            } else
              job.run(
                'decideVocabularyRow',
                {
                  path,
                  body: {
                    decision: 'Approve',
                    expectedStamp,
                    wordId: get('word'),
                    topicIds: new FormData(e.currentTarget)
                      .getAll('topics')
                      .map(String),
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
          <fieldset key={topic}>
            <legend>Chủ đề của từ</legend>
            {topics.value?.items.map(t => (
              <label
                key={t.topicId}
                className="option"
              >
                <input
                  name="topics"
                  type="checkbox"
                  value={t.topicId}
                  defaultChecked={
                    r.topicIds.length
                      ? r.topicIds.includes(t.topicId)
                      : !r.issues?.length && topic === t.topicId
                  }
                  onChange={e =>
                    e.currentTarget.form
                      ?.querySelector<HTMLInputElement>('input[name=topics]')
                      ?.setCustomValidity('')
                  }
                />
                {t.title}
              </label>
            ))}
            {topics.error && (
              <button
                type="button"
                onClick={topics.reload}
              >
                Tải lại chủ đề
              </button>
            )}
          </fieldset>
          <button
            className="primary"
            disabled={job.busy || !topics.value?.items.length}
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
        onChange={() => {
          editing(true);
          confirm('');
        }}
        onSubmit={e => {
          const get = fields(e);
          editing(false);
          confirm('');
          set({
            q: get('q').trim(),
            level: get('level') as Schema['Level'] | '',
          });
        }}
      >
        <input
          disabled={job.busy}
          name="q"
          maxLength={300}
          aria-label="Tìm trong Excel"
          placeholder="Tìm từ trong đợt nhập"
        />
        <select
          disabled={job.busy}
          name="level"
          aria-label="Cấp độ"
        >
          <option value="">Mọi cấp độ</option>
          {levels.map(l => (
            <option key={l}>{l}</option>
          ))}
        </select>
        <button disabled={job.busy}>Lọc danh sách</button>
      </form>
      <Status job={job} />
      {job.error && (
        <button
          onClick={() => {
            updated('Đã yêu cầu cập nhật danh sách.');
          }}
        >
          Tải lại đợt nhập
        </button>
      )}
      <List
        key={revision}
        id="reviewVocabularySource"
        input={{
          path: { importId },
          query: {
            q: filter.q || undefined,
            level: filter.level || undefined,
            state: state || undefined,
            limit: 10,
          },
        }}
        header={b =>
          !b.reviewStamp ? (
            <p role="alert">
              Máy chủ chưa hỗ trợ duyệt hàng loạt. Hãy cập nhật API để tiếp tục.
            </p>
          ) : (
            <section className="paper mint stack source-batch">
              <div className="bar">
                <h2>
                  #{importId} · {b.collection} · {count(b.totalRows)} dòng
                </h2>
                <small>
                  Cả đợt ·{' '}
                  {count(b.totalRows - b.approvedRows - b.rejectedRows)} chờ
                  duyệt · {count(b.approvedRows)} đã duyệt ·{' '}
                  {count(b.rejectedRows)} đã từ chối
                </small>
              </div>
              <div
                className="tabs"
                aria-label="Phân loại dữ liệu"
              >
                {Object.entries({
                  '': 'Tất cả',
                  Ready: 'Sẵn sàng · ' + count(b.readyRows),
                  NeedsReview: 'Cần xử lý · ' + count(b.needsReviewRows),
                  ...labels,
                }).map(([key, label]) => (
                  <button
                    key={key}
                    disabled={job.busy}
                    aria-pressed={state === key}
                    onClick={() => {
                      show(key);
                      confirm('');
                    }}
                  >
                    {label}
                  </button>
                ))}
              </div>
              {(filter.level || filter.q) && (
                <small>
                  Đang lọc theo {filter.level}{' '}
                  {filter.q && '“' + filter.q + '”'}
                </small>
              )}
              {edited && (
                <small role="status">
                  Bấm Lọc danh sách để áp dụng thay đổi trước khi duyệt.
                </small>
              )}
              {state === 'NeedsReview' && (
                <p>
                  Các dòng này được giữ lại để kiểm tra từng mục. Có thể ghép
                  với mã từ đã phát hành hoặc từ chối.
                </p>
              )}
              {(!state || state === 'Pending' || state === 'Ready') &&
                b.readyRows > 0 &&
                can('selfstudy.publish') && (
                  <>
                    <div className="source-action">
                      <label>
                        Chủ đề cho các dòng sẵn sàng
                        <select
                          value={topic}
                          disabled={job.busy}
                          onChange={e => {
                            choose(e.target.value);
                            confirm('');
                          }}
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
                      {confirmation !== b.reviewStamp && (
                        <button
                          className="primary"
                          disabled={!selected || job.busy || edited}
                          onClick={() => confirm(b.reviewStamp)}
                        >
                          Duyệt hàng loạt · {count(b.readyRows)}
                        </button>
                      )}
                    </div>
                    {topics.error && (
                      <button onClick={topics.reload}>Tải lại chủ đề</button>
                    )}
                    {topics.value && !topics.value.items.length && (
                      <a href="#/settings">Tạo chủ đề trước khi duyệt →</a>
                    )}
                    {selected && confirmation === b.reviewStamp && (
                      <div
                        className="paper stack"
                        role="group"
                        aria-label="Xác nhận duyệt hàng loạt"
                      >
                        <strong>
                          Duyệt {count(b.readyRows)} dòng vào “{selected.title}”
                          trên tất cả các trang{' '}
                          {filter.q || filter.level
                            ? 'khớp bộ lọc'
                            : 'của đợt này'}
                          ?
                        </strong>
                        <p>
                          Sẽ công khai {count(b.newEntries)} mục từ mới trong từ
                          điển và dùng lại {count(b.readyRows - b.newEntries)}{' '}
                          mục đã ghép. Giữ riêng {count(b.needsReviewRows)} dòng
                          cần xử lý. Lộ trình học chưa thay đổi.
                        </p>
                        <div className="bar">
                          <button
                            disabled={job.busy}
                            onClick={() => confirm('')}
                          >
                            Hủy
                          </button>
                          <button
                            className="primary"
                            disabled={job.busy || edited}
                            onClick={() =>
                              job.run(
                                'approveVocabularyBatch',
                                {
                                  path: { importId },
                                  body: {
                                    ...filter,
                                    topicId: topic,
                                    expectedStamp: confirmation,
                                  },
                                },
                                result => {
                                  choose('');
                                  show(
                                    b.needsReviewRows
                                      ? 'NeedsReview'
                                      : 'Approved'
                                  );
                                  updated(
                                    'Đã duyệt ' +
                                      count(result.approvedRows) +
                                      ' dòng vào “' +
                                      selected.title +
                                      '”. Đã xuất bản ' +
                                      count(result.createdEntries) +
                                      ' mục từ mới.'
                                  );
                                },
                                () => {
                                  confirm('');
                                  return false;
                                }
                              )
                            }
                          >
                            {job.busy
                              ? 'Đang duyệt…'
                              : 'Xác nhận duyệt và xuất bản'}
                          </button>
                        </div>
                      </div>
                    )}
                  </>
                )}
            </section>
          )
        }
        empty={
          state === 'NeedsReview'
            ? 'Không còn dòng cần xử lý trong phạm vi này.'
            : 'Không có dòng phù hợp.'
        }
        render={row}
      />
    </section>
  );
}
