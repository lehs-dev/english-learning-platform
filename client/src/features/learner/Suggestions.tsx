import { useQuery, useCommand } from '../../shared/api/useQuery';
import { Remote, Status } from '../../shared/ui/Remote';
import { modes } from './lessonLabels';

export function Suggestions({ compact = false }: { compact?: boolean }) {
  const data = useQuery('listStudyRecommendations', {}),
    job = useCommand();
  return (
    <Remote data={data}>
      {({ today, tomorrow }) => {
        const preview = (
          <details>
            <summary>Ngày mai · {tomorrow.items.length} gợi ý</summary>
            {tomorrow.items.length === 0 ? (
              <p>Chưa có bài ôn phù hợp với thời gian trống.</p>
            ) : (
              tomorrow.items.map(x => (
                <p key={x.unitId}>
                  {x.title} · {modes[x.mode as keyof typeof modes]} ·{' '}
                  {x.minutes} phút
                </p>
              ))
            )}
            <small>Dự kiến theo lịch và kết quả hiện tại.</small>
          </details>
        );
        if (compact && !today.items.length)
          return (
            <div className="bar">
              <a href="#/knowledge">Kiến thức của tôi →</a>
              <small>
                {tomorrow.items.length
                  ? tomorrow.items.length + ' gợi ý cho ngày mai'
                  : 'Xem lịch ôn theo kỹ năng'}
              </small>
            </div>
          );
        return (
          <section className="paper sand graph">
            <div className="bar">
              <h2>Ôn thêm hôm nay</h2>
              {compact && <a href="#/knowledge">Kiến thức của tôi →</a>}
            </div>
            <p>
              {today.available
                ? 'Còn ' + today.available + ' phút ngoài lịch chính.'
                : 'Lịch chính đã đủ thời lượng hôm nay.'}{' '}
              Luyện thêm tùy chọn, không cộng XP.
            </p>
            <Status job={job} />
            {today.items.map(x => (
              <article
                key={x.unitId}
                className="slip"
              >
                <small>
                  {x.reason === 'Due'
                    ? 'Đến hạn ôn'
                    : x.reason === 'Repeat'
                      ? 'Bạn đã sai nhiều lần'
                      : 'Thử lại trong ngữ cảnh khác'}{' '}
                  · {x.label}
                </small>
                <h3>{x.title}</h3>
                <div className="bar">
                  <a
                    className="action primary"
                    href={
                      '#/study/' +
                      x.lessonId +
                      '?intent=Practice&mode=' +
                      x.mode
                    }
                  >
                    {modes[x.mode as keyof typeof modes]} · {x.minutes} phút
                  </a>
                  <button
                    disabled={job.busy}
                    onClick={() =>
                      job.run(
                        'dismissStudyRecommendation',
                        { path: { unitId: x.unitId }, body: {} },
                        () => {
                          job.notify('Đã bỏ qua gợi ý hôm nay.');
                          data.reload();
                        },
                        () => {
                          data.reload();
                          return false;
                        }
                      )
                    }
                  >
                    Để hôm khác
                  </button>
                </div>
              </article>
            ))}
            {today.available > 0 && !today.items.length && (
              <p>
                Chưa có bài phù hợp. <a href="#/decks">Xem các thẻ cần ôn</a>
              </p>
            )}
            {!compact && preview}
          </section>
        );
      }}
    </Remote>
  );
}
