import { useState } from 'react';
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
}: {
  headword: string;
  senseId: string;
}) {
  const [open, show] = useState(false);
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
            {entry =>
              entry.groups.some(g =>
                g.senses.some(s => s.senseId === senseId)
              ) ? (
                <SaveWord wordId={entry.wordId} />
              ) : (
                fallback
              )
            }
          </Remote>
        ) : (
          fallback
        )
      }
    </Remote>
  );
}
