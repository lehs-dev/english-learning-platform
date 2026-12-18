import { lazy, Suspense } from 'react';

const Markdown = lazy(() => import('react-markdown'));

export function Document({ text }: { text: string }) {
  return (
    <div className="document">
      <Suspense fallback={<p role="status">Đang mở tài liệu…</p>}>
        <Markdown
          skipHtml
          disallowedElements={['img']}
          urlTransform={url => (/^https?:\/\//i.test(url) ? url : '')}
          components={{
            a: ({ href, children }) =>
              href ? (
                <a
                  rel="noreferrer"
                  target="_blank"
                  href={href}
                >
                  {children}
                </a>
              ) : (
                <>{children}</>
              ),
          }}
        >
          {text}
        </Markdown>
      </Suspense>
    </div>
  );
}
