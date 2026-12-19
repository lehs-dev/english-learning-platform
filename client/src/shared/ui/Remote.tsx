import { useVisibleRefresh } from '../api/useVisibleRefresh';
import { useState, type ReactNode, type FormEvent } from 'react';
import { useQuery, type useCommand } from '../api/useQuery';
import { HttpError, type Operation, type Input, type Result } from '../api/v2';
export function Status({ job }: { job: ReturnType<typeof useCommand> }) {
  return job.error ? (
    <p role="alert">
      {job.error.message}{' '}
      {job.error instanceof HttpError && job.error.retryAt > 0 && (
        <>Thử lại sau {new Date(job.error.retryAt).toLocaleTimeString('vi')}.</>
      )}
    </p>
  ) : job.busy || job.message ? (
    <p role="status">{job.busy ? 'Đang xử lý…' : job.message}</p>
  ) : null;
}
export function Remote<T>({
  data,
  children,
}: {
  data: { error?: Error; value?: T; loading: boolean; reload: () => void };
  children: (v: NonNullable<T>) => ReactNode;
}) {
  if (data.error)
    return (
      <p role="alert">
        {data.error.message}{' '}
        <button
          type="button"
          onClick={data.reload}
        >
          Thử lại
        </button>
      </p>
    );
  return data.value != null ? (
    <>{children(data.value)}</>
  ) : data.loading ? (
    <p role="status">Đang tải…</p>
  ) : null;
}
type Paged = {
  [O in Operation]: Result<O> extends {
    items: unknown[];
    nextCursor: string | null;
  }
    ? O
    : never;
}[Operation];
type Item<O extends Paged> =
  Result<O> extends { items: (infer T)[] } ? T : never;
export function List<O extends Paged>(props: {
  id: O;
  input: Input<NoInfer<O>>;
  render: (item: Item<O>) => ReactNode;
  header?: (v: Result<O>) => ReactNode;
  empty?: string;
  refreshWhileVisible?: boolean;
}) {
  return (
    <Page
      key={JSON.stringify([props.id, props.input])}
      {...props}
    />
  );
}
function Page<O extends Paged>({
  id,
  input,
  render,
  header,
  empty,
  refreshWhileVisible,
}: Parameters<typeof List<O>>[0]) {
  const [pages, set] = useState<string[]>([]);
  const query = useQuery(id, {
    ...input,
    query: { ...input.query, cursor: pages.at(-1) },
  } as Input<O>);
  useVisibleRefresh(query.reload, !!refreshWhileVisible && !query.loading);
  return (
    <Remote data={query}>
      {v => {
        const { items, nextCursor } = v as unknown as {
          items: Item<O>[];
          nextCursor: string | null;
        };
        return (
          <>
            {header?.(v)}
            <div className="rows">
              {items.length ? (
                items.map(render)
              ) : (
                <p className="empty">{empty ?? 'Chưa có dữ liệu.'}</p>
              )}
            </div>
            {(pages.length > 0 || nextCursor) && (
              <div className="bar">
                <button
                  type="button"
                  disabled={!pages.length}
                  onClick={() => set(pages.slice(0, -1))}
                >
                  ← Trang trước
                </button>
                <span>Trang {pages.length + 1}</span>
                <button
                  type="button"
                  disabled={!nextCursor}
                  onClick={() => nextCursor && set([...pages, nextCursor])}
                >
                  Trang sau →
                </button>
              </div>
            )}
          </>
        );
      }}
    </Remote>
  );
}
export function fields(e: FormEvent<HTMLFormElement>) {
  e.preventDefault();
  const data = new FormData(e.currentTarget);
  return (name: string) => String(data.get(name) ?? '').trim();
}
export function Search({
  onSearch,
  label = 'Tìm kiếm',
  required = false,
}: {
  onSearch: (q: string) => void;
  label?: string;
  required?: boolean;
}) {
  return (
    <form
      className="bar"
      role="search"
      onSubmit={e => onSearch(fields(e)('q'))}
    >
      <input
        name="q"
        type="search"
        required={required}
        placeholder={label}
        aria-label={label}
      />
      <button>Tìm</button>
    </form>
  );
}
