import React, { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import './tour.css';

// A separate, versioned completion flag for each demo account and workspace.
const keyFor = (scope, account) =>
  `aio-tour:v4:${scope}:${String(account || 'guest').toLowerCase()}`;
export function useGuidedTour(scope, account, ready) {
  const key = keyFor(scope, account);
  const [request, setRequest] = useState(null);
  const [seen, setSeen] = useState(null);
  useEffect(() => {
    let done = false;
    try {
      done = localStorage.getItem(key) === 'done';
    } catch {}
    setSeen({ key, done });
  }, [key]);
  const active = Boolean(
    ready && (request === key || (seen?.key === key && !seen.done))
  );
  return {
    active,
    start: () => setRequest(key),
    finish: () => {
      try {
        localStorage.setItem(key, 'done');
      } catch {}
      setSeen({ key, done: true });
      setRequest(null);
    },
  };
}
const step = (target, title, body, icon = '✦', fallback) => ({
  target,
  title,
  body,
  icon,
  fallback,
});
export const learnerSteps = [
  step(
    null,
    'Chào mừng đến EStudy!',
    'Cùng khám phá không gian học tập trong vài bước. Bạn có thể bỏ qua và mở lại hướng dẫn bất cứ lúc nào.',
    '👋'
  ),
  step(
    '[data-tour="learner-nav"] .nav:nth-child(2)',
    'Khám phá các kỹ năng',
    'Menu bên trái đưa bạn đến bài gõ câu, từ vựng, ngữ pháp và các công cụ luyện tập; từ điển nằm trong Cú EStudy. Trên điện thoại, mở menu bằng nút ☰.',
    '🧭',
    '[data-tour="learner-mobile"]'
  ),
  step(
    '[data-tour="learner-streak"]',
    'Duy trì chuỗi học tập',
    'Điểm danh mỗi ngày để duy trì chuỗi học. Trở lại đây để theo dõi thói quen học.',
    '🔥'
  ),
  step(
    '[data-tour="learner-modules"] .feature:first-child',
    'Chọn kỹ năng bạn muốn học',
    'Các thẻ màu là lối tắt vào từng kỹ năng. Hãy thử Học qua gõ câu để luyện phản xạ tiếng Anh.',
    '⌨️'
  ),
  step(
    '[data-tour="learner-plan"] .section-head',
    'Kế hoạch hôm nay',
    'Chọn bài học trong danh sách và theo dõi tiến độ theo mục tiêu số phút mỗi ngày.',
    '📋'
  ),
  step(
    '[data-tour="learner-road"] .section-head',
    'Lộ trình theo trình độ',
    'Xem giáo trình, các chương học và tiến độ của bạn.',
    '🗺️'
  ),
  step(
    '[data-tour="learner-teacher-courses"]',
    'Học cùng giáo viên',
    'Xem giáo trình trước khi ghi danh, sau đó mở từng bài để xem bài giảng và làm trắc nghiệm.',
    '📘',
    '[data-tour="learner-mobile"]'
  ),
  step(
    '[data-tour="learner-help"]',
    'Trợ lý và hướng dẫn',
    'Bấm biểu tượng cú để tra từ nhanh, mở nhiệm vụ ngày hoặc xem lại hướng dẫn. Bạn đã sẵn sàng!',
    '🦉'
  ),
];
export const teacherSteps = [
  step(
    null,
    'Chào mừng đến Teacher Studio!',
    'Đây là không gian giảng dạy riêng của bạn. Hãy cùng xem cách quản lý học viên và chuẩn bị khóa học.',
    '👋'
  ),
  step(
    '.teacher-hero .ws-primary',
    'Soạn bài học',
    'Tạo bản nháp, thêm bài học, tải video hoặc audio rồi chọn câu hỏi từ ngân hàng để tạo trắc nghiệm.',
    '📝'
  ),
  step(
    '[data-tour="teacher-students"]',
    'Quản lý học viên',
    'Xem học viên đã ghi danh, số bài đã hoàn thành và điểm Quiz cao nhất.',
    '👥'
  ),
  step(
    '[data-tour="teacher-results"]',
    'Kết quả học tập',
    'Theo dõi số lượt nộp và điểm trắc nghiệm theo khóa hoặc bài học.',
    '📊'
  ),
  step(
    '[data-tour="teacher-schedule"]',
    'Lịch dạy',
    'Tạo và cập nhật lịch học chung của các khóa học do bạn phụ trách.',
    '📅'
  ),
  step(
    '[data-tour="teacher-studio"]',
    'Studio khóa học',
    'Gửi bản nháp cho quản trị viên duyệt và mở lại khóa để đọc góp ý.',
    '🎨'
  ),
  step(
    '[data-tour="teacher-help"]',
    'Bạn đã sẵn sàng giảng dạy',
    'Bạn luôn có thể mở lại tour từ mục Hướng dẫn giao diện trong workspace.',
    '✨'
  ),
];
export const adminSteps = [
  step(
    null,
    'Chào mừng đến Admin Portal!',
    'Khu vực quản trị có đăng nhập riêng tại /admin. Hãy khám phá các chức năng demo.',
    '👋'
  ),
  step(
    '.ws-metrics',
    'Tổng quan hệ thống',
    'Theo dõi số người dùng, giáo viên và khóa học đang chờ duyệt từ dữ liệu mẫu.',
    '📊'
  ),
  step(
    '[data-tour="admin-users"]',
    'Quản lý người dùng',
    'Tìm kiếm theo tên hoặc email và mô phỏng thao tác khóa, mở khóa tài khoản.',
    '👥'
  ),
  step(
    '[data-tour="admin-courses"]',
    'Duyệt khóa học',
    'Xem nội dung giáo viên gửi, chọn duyệt hoặc từ chối. Trạng thái được lưu cục bộ.',
    '✅'
  ),
  step(
    '[data-tour="admin-audit"]',
    'Nhật ký thay đổi',
    'Theo dõi các lần xuất bản, kiểm duyệt và thay đổi tài khoản.',
    '◷'
  ),
  step(
    '[data-tour="admin-help"]',
    'Xem lại hướng dẫn',
    'Mở lại tour từ menu này bất cứ khi nào cần.',
    '✨'
  ),
];
export const typingSteps = [
  step(
    null,
    'Luyện gõ thật tập trung',
    'Mỗi câu là một thử thách nhỏ. Hướng dẫn này không tính vào thời gian luyện tập.',
    '⌨️'
  ),
  step(
    '.type-options > div:first-child',
    'Chọn cách luyện',
    'Gõ dịch, gõ lại câu mẫu hoặc nghe chép. Bạn cũng có thể đổi độ khó tại đây.',
    '🎯'
  ),
  step(
    '.type-entry',
    'Gõ trực tiếp vào các ô chữ',
    'Ký tự đúng và sai có màu riêng; bạn có thể sửa bằng Backspace. Nhấn Enter để kiểm tra.',
    '⌨️'
  ),
  step(
    '.typing-top .type-icon',
    'Âm thanh gõ phím',
    'Bật hoặc tắt tiếng gõ và âm báo đúng/sai ngay tại đây.',
    '🔊'
  ),
  step(
    '.type-controls',
    'Phát âm và phím tắt',
    'Alt + P để nghe, Alt + H để hiện đáp án, Alt + R để làm lại. Enter kiểm tra hoặc chuyển câu.',
    '⚡'
  ),
  step(
    '.type-progress',
    'Theo dõi tiến độ',
    'Thanh tiến độ cho biết số câu đã luyện. Số câu đúng và độ chính xác nằm ở đầu khung bài học.',
    '🏁'
  ),
];

const viewport = () => ({
  w: document.documentElement.clientWidth,
  h: window.innerHeight,
});
const findTarget = s =>
  [s?.target, s?.fallback]
    .filter(Boolean)
    .map(x => document.querySelector(x))
    .find(
      el =>
        el &&
        el.getClientRects().length &&
        getComputedStyle(el).visibility !== 'hidden'
    );
const clamp = (n, min, max) => Math.max(min, Math.min(n, Math.max(min, max)));
export default function GuidedTour({ steps, onClose, scope = 'learner' }) {
  const [index, setIndex] = useState(0),
    [rect, setRect] = useState(null),
    [position, setPosition] = useState(null),
    [host, setHost] = useState(
      () => document.fullscreenElement || document.body
    );
  const card = useRef(null),
    nextButton = useRef(null),
    root = useRef(null),
    closeRef = useRef(onClose);
  closeRef.current = onClose;
  const current = steps[index],
    last = index === steps.length - 1;
  useEffect(() => {
    const sync = () => setHost(document.fullscreenElement || document.body);
    document.addEventListener('fullscreenchange', sync);
    return () => document.removeEventListener('fullscreenchange', sync);
  }, []);
  useLayoutEffect(() => {
    const previous = document.activeElement;
    nextButton.current?.focus({ preventScroll: true });
    const keyboard = e => {
      if (e.key === 'Escape') {
        e.preventDefault();
        e.stopImmediatePropagation();
        closeRef.current();
        return;
      }
      if (e.key === 'Tab') {
        const items = [
          ...(card.current?.querySelectorAll('button:not([disabled])') || []),
        ];
        if (!items.length) return;
        if (
          e.shiftKey &&
          (document.activeElement === items[0] ||
            !card.current.contains(document.activeElement))
        ) {
          e.preventDefault();
          items.at(-1).focus();
        } else if (
          !e.shiftKey &&
          (document.activeElement === items.at(-1) ||
            !card.current.contains(document.activeElement))
        ) {
          e.preventDefault();
          items[0].focus();
        }
      }
    };
    const focusGuard = e => {
      if (card.current && !card.current.contains(e.target))
        nextButton.current?.focus({ preventScroll: true });
    };
    document.addEventListener('keydown', keyboard, true);
    document.addEventListener('focusin', focusGuard);
    return () => {
      document.removeEventListener('keydown', keyboard, true);
      document.removeEventListener('focusin', focusGuard);
      if (previous instanceof HTMLElement && previous.isConnected)
        previous.focus({ preventScroll: true });
    };
  }, []);
  useLayoutEffect(() => {
    setPosition(null);
    const el = findTarget(current);
    if (el)
      el.scrollIntoView({
        block: 'center',
        inline: 'nearest',
        behavior: 'instant',
      });
    const measure = () => {
      const { w, h } = viewport();
      const target = findTarget(current);
      let r = null;
      if (target) {
        const b = target.getBoundingClientRect();
        const x = clamp(b.left - 6, 6, w - 6),
          y = clamp(b.top - 6, 6, h - 6),
          right = clamp(b.right + 6, 6, w - 6),
          bottom = clamp(b.bottom + 6, 6, h - 6);
        if (right > x && bottom > y) r = { x, y, w: right - x, h: bottom - y };
      }
      setRect(r);
      const cw = card.current?.offsetWidth || 340,
        ch = card.current?.offsetHeight || 240,
        gap = 14,
        pad = 12;
      let x = (w - cw) / 2,
        y = (h - ch) / 2;
      if (r) {
        const choices = [
          {
            x: r.x + r.w + gap,
            y: r.y + (r.h - ch) / 2,
            fit: w - r.x - r.w >= cw + gap + pad,
          },
          {
            x: r.x - gap - cw,
            y: r.y + (r.h - ch) / 2,
            fit: r.x >= cw + gap + pad,
          },
          {
            x: r.x + (r.w - cw) / 2,
            y: r.y + r.h + gap,
            fit: h - r.y - r.h >= ch + gap + pad,
          },
          {
            x: r.x + (r.w - cw) / 2,
            y: r.y - ch - gap,
            fit: r.y >= ch + gap + pad,
          },
        ];
        const best = choices.find(c => c.fit);
        if (best) {
          x = best.x;
          y = best.y;
        } else {
          x = (w - cw) / 2;
          y = r.y + r.h / 2 < h / 2 ? h - ch - pad : pad;
        }
      }
      setPosition({
        left: clamp(x, pad, w - cw - pad),
        top: clamp(y, pad, h - ch - pad),
      });
    };
    measure();
    const frame = requestAnimationFrame(measure);
    window.addEventListener('resize', measure);
    window.addEventListener('scroll', measure, true);
    const observer =
      typeof ResizeObserver !== 'undefined'
        ? new ResizeObserver(measure)
        : null;
    if (card.current) observer?.observe(card.current);
    if (el) observer?.observe(el);
    return () => {
      cancelAnimationFrame(frame);
      window.removeEventListener('resize', measure);
      window.removeEventListener('scroll', measure, true);
      observer?.disconnect();
    };
  }, [current, host]);
  const advance = () => (last ? onClose() : setIndex(i => i + 1));
  return createPortal(
    <div
      className={'aio-tour aio-tour-' + scope}
      ref={root}
      onKeyDown={e => e.stopPropagation()}
    >
      <svg
        className="aio-tour-shade"
        width="100%"
        height="100%"
        aria-hidden="true"
      >
        <path
          fillRule="evenodd"
          d={`M0 0H${viewport().w}V${viewport().h}H0Z${rect ? ` M${rect.x} ${rect.y}h${rect.w}v${rect.h}h${-rect.w}Z` : ''}`}
        />
      </svg>
      {rect && (
        <div
          className="aio-tour-spot"
          style={{ left: rect.x, top: rect.y, width: rect.w, height: rect.h }}
        />
      )}
      <section
        ref={card}
        className="aio-tour-card"
        role="dialog"
        aria-modal="true"
        aria-labelledby="aio-tour-title"
        aria-describedby="aio-tour-desc"
        style={position || { opacity: 0, left: 12, top: 12 }}
      >
        <div className="aio-tour-top">
          <span className="aio-tour-kicker">✦ KHÁM PHÁ GIAO DIỆN</span>
          <button
            type="button"
            className="aio-tour-close"
            onClick={onClose}
            aria-label="Đóng hướng dẫn"
          >
            ×
          </button>
        </div>
        <div
          className="aio-tour-progress"
          role="progressbar"
          aria-label="Tiến độ hướng dẫn"
          aria-valuemin={0}
          aria-valuemax={steps.length}
          aria-valuenow={index + 1}
        >
          {steps.map((_, i) => (
            <span
              key={i}
              className={i <= index ? 'filled' : ''}
            />
          ))}
        </div>
        <div
          className="aio-tour-content"
          key={index}
        >
          <div
            className="aio-tour-icon"
            aria-hidden="true"
          >
            {current.icon}
          </div>
          <small>
            BƯỚC {index + 1} / {steps.length}
          </small>
          <h2 id="aio-tour-title">{current.title}</h2>
          <p id="aio-tour-desc">{current.body}</p>
        </div>
        <div className="aio-tour-actions">
          <button
            type="button"
            className="aio-tour-skip"
            onClick={onClose}
          >
            Bỏ qua
          </button>
          <div>
            <button
              type="button"
              className="aio-tour-prev"
              disabled={index === 0}
              onClick={() => setIndex(i => i - 1)}
              aria-label="Bước trước"
            >
              ←
            </button>
            <button
              type="button"
              className="aio-tour-next"
              ref={nextButton}
              onClick={advance}
            >
              {last ? 'Bắt đầu! ✓' : 'Tiếp theo →'}
            </button>
          </div>
        </div>
      </section>
    </div>,
    host
  );
}
