import { useLayoutEffect, useRef, useState } from 'react';
import { Access } from './Access';

export function AccessDialog({
  mode,
  token,
  dismiss,
}: {
  mode: string;
  token: string;
  dismiss: () => void;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  const [closing, close] = useState(false);
  const [email, setEmail] = useState('');
  const backdrop = useRef(false);
  const height = useRef(0);
  useLayoutEffect(() => {
    const dialog = ref.current!;
    dialog.showModal();
    return () => dialog.close();
  }, []);
  useLayoutEffect(() => {
    const dialog = ref.current!;
    const before = height.current;
    const after = dialog.offsetHeight;
    height.current = after;
    const animation =
      before &&
      before !== after &&
      !matchMedia('(prefers-reduced-motion: reduce)').matches
        ? dialog.animate(
            [
              { height: before + 'px', overflow: 'hidden' },
              { height: after + 'px', overflow: 'hidden' },
            ],
            { duration: 245, easing: 'cubic-bezier(.22,.8,.25,1)' }
          )
        : undefined;
    dialog.scrollTop = 0;
    const field = dialog.querySelector<HTMLElement>('input,button.primary');
    field?.focus({ preventScroll: true });
    return () => animation?.cancel();
  }, [mode]);
  useLayoutEffect(() => {
    if (!closing) return;
    const timer = window.setTimeout(dismiss, 150);
    return () => window.clearTimeout(timer);
  }, [closing, dismiss]);
  function requestClose() {
    if (closing || ref.current?.querySelector('[aria-busy=true]')) return;
    if (matchMedia('(prefers-reduced-motion: reduce)').matches) dismiss();
    else close(true);
  }
  return (
    <dialog
      ref={ref}
      className="desk access-modal"
      aria-labelledby="access-heading"
      data-closing={closing}
      onCancel={e => {
        e.preventDefault();
        requestClose();
      }}
      onPointerDown={e => {
        backdrop.current = e.target === e.currentTarget;
      }}
      onClick={e => {
        if (backdrop.current && e.target === e.currentTarget) requestClose();
      }}
    >
      <Access
        key={mode}
        mode={mode}
        token={token}
        onDismiss={requestClose}
        initialEmail={email}
        rememberEmail={setEmail}
      />
    </dialog>
  );
}
