import { useState } from 'react';
import type { Schema } from '../../shared/api/v2';
import { Document } from '../../shared/ui/Document';
import { WordTokens } from './WordSearch';

export function Reading({
  blocks,
  lookup,
  markRead,
  busy,
}: {
  markRead?: (blockId: string) => void;
  busy?: boolean;
  blocks: Schema['BlockView'][];
  lookup?: (term: string) => void;
}) {
  const [layout, select] = useState<'line' | 'parallel' | 'english'>('line');
  const [large, zoom] = useState(false);
  const hasPairs = blocks.some(b => b.textVi && b.textEn);
  return (
    <article className={'reading-notes' + (large ? ' larger' : '')}>
      <div className="bar">
        {hasPairs && (
          <div className="tabs">
            <button
              aria-pressed={layout === 'line'}
              onClick={() => select('line')}
            >
              Xem từng câu
            </button>
            <button
              aria-pressed={layout === 'parallel'}
              onClick={() => select('parallel')}
            >
              Xem hai cột
            </button>
            <button
              aria-pressed={layout === 'english'}
              onClick={() => select('english')}
            >
              Chỉ tiếng Anh
            </button>
          </div>
        )}
        <button
          aria-pressed={large}
          onClick={() => zoom(!large)}
        >
          Chữ lớn
        </button>
      </div>
      {lookup && blocks.some(b => b.textEn) && (
        <small>Chọn một từ tiếng Anh để tra ngay trong bài.</small>
      )}
      {blocks.map((b, i) => (
        <section
          key={b.blockId}
          className="read-row"
        >
          <small>{i + 1}</small>
          {b.markdown ? (
            <Document text={b.markdown} />
          ) : (
            <div className={layout === 'parallel' ? 'split' : ''}>
              {b.textEn && (
                <p lang="en">
                  {lookup ? (
                    <WordTokens
                      text={b.textEn}
                      lookup={lookup}
                    />
                  ) : (
                    b.textEn
                  )}
                </p>
              )}
              {b.textVi && layout === 'line' && (
                <details>
                  <summary>Xem bản dịch</summary>
                  <p lang="vi">{b.textVi}</p>
                </details>
              )}
              {layout === 'parallel' && <p lang="vi">{b.textVi}</p>}
            </div>
          )}
          {markRead && b.required && (
            <button
              className="read-check"
              disabled={busy || b.done}
              onClick={() => markRead(b.blockId)}
            >
              {b.done ? '✓ Đã đọc' : 'Đã đọc phần ' + (i + 1)}
            </button>
          )}
        </section>
      ))}
    </article>
  );
}
