import { useState } from 'react';
import { ActivityRenderer } from '../shared/ActivityRenderer';
import type { ActivityAnswer, ActivityView } from '../shared/ActivityRenderer';
import { LearningLink } from './LearningLink';
import type { NavigateLearning } from './LearningLink';
import { grammarPath } from './GrammarPage';
import './GuestLanding.css';

// Original, explicitly public EStudy example. No course, session, score or XP fact.
const example: ActivityView = {
  id: 'guest-example',
  position: 1,
  type: 'typing',
  schemaVersion: 'typing/1',
  exerciseId: 'guest-example',
  evaluatorVersion: 'typing/1',
  maxPoints: 1,
  text: 'Dịch sang tiếng Anh: Tôi học tiếng Anh mỗi ngày.',
};
const expected = 'i study english every day';
const normalize = (value: string) =>
  value.trim().toLowerCase().replace(/\s+/g, ' ').replace(/\.$/, '');

export function GuestLanding({
  onRegister,
  onNavigate,
  onTeacher,
}: {
  onRegister: () => void;
  onNavigate: NavigateLearning;
  onTeacher: () => void;
}) {
  const [attempt, setAttempt] = useState(0);
  const [complete, setComplete] = useState(false);
  const submit = async (_exerciseId: string, answer: ActivityAnswer) => {
    const correct = 'text' in answer && normalize(answer.text) === expected;
    setComplete(correct);
    return {
      correct,
      earnedPoints: correct ? 1 : 0,
      maxPoints: 1,
      feedback: correct
        ? 'I study English every day. — Bạn đã hoàn thành ví dụ.'
        : 'Thử lại với “I study … every day.” Đây là câu mẫu cố định.',
    };
  };
  return (
    <div className="guest-landing">
      <section className="hero">
        <span className="eyebrow">ESTUDY · TỰ HỌC VÀ HỌC CÓ HƯỚNG DẪN</span>
        <h1>Học một chút mỗi ngày.</h1>
        <p>
          Gõ câu, học từ vựng và luyện ngữ pháp theo trình độ. Tự học hoặc chọn
          giáo viên hướng dẫn; tiến độ được lưu khi bạn học bằng tài khoản.
        </p>
        <div className="actions guest-actions">
          <button
            type="button"
            onClick={onRegister}
          >
            Tạo tài khoản học tập
          </button>
          <a href="#catalog">Xem khóa học công khai</a>
        </div>
      </section>
      <section
        className="panel guest-demo"
        aria-label="Thử một câu tiếng Anh"
      >
        <h2>Thử một câu tiếng Anh</h2>
        <p className="muted">
          Ví dụ EStudy công khai, chấm ngay trên thiết bị. Không tạo phiên học,
          lưu tiến độ hoặc XP.
        </p>
        <ActivityRenderer
          key={attempt}
          activity={example}
          onSubmit={submit}
          locked={complete}
        />
        <div className="actions">
          <button
            type="button"
            className="secondary"
            onClick={() => {
              setComplete(false);
              setAttempt(value => value + 1);
            }}
          >
            Thử lại ví dụ
          </button>
          {complete && (
            <p role="status">
              Ví dụ hoàn tất. Đăng ký để học theo lộ trình của bạn.
            </p>
          )}
        </div>
      </section>
      <section aria-labelledby="guest-modules">
        <h2 id="guest-modules">Chọn cách học phù hợp</h2>
        <div className="guest-modules">
          <article className="panel">
            <h3>Học qua câu</h3>
            <p>Khám phá học liệu đã xuất bản, lọc theo CEFR và chủ đề.</p>
            <a href="#catalog">Khám phá câu và khóa học</a>
          </article>
          <article className="panel">
            <h3>Từ vựng</h3>
            <p>
              Lưu từ vào kho cá nhân và ôn những từ đến hạn bằng tài khoản
              Learner.
            </p>
            <button
              type="button"
              className="secondary"
              onClick={onRegister}
            >
              Đăng ký để lưu từ
            </button>
          </article>
          <article className="panel">
            <h3>Ngữ pháp</h3>
            <p>Xem khóa ngữ pháp và học với bài tập theo trình độ.</p>
            <LearningLink
              href={grammarPath}
              onNavigate={onNavigate}
            >
              Xem danh mục ngữ pháp
            </LearningLink>
          </article>
          <article className="panel">
            <h3>Teacher-guided</h3>
            <p>
              Khám phá hồ sơ giáo viên công khai và lựa chọn khóa học hướng dẫn.
            </p>
            <button
              type="button"
              className="secondary"
              onClick={onTeacher}
            >
              Tìm giáo viên hướng dẫn
            </button>
          </article>
        </div>
      </section>
      <section
        className="panel guest-faq"
        aria-labelledby="cau-hoi"
      >
        <h2 id="cau-hoi">Câu hỏi thường gặp</h2>
        <details>
          <summary>Tôi có cần tài khoản để thử câu mẫu không?</summary>
          <p>
            Không. Ví dụ công khai ở trên chạy cục bộ. Bạn cần tài khoản và hồ
            sơ học tập để ghi danh, học và lưu tiến độ thật.
          </p>
        </details>
        <details>
          <summary>Tự học khác học có giáo viên thế nào?</summary>
          <p>
            Bạn có thể tự học từ catalog. Khi tham gia khóa học hướng dẫn, quyền
            chia sẻ tiến độ với giáo viên cần sự đồng ý riêng.
          </p>
        </details>
        <details>
          <summary>Tôi có thể xem học liệu trước khi đăng ký không?</summary>
          <p>
            Có. Catalog chỉ hiển thị học liệu đã xuất bản; bạn có thể xem trước
            tên các bài học.
          </p>
        </details>
      </section>
    </div>
  );
}
