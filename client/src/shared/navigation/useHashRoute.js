import { useEffect, useState } from 'react';

const locationRoute = () => location.hash.slice(1) || '/';
export const go = path => {
  location.hash = path;
  window.scrollTo(0, 0);
};

/**
 * A hash may open a dialog over the current screen. Keep the screen's route
 * (and mounted component) until the user navigates to a different screen.
 * @param {(route: string) => string} [getOverlay]
 */
export function useHashRoute(getOverlay) {
  const [resetLink] = useState(() =>
    location.pathname === '/reset-password'
      ? new URLSearchParams(location.hash.slice(1))
      : null
  );
  const [{ route, overlay, canReturn }, setRoute] = useState(() => {
    const initial = resetLink ? '/landing' : locationRoute();
    const overlay = getOverlay?.(initial) || '';
    return { route: overlay ? '/' : initial, overlay, canReturn: false };
  });

  useEffect(() => {
    if (resetLink) history.replaceState(null, '', '/#/landing');
    const changeRoute = event => {
      const next = locationRoute();
      const overlay = getOverlay?.(next) || '';
      if (overlay) {
        setRoute(previous => ({
          ...previous,
          overlay,
          canReturn: previous.overlay ? previous.canReturn : true,
        }));
      } else {
        setRoute({ route: next, overlay: '', canReturn: false });
        const old = new URL(event.oldURL).hash.slice(1);
        if (!getOverlay?.(old)) window.scrollTo(0, 0);
      }
    };
    window.addEventListener('hashchange', changeRoute);
    return () => window.removeEventListener('hashchange', changeRoute);
  }, [resetLink, getOverlay]);
  const [pathname, query = ''] = route.split('?');
  const parts = pathname.split('/').filter(Boolean);

  function dismiss() {
    if (canReturn) history.back();
    else location.replace('#' + route);
  }
  return { route, parts, query, resetLink, overlay, dismiss };
}
