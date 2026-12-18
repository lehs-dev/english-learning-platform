// Decorative only. The caller owns the visible status and its live region.
export function FeedbackMark({ correct = true }: { correct?: boolean }) {
  return (
    <svg
      className="feedback-mark"
      data-correct={correct}
      aria-hidden="true"
      width="28"
      height="28"
      viewBox="0 0 32 32"
    >
      <circle
        cx="16"
        cy="16"
        r="14"
        fill="currentColor"
      />
      <path
        className="mark-stroke"
        d={
          correct
            ? 'M9 16.5 14 21 23 11'
            : 'M10.5 12.5q5.5-7 11 0c5 7-4.5 13-10.5 8M10 8v5h5'
        }
        pathLength="1"
        stroke="#fff"
        strokeWidth="3.2"
        fill="none"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      {correct && (
        <g
          className="mark-rays"
          strokeLinecap="round"
          strokeWidth="3"
          fill="none"
        >
          <path
            d="M16 -4v-5M16 36v5M-4 16h-5M36 16h5"
            stroke="#f6ae36"
          />
          <path
            d="m2 2-4-4m32 4 4-4M2 30l-4 4m32-4 4 4"
            stroke="#4db9a6"
          />
        </g>
      )}
    </svg>
  );
}
