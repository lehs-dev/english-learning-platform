import { searchKey } from '../../shared/formatting/searchKey.js';
import { Button, Link } from './StudyControls.jsx';
import { StudyHistory } from './StudyHistory.jsx';
import { StudyGlyph, StudyHero } from './StudyUI.jsx';

const descriptions = {
  Typing:
    'Học theo chủ đề, nghe chép hoặc dịch. Mỗi bài có ngân hàng câu riêng.',
  Vocabulary:
    'Khám phá từ mới, học thẻ, kiểm tra chính tả và ôn theo lịch SRS.',
  Grammar: 'Nắm quy tắc, xem ví dụ và làm bài đúng chủ điểm.',
  Pronunciation: 'Nghe mẫu, phân biệt âm và thu âm tự đối chiếu.',
  Reading: 'Đọc hiểu, tra từ trong ngữ cảnh và dịch từng câu.',
  Video: 'Xem, nghe, luyện chép chính tả và nhại theo từng đoạn.',
};

export function MaterialHeader({ title, kind, sub, ...props }) {
  return (
    <StudyHero
      {...props}
      title={title}
      kind={kind}
      sub={sub || descriptions[kind]}
    />
  );
}

export function MaterialHistory({ ctx, kind, scope }) {
  return (
    <StudyHistory
      accountId={ctx.data.id}
      module={kind}
      scope={scope}
    />
  );
}

export function MaterialStats({ ctx, kind }) {
  const values = ctx.data.moduleStatistics?.[kind];
  const accuracy = values?.total
    ? Math.round((100 * values.earned) / values.total) + '%'
    : '—';
  const continued =
    ctx.data.materials?.filter(
      material => material.isArchived && material.module === kind
    ) ?? [];
  return (
    <>
      <dl className="study-stats">
        <div>
          <dt>
            <span aria-hidden="true">✓</span> Hoàn thành
          </dt>
          <dd>{values?.completed ?? 0}</dd>
        </div>
        <div>
          <dt>
            <span aria-hidden="true">◷</span> Đang học
          </dt>
          <dd>{values?.inProgress ?? 0}</dd>
        </div>
        <div>
          <dt>
            <span aria-hidden="true">★</span> Điểm luyện tập
          </dt>
          <dd>{accuracy}</dd>
        </div>
      </dl>
      {continued.length > 0 && (
        <section className="study-card">
          <h2>Tiếp tục phiên đang học</h2>
          <div className="study-actions">
            {continued.map(material => (
              <Link
                key={material.id}
                to={'/' + material.id}
              >
                {material.title}
              </Link>
            ))}
          </div>
        </section>
      )}
    </>
  );
}

export function EmptyMaterial({ back, msg = 'Không tìm thấy học liệu này.' }) {
  return (
    <section className="study-card study-empty">
      <h2>{msg}</h2>
      <p>Chọn nội dung đang có trong danh mục để tiếp tục.</p>
      <Link to={back}>← Về danh sách</Link>
    </section>
  );
}

export function MaterialFilter({
  query,
  setQuery,
  level,
  setLevel,
  levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'],
  count,
}) {
  return (
    <div className="study-filter">
      <div className="study-search">
        <svg
          viewBox="0 0 24 24"
          width="17"
          height="17"
          fill="none"
          stroke="currentColor"
          strokeWidth="1.8"
          aria-hidden="true"
        >
          <circle
            cx="10.5"
            cy="10.5"
            r="5.5"
          />
          <path
            d="m15 15 4.5 4.5"
            strokeLinecap="round"
          />
        </svg>
        <input
          type="search"
          aria-label="Tìm học liệu"
          placeholder="Tìm học liệu…"
          value={query}
          onChange={event => setQuery(event.target.value)}
        />
      </div>
      {setLevel && (
        <select
          aria-label="Trình độ"
          value={level}
          onChange={event => setLevel(event.target.value)}
        >
          <option value="">Mọi trình độ</option>
          {levels.map(item => (
            <option key={item}>{item}</option>
          ))}
        </select>
      )}
      {(query || level) && (
        <Button
          className="btn study-button study-clear-filter"
          title="Xóa bộ lọc"
          aria-label="Xóa bộ lọc"
          onClick={() => {
            setQuery('');
            setLevel?.('');
          }}
        >
          <span aria-hidden="true">×</span>
        </Button>
      )}
      <small aria-live="polite">{count} kết quả</small>
    </div>
  );
}

export function MaterialLink({
  title,
  sub,
  tag,
  to,
  icon,
  kind,
  feature = false,
  showArrow = true,
}) {
  return (
    <a
      className={'study-tile' + (feature ? ' study-feature-tile' : '')}
      href={'#' + to}
    >
      <span
        className="study-tile-icon"
        aria-hidden="true"
      >
        {icon || <StudyGlyph kind={kind} />}
      </span>
      <div>
        <b>{title}</b>
        <small>{sub}</small>
      </div>
      {tag && <span className="study-tag">{tag}</span>}
      {showArrow && (
        <span
          className="study-arrow"
          aria-hidden="true"
        >
          →
        </span>
      )}
    </a>
  );
}
export const matchesQuery = (value, q) =>
  searchKey(value).includes(searchKey(q));

export function visible(materials) {
  return materials.filter(item => !item.isArchived);
}
