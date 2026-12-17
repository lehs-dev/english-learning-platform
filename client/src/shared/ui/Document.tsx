import Markdown from 'react-markdown';
export function Document({ text }: { text: string }) {
  return (
    <div className="document">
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
    </div>
  );
}
