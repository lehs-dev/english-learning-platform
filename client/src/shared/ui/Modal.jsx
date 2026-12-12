import { useEffect, useId, useRef } from 'react';
import { Button } from './Button.jsx';

export function Modal({ title, close, children }) {
  const id = useId();
  const dialog = useRef(null);
  useEffect(() => {
    const opener = document.activeElement;
    dialog.current?.focus();
    return () => opener?.focus();
  }, []);
  return (
    <div
      className="cms-overlay"
      onClick={close}
    >
      <section
        ref={dialog}
        tabIndex={-1}
        role="dialog"
        aria-modal="true"
        aria-labelledby={id}
        className="cms-dialog v6-modal"
        onClick={event => event.stopPropagation()}
        onKeyDown={event => {
          if (event.key === 'Escape') close();
        }}
      >
        <div className="v6-card-title">
          <h2 id={id}>{title}</h2>
          <Button onClick={close}>Đóng ×</Button>
        </div>
        {children}
      </section>
    </div>
  );
}
