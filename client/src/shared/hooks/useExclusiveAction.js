import { useRef, useState } from 'react';

export function useExclusiveAction() {
  const [busy, setBusy] = useState(false);
  const pending = useRef(false);

  async function perform(action, onError) {
    // Block a second submission even before React commits the disabled controls.
    if (pending.current) return;
    pending.current = true;
    setBusy(true);
    try {
      return await action();
    } catch (error) {
      onError(error.message);
    } finally {
      pending.current = false;
      setBusy(false);
    }
  }

  return { busy, perform };
}
