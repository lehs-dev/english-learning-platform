import { useQuery } from '../../shared/api/useQuery';
import { Remote } from '../../shared/ui/Remote';
import { modes } from './lessonLabels';

export function Assessment() {
  const data = useQuery('getPlanAssessment', {});
  return (
    <Remote data={data}>
      {({ finished, enough, stats: s, items }) =>
        finished ? (
          <section className="paper mint">
            <div className="bar">
              <h2>Chặng gần nhất đã hoàn thành</h2>
              <a href="#/goals">Chọn mục tiêu mới →</a>
            </div>
            <p>
              Đã kiểm tra {s.testedUnits}/{s.units} mục tiêu · {s.lessons} bài
              có kết quả xác định được.
            </p>
            {enough ? (
              <h3>
                {s.correct}/{s.graded} câu tự trả lời đúng
              </h3>
            ) : (
              <p>
                Chưa đủ dữ liệu để kết luận. Cần kiểm tra hết mục tiêu, ít nhất
                ba câu chấm được trong hai bài khác nhau.
              </p>
            )}
            {s.missing > 0 && (
              <p>
                Cần luyện lại {s.missing} câu.{' '}
                <a href="#/progress">Xem lịch sử bài làm</a>
              </p>
            )}
            <p>
              <small>
                Mỗi câu tính lần kiểm tra gần nhất. Chỉ tính các câu gắn mục
                tiêu, không tự thay đổi trình độ CEFR.
              </small>
            </p>
            {items.length > 0 ? (
              <details open>
                <summary>Chọn bài kiểm tra</summary>
                {items.map(x => (
                  <div
                    className="bar slip"
                    key={x.versionId + x.mode}
                  >
                    <strong>{x.title}</strong>
                    <a
                      className="action primary"
                      href={
                        '#/study/' + x.lessonId + '?intent=Test&mode=' + x.mode
                      }
                    >
                      {modes[x.mode as keyof typeof modes]} · {x.minutes} phút
                    </a>
                  </div>
                ))}
              </details>
            ) : (
              <p>
                Hiện chưa có bài kiểm tra khả dụng. Bạn có thể tiếp tục ôn theo
                lịch.
              </p>
            )}
            <a href="#/decks">Ôn duy trì với bộ từ →</a>
          </section>
        ) : null
      }
    </Remote>
  );
}
