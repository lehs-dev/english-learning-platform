import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import '../../styles/guidedTour.css';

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
