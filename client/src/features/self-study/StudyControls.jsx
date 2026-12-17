import { useEffect, useRef, useState } from 'react';
import { speak } from './speech.js';

export const Button = ({ primary = false, children, ...p }) => (
  <button
    type="button"
    className={'btn study-button' + (primary ? ' study-primary' : '')}
    {...p}
  >
    {children}
  </button>
);
export const Link = ({ to, children, ...p }) => (
  <a
    className="btn study-button"
    href={'#' + to}
    {...p}
  >
    {children}
  </a>
);

export function AudioButton({
  text,
  data,
  notify,
  children = '🔊 Nghe mẫu',
  rate = 1,
  onEnd,
  iconOnly = false,
  ...buttonProps
}) {
  const stop = useRef(null);
  const [playing, setPlaying] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => {
    setError('');
    return () => stop.current?.();
  }, [text, data.accent, rate]);
  return (
    <>
      <Button
        {...buttonProps}
        data-speaking={playing || undefined}
        aria-label={
          error && iconOnly ? 'Thử phát lại' : buttonProps['aria-label']
        }
        onClick={() => {
          setError('');
          stop.current = speak(
            text,
            data.accent,
            rate,
            message => {
              setError(message);
              notify?.(message);
            },
            onEnd,
            setPlaying
          );
        }}
      >
        {error && !iconOnly ? '🔊 Thử phát lại' : children}
      </Button>
      {error && (
        <small
          className={iconOnly ? 'study-sr-only' : undefined}
          role="alert"
        >
          {error}
        </small>
      )}
    </>
  );
}
