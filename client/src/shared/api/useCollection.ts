import { useEffect, useState, useCallback } from 'react';
import { request, type Input, type Result } from './v2';

// Use a complete collection only where grouping or cross-page selection requires it.
type Catalog =
  | 'listDecks'
  | 'listManagedClasses'
  | 'listTopics'
  | 'listPaths'
  | 'listAffixes'
  | 'listIrregularVerbs'
  | 'listLessons'
  | 'getVocabularyProgress';
type Row<O extends Catalog> =
  Result<O> extends { items: (infer R)[] } ? R : never;
export function useCollection<O extends Catalog>(
  id: O,
  input: Input<NoInfer<O>> | null
) {
  const key = JSON.stringify([id, input]);
  const [version, bump] = useState(0);
  const [state, store] = useState<{
    key: string;
    value?: Row<O>[];
    error?: Error;
  }>();
  useEffect(() => {
    if (!input) return;
    const controller = new AbortController();
    const signal = controller.signal;
    async function load() {
      const rows: Row<O>[] = [];
      const seen = new Set<string>();
      let cursor: string | undefined;
      do {
        const page = (await request<O>(id, {
          ...input,
          query: { ...input?.query, limit: 100, cursor },
          signal,
        } as unknown as Input<O>)) as {
          items: Row<O>[];
          nextCursor: string | null;
        };
        rows.push(...page.items);
        cursor = page.nextCursor ?? undefined;
        if (cursor && seen.has(cursor))
          throw new Error('Không thể tải trang kế tiếp.');
        if (cursor) seen.add(cursor);
      } while (cursor);
      if (!signal.aborted) store({ key, value: rows });
    }
    load().catch(error => {
      if (!signal.aborted) store({ key, error });
    });
    return () => controller.abort();
  }, [key, version]);
  const current = state?.key === key && input ? state : undefined;
  return {
    value: current?.value,
    error: current?.error,
    loading: !!input && !current,
    reload: useCallback(() => bump(v => v + 1), []),
  };
}
