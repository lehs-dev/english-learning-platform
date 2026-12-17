import { useState } from 'react';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import { List, Remote, Status, Search, fields } from '../../shared/ui/Remote';
import { useAccount } from '../../shared/api/session';
import { urlFor, type Schema } from '../../shared/api/v2';
import { Recorder } from '../../shared/media/Recorder';
import { Device } from './Device';
function Sound({ id }: { id: string | null }) {
  return id ? (
    <audio
      controls
      preload="none"
      src={urlFor('getDictionaryAudio', { assetId: id })}
    />
  ) : (
    <small>Chưa có âm mẫu</small>
  );
}
function Word({ wordId }: { wordId: string }) {
  const { user } = useAccount(),
    data = useQuery('getWord', { path: { wordId } });
  const decks = useQuery('listDecks', user?.nextStep === 'Learn' ? {} : null),
    job = useCommand();
  return (
    <Remote data={data}>
      {w => (
        <>
          <h1>
            {w.headword} · {w.displayLevel}
          </h1>
          <p>{w.explanationVi}</p>
          <div className="split">
            <div>
              UK {w.ipaUk}
              <Sound id={w.audioUkId} />
            </div>
            <div>
              US {w.ipaUs}
              <Sound id={w.audioUsId} />
            </div>
          </div>
          <Remote data={decks}>
            {d =>
              d.items.length ? (
                <form
                  className="bar"
                  onSubmit={e =>
                    job.run(
                      'saveCard',
                      { path: { deckId: fields(e)('deck') }, body: { wordId } },
                      () => job.notify('Đã lưu cả mục từ.')
                    )
                  }
                >
                  <select
                    aria-label="Bộ từ"
                    name="deck"
                  >
                    {d.items.map(x => (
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
              )
            }
          </Remote>
          <Status job={job} />
          {w.forms.map(x => (
            <span key={x.label}>
              {x.label} · {x.form}
            </span>
          ))}
          {w.groups.map(g => (
            <div key={g.partOfSpeech}>
              <h2>{g.partOfSpeech}</h2>
              {g.senses.map(s => (
                <article key={s.senseId}>
                  <h3>
                    {s.meaningVi} {s.cefr}
                  </h3>
                  <p>
                    {s.definitionEn} {s.explanationVi}
                  </p>
                  {s.examples.map(e => (
                    <p key={e.textEn}>
                      {e.textEn} · {e.textVi}
                    </p>
                  ))}
                  {[s.synonyms, s.antonyms].map(
                    (xs, i) =>
                      xs.length > 0 && (
                        <p key={i}>
                          {i ? 'Trái nghĩa' : 'Đồng nghĩa'} ·{' '}
                          {xs.map(y => y.headword).join(', ')}
                        </p>
                      )
                  )}
                </article>
              ))}
            </div>
          ))}
          {w.family.map(f => (
            <p key={f.partOfSpeech}>
              Họ từ · {f.words.map(y => y.headword).join(', ')}
            </p>
          ))}
          {w.collocations.map(c => (
            <p key={c.textEn}>
              {c.textEn} · {c.textVi}
            </p>
          ))}
        </>
      )}
    </Remote>
  );
}
const summary = (w: Schema['WordSummary']) => (
  <a
    key={w.wordId}
    href={'#/dictionary/' + w.wordId}
  >
    <h2>
      {w.headword} · {w.displayLevel}
    </h2>
    {w.ipaUs} · {w.shortMeaningVi}
  </a>
);
export function Dictionary({ id, page }: { id?: string; page: string }) {
  const [q, set] = useState(''),
    [direction, choose] = useState<Schema['Direction']>('EnVi'),
    [accent, swap] = useState<Schema['Accent']>('US');
  const sounds = useQuery(
    'listSounds',
    page === 'sounds' ? { query: { accent } } : null
  );
  return (
    <section className="sheet">
      <div className="bar">
        <a href="#/dictionary">Từ điển</a>
        <a href="#/verbs">Động từ bất quy tắc</a>
        <a href="#/affixes">Tiền tố và hậu tố</a>
        <a href="#/sounds">Bảng IPA</a>
      </div>
      {page === 'sounds' ? (
        <>
          <select
            aria-label="Giọng"
            onChange={e => swap(e.target.value as Schema['Accent'])}
          >
            <option>US</option>
            <option>UK</option>
          </select>
          <Recorder />
          <Remote data={sounds}>
            {s =>
              s.items.map(x => (
                <article key={x.soundId}>
                  <h2>{x.symbol}</h2>
                  <p>{x.guideVi}</p>
                  <Sound id={x.audioId} />
                </article>
              ))
            }
          </Remote>
        </>
      ) : page === 'dictionary' && id ? (
        <Word wordId={id} />
      ) : (
        <>
          {page === 'dictionary' && (
            <select
              aria-label="Chiều tra"
              onChange={e => choose(e.target.value as Schema['Direction'])}
            >
              <option value="EnVi">Anh → Việt</option>
              <option value="ViEn">Việt → Anh</option>
            </select>
          )}
          <Search
            onSearch={set}
            label="Nhập từ cần tra"
            required={page === 'dictionary'}
          />
          {page === 'affixes' ? (
            id ? (
              <List
                id="getAffixWords"
                input={{ path: { affixId: id }, query: { q } }}
                render={summary}
              />
            ) : (
              <List
                id="listAffixes"
                input={{ query: { q } }}
                render={a => (
                  <a
                    href={'#/affixes/' + a.affixId}
                    key={a.affixId}
                  >
                    {a.form} · {a.meaningVi}
                  </a>
                )}
              />
            )
          ) : page === 'verbs' ? (
            <List
              id="listIrregularVerbs"
              input={{ query: { q } }}
              render={v => (
                <p key={v.wordId}>
                  {v.infinitive} · {v.pastSimple.join(', ')} ·{' '}
                  {v.pastParticiple.join(', ')} · {v.meaningVi}
                </p>
              )}
            />
          ) : (
            q && (
              <List
                id="searchDictionary"
                input={{ query: { q, direction } }}
                render={summary}
              />
            )
          )}
        </>
      )}
    </section>
  );
}
function Cards({ deckId, review }: { deckId?: string; review: boolean }) {
  const [revision, set] = useState(0),
    job = useCommand(),
    refresh = () => set(v => v + 1);
  function remove(c: Schema['Card'], last = c.isLastCopy) {
    if (
      last &&
      !confirm('Đây là thẻ cuối cùng. Xóa thẻ và lịch ôn của từ này?')
    )
      return;
    job.run(
      'removeCard',
      {
        path: { deckId: c.deckId, cardId: c.cardId },
        stamp: c.stamp,
        query: { confirmLastCard: last || undefined },
      },
      refresh,
      e => {
        if (!last && e.code === 'deck.last_card_confirmation_required') {
          queueMicrotask(() => remove(c, true));
          return true;
        }
        return false;
      }
    );
  }
  return (
    <>
      {!review && deckId && (
        <form
          className="bar"
          onSubmit={e => {
            const get = fields(e),
              form = e.currentTarget;
            job.run(
              'saveCard',
              {
                path: { deckId },
                body: { english: get('en'), vietnamese: get('vi') },
              },
              () => {
                form.reset();
                refresh();
              }
            );
          }}
        >
          <input
            name="en"
            required
            aria-label="Tiếng Anh"
            placeholder="Tiếng Anh"
          />
          <input
            name="vi"
            required
            aria-label="Tiếng Việt"
            placeholder="Tiếng Việt"
          />
          <button disabled={job.busy}>Thêm thẻ</button>
        </form>
      )}
      <Status job={job} />
      <List
        key={revision}
        id="listCards"
        input={{ query: { deckId, dueOnly: review } }}
        empty={review ? 'Đã hết thẻ đến hạn.' : 'Bộ này chưa có thẻ.'}
        render={c => {
          const path = { cardId: c.cardId },
            expectedStamp = c.stamp;
          return (
            <article key={c.cardId}>
              <h2>{c.english}</h2>
              <small>{c.dueAt && new Date(c.dueAt).toLocaleString('vi')}</small>
              <details open={!review}>
                <summary>Xem nghĩa</summary>
                <p>{c.vietnamese}</p>
                {c.wordId && (
                  <a href={'#/dictionary/' + c.wordId}>Xem tất cả nghĩa</a>
                )}
                {review && (
                  <div className="bar">
                    {(['Again', 'Hard', 'Good', 'Easy'] as const).map(
                      (rating, i) => (
                        <button
                          disabled={job.busy}
                          key={rating}
                          onClick={() =>
                            job.run(
                              'reviewCard',
                              { path, body: { rating, expectedStamp } },
                              r => {
                                job.notify('Đã ôn · +' + r.xpAwarded + ' XP');
                                refresh();
                              }
                            )
                          }
                        >
                          {['Quên', 'Khó', 'Nhớ', 'Dễ'][i]}
                        </button>
                      )
                    )}
                  </div>
                )}
              </details>
              {!review && (
                <div className="bar">
                  <button
                    disabled={job.busy}
                    onClick={() =>
                      job.run(
                        'pauseCard',
                        {
                          path,
                          body: { expectedStamp, isPaused: !c.isPaused },
                        },
                        refresh
                      )
                    }
                  >
                    {c.isPaused ? 'Tiếp tục ôn' : 'Tạm dừng'}
                  </button>
                  <button
                    disabled={job.busy}
                    onClick={() => remove(c)}
                  >
                    Gỡ thẻ
                  </button>
                </div>
              )}
            </article>
          );
        }}
      />
    </>
  );
}
export function Decks({ id, review }: { id?: string; review: boolean }) {
  const [n, set] = useState(0),
    job = useCommand(),
    { can } = useAccount();
  return (
    <section className="sheet">
      <div className="bar">
        <a href="#/decks">Bộ từ cá nhân</a>
        {can('study.learn') && <a href="#/review">Ôn thẻ đến hạn</a>}
      </div>
      {review ? (
        <Device>
          <Cards review />
        </Device>
      ) : id ? (
        <Cards
          deckId={id}
          review={false}
        />
      ) : (
        <>
          <form
            className="bar"
            onSubmit={e => {
              const title = fields(e)('title'),
                form = e.currentTarget;
              job.run('createDeck', { body: { title } }, () => {
                form.reset();
                set(n + 1);
              });
            }}
          >
            <input
              name="title"
              aria-label="Tên bộ"
              placeholder="Tên bộ từ"
              required
            />
            <button disabled={job.busy}>Tạo bộ từ</button>
          </form>
          <Status job={job} />
          <List
            key={n}
            id="listDecks"
            input={{}}
            render={d => (
              <a
                key={d.deckId}
                href={'#/decks/' + d.deckId}
              >
                {d.title} · {d.cardCount} thẻ · {d.dueCount} đến hạn
              </a>
            )}
          />
        </>
      )}
    </section>
  );
}
