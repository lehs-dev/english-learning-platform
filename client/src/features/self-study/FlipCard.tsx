import type { RefObject } from 'react';

type CardProps = {
  english: string | null;
  vietnamese: string | null;
  back: boolean;
  turn: () => void;
  autoFocus?: boolean;
  face?: RefObject<HTMLButtonElement>;
};

// The outer button stays still so both sides have one focus target.
export function FlipCard({
  english,
  vietnamese,
  back,
  turn,
  autoFocus,
  face,
}: CardProps) {
  return (
    <button
      type="button"
      className="card-face"
      ref={face}
      aria-expanded={back}
      autoFocus={autoFocus}
      onClick={turn}
      onKeyDown={e => {
        if (e.repeat && (e.key === 'Enter' || e.key === ' '))
          e.preventDefault();
      }}
    >
      <span className="turn-sheet">
        <span
          className="card-side card-front"
          aria-hidden={back}
        >
          <small>Mặt trước · EN</small>
          <strong lang="en">{english}</strong>
          <TurnLabel back={false} />
        </span>
        <span
          className="card-side card-back"
          aria-hidden={!back}
        >
          <small>Mặt sau · VI</small>
          <span className="card-meaning">
            <span lang="en">{english}</span>
            <b lang="vi">{vietnamese}</b>
          </span>
          <TurnLabel back />
        </span>
      </span>
    </button>
  );
}

function TurnLabel({ back }: { back: boolean }) {
  return (
    <span className="turn-label">
      <svg
        width="18"
        height="18"
        viewBox="0 0 24 24"
        stroke="currentColor"
        strokeWidth="1.8"
        strokeLinecap="round"
        strokeLinejoin="round"
        fill="none"
        aria-hidden="true"
      >
        <path d="M4 12a8 8 0 0 1 14-5l2 2m0-5v5h-5M20 12a8 8 0 0 1-14 5l-2-2m0 5v-5h5" />
      </svg>
      {back ? 'Lật lại' : 'Lật thẻ'} <kbd>Space</kbd>
    </span>
  );
}
