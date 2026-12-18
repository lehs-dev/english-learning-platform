import { useState, type ReactNode } from 'react';
import type { Schema } from '../../shared/api/v2';
import { useAccount } from '../../shared/api/session';
import { useCollection } from '../../shared/api/useCollection';
import { useCommand, useQuery } from '../../shared/api/useQuery';
import { Remote, Status, fields } from '../../shared/ui/Remote';

export function SaveWord({ wordId }: { wordId: string }) {
  const { user } = useAccount();
  const decks = useCollection(
    'listDecks',
    user?.nextStep === 'Learn' ? {} : null
  );
  const job = useCommand();
  return (
    <Remote data={decks}>
      {items => (
        <div>
          {items.length ? (
            <form
              className="bar save-word"
              onSubmit={e =>
                job.run(
                  'saveCard',
                  { path: { deckId: fields(e)('deck') }, body: { wordId } },
                  () => job.notify('Đã lưu vào bộ từ. Xem lịch trong Ôn tập.')
                )
              }
            >
              <select
                aria-label="Bộ từ"
                name="deck"
              >
                {items.map(x => (
                  <option
                    value={x.deckId}
                    key={x.deckId}
                  >
                    {x.title}
                  </option>
                ))}
              </select>
              <button disabled={job.busy}>Lưu từ</button>
            </form>
          ) : (
            <a href="#/decks">Tạo bộ từ</a>
          )}
          <Status job={job} />
        </div>
      )}
    </Remote>
  );
}

// A flashcard provides a sense, while the deck API saves the entire dictionary word.
export function SaveSense({
  headword,
  senseId,
  details,
}: {
  headword: string;
  senseId: string;
  details?: (word: Schema['Word'], sense: Schema['Sense']) => ReactNode;
}) {
  const [open, show] = useState(!!details);
  const words = useQuery(
    'searchDictionary',
    open ? { query: { q: headword, direction: 'EnVi' } } : null
  );
  const match = words.value?.items.find(
    w => w.headword.toLowerCase() === headword.toLowerCase()
  );
  const word = useQuery(
    'getWord',
    match ? { path: { wordId: match.wordId } } : null
  );
  const fallback = <a href="#/dictionary">Tra trong từ điển →</a>;
  if (!open)
    return <button onClick={() => show(true)}>＋ Lưu vào bộ từ</button>;
  return (
    <Remote data={words}>
      {() =>
        match ? (
          <Remote data={word}>
            {entry => {
              const sense = entry.groups
                .flatMap(g => g.senses)
                .find(s => s.senseId === senseId);
              if (!sense) return fallback;
              return (
                <>
                  {details?.(entry, sense)}
                  <SaveWord wordId={entry.wordId} />
                </>
              );
            }}
          </Remote>
        ) : (
          fallback
        )
      }
    </Remote>
  );
}
