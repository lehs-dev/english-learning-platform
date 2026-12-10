import React, { useState } from 'react';

const intentLabels = { Study: 'Học', Practice: 'Luyện tập', Test: 'Kiểm tra' };
const modeLabels = {
  translate: 'Dịch', copy: 'Gõ lại', listen: 'Nghe chép', flash: 'Thẻ từ',
  choice: 'Trắc nghiệm', fill: 'Điền từ', imitate: 'Nghe và nhại', contrast: 'Phân biệt từ',
  comprehension: 'Đọc hiểu', read: 'Đọc', dictation: 'Nghe chép', shadowing: 'Nghe và nhại',
  quiz: 'Chọn nghĩa', review: 'Ôn từ đến hạn', typing: 'Gõ từ', type: 'Gõ từ',
};

export function StudyHistory({ rows }) {
  const [expanded, setExpanded] = useState(false);
  return <section className="study-card">
    <div className="study-between"><h2>Lịch sử luyện tập</h2><span className="study-tag">{rows.length} phiên</span></div>
    {rows.length ? <div className="study-history">{rows.slice(0, expanded ? rows.length : 4).map(row =>
      <details key={row.id}>
        <summary><b>{row.title}</b><span>{intentLabels[row.intent] || 'Luyện tập'} · {modeLabels[row.mode] || 'Tự học'} ·{' '}
          {row.result.percent === null ? 'Tự xác nhận' : `${row.result.percent}%`} · {new Date(row.completedAt).toLocaleDateString('vi-VN')}</span></summary>
        <small>{row.result.answered} mục{Number.isFinite(row.durationSeconds) && ` · ${Math.floor(row.durationSeconds / 60)} phút ${row.durationSeconds % 60} giây`}</small>
        {row.items.map(item => {
          const answer = row.answers[item.id];
          const references = item.accepted?.length ? item.accepted : item.correct ? [item.correct] : [];
          if (!references.length && answer?.earned == null) return null;
          return <div className="study-review" key={item.id}>
            <b>{item.prompt}</b>
            <p>Bạn trả lời · {answer?.value || 'Bỏ qua'}</p>
            {references.length > 0 && <p>Đáp án tham chiếu · {references.join(' / ')}</p>}
            {answer?.earned != null && <small>{answer.earned} điểm{answer.assisted && ' · Đã dùng hỗ trợ'}</small>}
          </div>;
        })}
      </details>)}</div> : <p className="muted">Chưa có phiên hoàn thành.</p>}
    {rows.length > 4 && <button className="btn study-button" type="button" aria-expanded={expanded}
      onClick={() => setExpanded(!expanded)}>{expanded ? 'Thu gọn' : 'Xem tất cả'}</button>}
  </section>;
}
