import { useEffect } from 'react';

// Cross-account approvals do not always produce an event on this device.
export function useVisibleRefresh(reload: () => void, enabled: boolean) {
  useEffect(() => {
    if (!enabled) return;
    let last = Date.now();
    function refresh() {
      if (document.hidden || Date.now() - last < 1000) return;
      last = Date.now();
      reload();
    }
    const timer = window.setInterval(refresh, 8000);
    window.addEventListener('focus', refresh);
    document.addEventListener('visibilitychange', refresh);
    return () => {
      window.clearInterval(timer);
      window.removeEventListener('focus', refresh);
      document.removeEventListener('visibilitychange', refresh);
    };
  }, [reload, enabled]);
}
