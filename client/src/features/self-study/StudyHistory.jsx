import React, { useState } from 'react';
import { useRemote } from '../../shared/api/useRemote.js';

const intentLabels = { Study: 'Học', Practice: 'Luyện tập', Test: 'Kiểm tra' };
const modeLabels = {
  translate: 'Dịch',
  copy: 'Gõ lại',
  listen: 'Nghe chép',
  flash: 'Thẻ từ',
  choice: 'Trắc nghiệm',
  fill: 'Điền từ',
  imitate: 'Nghe và nhại',
  contrast: 'Phân biệt từ',
  comprehension: 'Đọc hiểu',
  read: 'Đọc',
  dictation: 'Nghe chép',
  shadowing: 'Nghe và nhại',
  quiz: 'Chọn nghĩa',
  meaning: 'Chọn nghĩa',
  review: 'Ôn từ đến hạn',
  spell: 'Gõ từ',
  typing: 'Gõ từ',
  type: 'Gõ từ',
};

export function HistoryPager({ page, hasMore, onChange }) {
  if (page === 1 && !hasMore) return null;
  return (
    <nav
      className="study-actions"
      aria-label="Phân trang lịch sử"
    >
      <button
        className="btn"
        type="button"
        disabled={page === 1}
        onClick={() => onChange(page - 1)}
      >
        ← Trước
      </button>
      <span>Trang {page}</span>
      <button
        className="btn"
        type="button"
        disabled={!hasMore}
        onClick={() => onChange(page + 1)}
      >
        Sau →
      </button>
    </nav>
  );
}

export function StudyHistory({
  accountId,
  module,
  scope,
  activity,
  mode,
  hideWhenEmpty,
}) {
  return (
    <ScopedHistory
      key={JSON.stringify([accountId, module, scope, activity, mode])}
      {...{ accountId, module, scope, activity, mode, hideWhenEmpty }}
    />
  );
}

function ScopedHistory({
  accountId,
  module,
  scope,
  activity,
  mode,
  hideWhenEmpty,
}) {
  const [page, setPage] = useState(1);
  const params = new URLSearchParams({
    details: 'true',
    page: String(page),
    pageSize: '4',
  });
  if (module) params.set('module', module);
  if (scope) params.set('scope', scope);
  if (activity) params.set('activity', activity);
  if (mode) params.set('mode', mode);
  const history = useRemote('/demo/history?' + params, accountId);
  const rows = history.value?.items;
  if (hideWhenEmpty && (history.loading || (page === 1 && rows?.length === 0)))
    return null;
  return (
    <section className="study-card">
      <h2>Lịch sử luyện tập</h2>
      {history.loading && <p role="status">Đang tải lịch sử…</p>}
      {history.error && (
        <p role="alert">
          {history.error}{' '}
          <button
            className="btn"
            onClick={() => history.reload().catch(() => {})}
          >
            Thử lại
          </button>
        </p>
      )}
      {rows?.length === 0 && <p className="muted">Chưa có phiên hoàn thành.</p>}
      {rows?.length > 0 && (
        <div className="study-history">
          {rows.map(row => (
            <details key={row.id}>
              <summary>
                <b>{row.title}</b>
                <span>
                  {row.isRetry
                    ? 'Ôn lại'
                    : intentLabels[row.intent] || 'Luyện tập'}{' '}
                  · {modeLabels[row.mode] || 'Tự học'} ·{' '}
                  {row.result.percent === null
                    ? 'Tự xác nhận'
                    : `${row.result.percent}%`}{' '}
                  · {new Date(row.completedAt).toLocaleDateString('vi-VN')}
                </span>
              </summary>
              <small>
                {row.result.answered} mục
                {Number.isFinite(row.durationSeconds) &&
                  ` · ${Math.floor(row.durationSeconds / 60)} phút ${row.durationSeconds % 60} giây`}
              </small>
              <StudyAnswers row={row} />
            </details>
          ))}
        </div>
      )}
      {rows && (
        <HistoryPager
          page={page}
          hasMore={history.value.hasMore}
          onChange={setPage}
        />
      )}
    </section>
  );
}

export function StudyXp({ awards, reason }) {
  if (awards.length)
    return (
      <ul>
        {awards.map(({ kind, delta }) => (
          <li key={kind}>
            +{delta} XP ·{' '}
            {['SelfStudyReview', 'DueReview'].includes(kind)
              ? 'Ôn từ đến hạn đủ điều kiện'
              : 'Lần đầu hoàn thành hoạt động'}
          </li>
        ))}
      </ul>
    );
  return (
    <p>
      0 XP ·{' '}
      {
        {
          Retry: 'Lượt ôn các câu chưa đạt điểm.',
          Srs: 'Phiên này chưa có lượt ôn từ đến hạn đủ điều kiện thưởng.',
          PersonalSet: 'Luyện bộ từ cá nhân.',
          Completion: 'Hoạt động đã nhận thưởng hoàn thành ở lần học trước.',
        }[reason]
      }
    </p>
  );
}

export function StudyHistoryDetail({ detail }) {
  return (
    <>
      <StudyXp
        awards={detail.xpAwards}
        reason={detail.xpReason}
      />
      <StudyAnswers row={detail.session} />
    </>
  );
}

function StudyAnswers({ row }) {
  return row.items.map(item => {
    const answer = row.answers[item.id];
    const references = item.accepted?.length
      ? item.accepted
      : item.correct
        ? [item.correct]
        : [];
    if (item.type === 'rating')
      return (
        <div
          className="study-review"
          key={item.id}
        >
          <b>{item.prompt}</b>
          <p>
            Mức nhớ ·{' '}
            {{ Again: 'Quên', Hard: 'Khó', Good: 'Nhớ', Easy: 'Dễ' }[
              answer?.value
            ] || 'Chưa ghi nhận'}
          </p>
        </div>
      );
    if (!references.length && answer?.earned == null) return null;
    return (
      <div
        className="study-review"
        key={item.id}
      >
        <b>{item.prompt}</b>
        <p>Bạn trả lời · {answer?.value || 'Bỏ qua'}</p>
        {references.length > 0 && (
          <p>Đáp án tham chiếu · {references.join(' / ')}</p>
        )}
        {answer?.earned != null && (
          <small>
            {answer.earned} điểm{answer.assisted && ' · Đã dùng hỗ trợ'}
          </small>
        )}
      </div>
    );
  });
}
