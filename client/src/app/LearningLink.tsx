import type { ReactNode } from 'react';

export type NavigateLearning = (path: string) => void;

export function LearningLink({
  href,
  onNavigate,
  current,
  children
}: {
  href: string;
  onNavigate: NavigateLearning;
  current?: boolean;
  children: ReactNode;
}) {
  return <a
    href={href}
    aria-current={current ? 'location' : undefined}
    onClick={event => {
      if (event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
      event.preventDefault();
      onNavigate(href);
    }}
  >
    {children}
  </a>;
}
