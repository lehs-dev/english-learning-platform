import { Assessment } from './Assessment';
import { modes } from './lessonLabels';
import { Suggestions } from './Suggestions';
import { useState } from 'react';
import { useQuery } from '../../shared/api/useQuery';
import { Remote } from '../../shared/ui/Remote';
import { PageTitle } from './Notebook';

const stages: Record<string, string> = {
  Seen: 'Đã tiếp cận',
  Learning: 'Đang học',
  Consolidate: 'Đang củng cố',
  Mastered: 'Thành thạo',
  Maintain: 'Ôn duy trì',
};
const skills: Record<string, string> = {
  Listening: 'Nghe và viết',
  Recognition: 'Nhận biết',
  Writing: 'Viết tiếng Anh',
  Translation: 'Dịch sang tiếng Việt',
  Reading: 'Đọc hiểu',
  Sound: 'Làm quen âm',
  Exposure: 'Tiếp cận',
  Recall: 'Ghi nhớ',
  Review: 'Tự đánh giá',
};
const feedback: Record<string, string> = {
  Correct: 'Tự trả lời đúng',
  Miss: 'Cần luyện lại',
  Seen: 'Chưa đủ dữ liệu để đánh giá',
  Assisted: 'Đã dùng hỗ trợ hoặc thử lại',
  Practice: 'Luyện bổ trợ',
  Easy: 'Dễ',
  Good: 'Nhớ',
  Hard: 'Khó',
  Again: 'Quên',
};
const day = (s: string) => s.split('-').reverse().join('/');
function History({ unitId }: { unitId: string }) {
  const data = useQuery('getMyKnowledgeDetail', { path: { unitId } });
  return (
    <Remote data={data}>
      {({ items, lessons }) => (
        <>
          {items.length === 0 ? (
            <p>Lịch sử tạm ẩn trong khi kiểm tra.</p>
          ) : (
            <>
              <h3>Các lần học gần nhất</h3>
              {items.map((r, index) => (
                <p key={index}>
                  <b>{r.title}</b>
                  <br />
                  <small>
                    {day(r.studyDate)} · {skills[r.skill]} ·{' '}
                    {feedback[r.outcome]}
                  </small>
                </p>
              ))}
              {lessons.length > 0 && (
                <>
                  <h3>Luyện thêm · không cộng XP</h3>
                  {lessons.map(l => (
                    <a
                      key={l.lessonId + l.mode}
                      className="action"
                      href={
                        '#/study/' +
                        l.lessonId +
                        '?intent=Practice&mode=' +
                        l.mode
                      }
                    >
                      {l.title} · {modes[l.mode as keyof typeof modes]} ·{' '}
                      {l.minutes} phút
                    </a>
                  ))}
                </>
              )}
            </>
          )}
        </>
      )}
    </Remote>
  );
}
export function Knowledge() {
  const data = useQuery('getMyKnowledge', {});
  const [expanded, expand] = useState('');
  const [q, search] = useState(''),
    [filter, select] = useState('all');
  return (
    <div className="stack">
      <PageTitle page="knowledge">
        <a href="#/progress">Lịch sử</a>
        <a href="#/schedule">Lịch học</a>
        <a href="#/decks">Bộ từ</a>
      </PageTitle>
      <Assessment />
      <Suggestions />
      <Remote data={data}>
        {({ today, items, testId }) => {
          if (testId)
            return (
              <div className="paper sky">
                <h2>Đang làm bài kiểm tra</h2>
                <p>Hồ sơ sẽ hiển thị lại khi bạn kết thúc bài.</p>
                <a
                  className="action primary"
                  href={'#/attempt/' + testId}
                >
                  Mở lại bài kiểm tra
                </a>
              </div>
            );
          const units = new Set(items.map(x => x.unitId));
          const matches = items.filter(
            x =>
              (filter === 'all' ||
                (filter === 'due'
                  ? x.nextReview <= today
                  : x.stage === filter)) &&
              (x.label + ' ' + skills[x.skill])
                .toLocaleLowerCase('vi')
                .includes(q.toLocaleLowerCase('vi').trim())
          );
          return (
            <>
              <section className="paper mint knowledge-filters">
                <h2>
                  {units.size} mục kiến thức ·{' '}
                  {items.filter(x => x.nextReview <= today).length} kỹ năng đến
                  hạn
                </h2>
                <p>
                  Mỗi kỹ năng được theo dõi riêng. Để thành thạo, hãy tự trả lời
                  đúng ba lần liên tiếp, trong ít nhất hai ngày và hai bài khác
                  nhau.
                </p>
                <div className="bar">
                  <input
                    type="search"
                    aria-label="Tìm kiến thức"
                    placeholder="Tìm từ hoặc quy tắc…"
                    value={q}
                    onChange={e => search(e.target.value)}
                  />
                  <select
                    aria-label="Mức ghi nhớ"
                    value={filter}
                    onChange={e => select(e.target.value)}
                  >
                    <option value="all">Tất cả mức độ</option>
                    <option value="due">Đến hạn</option>
                    {Object.entries(stages).map(([key, label]) => (
                      <option
                        key={key}
                        value={key}
                      >
                        {label}
                      </option>
                    ))}
                  </select>
                </div>
              </section>
              {!matches.length && (
                <div className="slip">
                  <h3>
                    {items.length
                      ? 'Không tìm thấy mục phù hợp'
                      : 'Bắt đầu ghi lại kiến thức'}
                  </h3>
                  {items.length ? (
                    <button
                      onClick={() => {
                        search('');
                        select('all');
                      }}
                    >
                      Xóa bộ lọc
                    </button>
                  ) : (
                    <>
                      <p>
                        Hoàn thành bài có mục tiêu được gắn trong kho học liệu
                        để xem kết quả tại đây.
                      </p>
                      <a
                        className="action primary"
                        href="#/lessons"
                      >
                        Chọn bài học
                      </a>
                    </>
                  )}
                </div>
              )}
              <div className="knowledge-grid">
                {matches.map(x => (
                  <article
                    className={
                      'paper ' + (x.nextReview <= today ? 'peach' : 'sky')
                    }
                    key={x.unitId + x.skill}
                  >
                    <div className="bar">
                      <small>{skills[x.skill]}</small>
                      <strong>{stages[x.stage]}</strong>
                    </div>
                    <h2>{x.label}</h2>
                    <p>
                      {feedback[x.lastOutcome]} · {day(x.lastSeen)}
                    </p>
                    <small>
                      {x.nextReview <= today
                        ? 'Đến hạn ôn'
                        : 'Ôn lại ngày ' + day(x.nextReview)}
                    </small>
                    <details
                      open={expanded === x.unitId + x.skill}
                      onToggle={e => {
                        const key = x.unitId + x.skill;
                        if (e.currentTarget.open) expand(key);
                        else
                          expand(current => (current === key ? '' : current));
                      }}
                    >
                      <summary>Xem căn cứ và luyện thêm</summary>
                      <p>
                        {x.correct} lần tự trả lời đúng · {x.misses} lỗi xác
                        định được · {x.distinctDays} ngày trong chuỗi trả lời
                        đúng.
                      </p>
                      {x.skill === 'Review' && (
                        <a href="#/decks">Xem lịch từng bộ từ</a>
                      )}
                      {expanded === x.unitId + x.skill && (
                        <History unitId={x.unitId} />
                      )}
                    </details>
                  </article>
                ))}
              </div>
            </>
          );
        }}
      </Remote>
    </div>
  );
}
