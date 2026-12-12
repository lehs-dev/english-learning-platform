import { useEffect, useState } from 'react';

const locationRoute = () => location.hash.slice(1) || '/';
export const go = path => {
  location.hash = path;
  window.scrollTo(0, 0);
};

export function useHashRoute() {
  const [resetLink] = useState(() =>
    location.pathname === '/reset-password'
      ? new URLSearchParams(location.hash.slice(1))
      : null
  );
  const [route, setRoute] = useState(() =>
    resetLink ? '/landing' : locationRoute()
  );

  useEffect(() => {
    if (resetLink) history.replaceState(null, '', '/#/landing');
    const changeRoute = () => {
      setRoute(locationRoute());
      window.scrollTo(0, 0);
    };
    window.addEventListener('hashchange', changeRoute);
    return () => window.removeEventListener('hashchange', changeRoute);
  }, [resetLink]);
  const [pathname, query = ''] = route.split('?');
  const parts = pathname.split('/').filter(Boolean);

  return { route, parts, query, resetLink };
}
