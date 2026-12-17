import { PageTitle, useSummaryData } from '../learner/Notebook';
import { SkillArt } from '../../shared/ui/SkillArt';
import { Lesson } from '../learner/Library';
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
          <div className="book-columns dictionary-entry">
            <section className="paper taped">
              <h1>
                {w.headword} · {w.displayLevel}
              </h1>
              <h2>{w.shortMeaningVi}</h2>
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
                          {
                            path: { deckId: fields(e)('deck') },
                            body: { wordId },
                          },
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
              <div className="tabs">
                {w.forms.map(x => (
                  <span key={x.label}>
                    {x.label} · {x.form}
                  </span>
                ))}
              </div>
              {w.groups.map(g => (
                <div
                  className="slip"
                  key={g.partOfSpeech}
                >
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
            </section>
            <div className="stack">
              <section className="paper sand">
                <h2>
                  <SkillArt kind="Friends" />
                  Họ từ.
                </h2>
                {!w.family.length && <p>Chưa có từ liên quan.</p>}
                {w.family.map(f => (
                  <div key={f.partOfSpeech}>
                    <small>{f.partOfSpeech}</small>
                    {f.words.map(y => (
                      <a
                        className="slip"
                        key={y.wordId}
                        href={'#/dictionary/' + y.wordId}
                      >
                        {y.headword}
                        <small>{y.meaningVi}</small>
                      </a>
                    ))}
                  </div>
                ))}
              </section>
              <section className="paper graph sky">
                <h2>
                  <SkillArt kind="Vocabulary" />
                  Cụm từ kết hợp.
                </h2>
                {!w.collocations.length && <p>Chưa có cụm từ.</p>}
                {w.collocations.map(c => (
                  <div
                    className="slip"
                    key={c.textEn}
                  >
                    <b>{c.textEn}</b>
                    <small>{c.textVi}</small>
                  </div>
                ))}
              </section>
            </div>
          </div>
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
function Pronunciation() {
  const { user } = useAccount();
  const prefs = useQuery(
    'getPreferences',
    user?.nextStep === 'Learn' ? {} : null
  );
  const [choice, swap] = useState<Schema['Accent']>(),
    [selected, choose] = useState('');
  const accent = choice ?? prefs.value?.preferences?.accent ?? 'US';
  const sounds = useQuery('listSounds', { query: { accent } });
  return (
    <>
      <PageTitle
        page="sounds"
        action={
          <a
            className="action"
            href="#/dictionary"
          >
            Tra từ →
          </a>
        }
      >
        {(['UK', 'US'] as const).map(a => (
          <button
            key={a}
            aria-pressed={a === accent}
            onClick={() => {
              swap(a);
              choose('');
            }}
          >
            {a === 'UK' ? 'Anh – Anh' : 'Anh – Mỹ'}
          </button>
        ))}
        {sounds.value && <span>{sounds.value.items.length} âm</span>}
      </PageTitle>
      <Remote data={sounds}>
        {s => {
          const current =
            s.items.find(x => x.soundId === selected) ??
            s.items.find(x => x.audioId) ??
            s.items[0];
          if (!current) return <p>Chưa có âm cho giọng này.</p>;
          const groups = Array.from(new Set(s.items.map(x => x.category)));
          return (
            <>
              <section className="paper">
                <div className="bar">
                  <div>
                    <h2>
                      <SkillArt kind="Pronunciation" />
                      Luyện âm {current.symbol}
                    </h2>
                    <p>{current.guideVi}</p>
                  </div>
                  {current.audioId && <Sound id={current.audioId} />}
                  <Recorder key={current.soundId + accent} />
                </div>
              </section>
              <div className="sound-grid">
                {groups.map((g, i) => (
                  <section
                    key={g}
                    className={
                      'paper ' + (i === 1 || i === 2 ? 'sand' : 'graph')
                    }
                  >
                    <h2>{g}</h2>
                    <div>
                      {s.items
                        .filter(x => x.category === g)
                        .sort((a, b) => a.row - b.row || a.column - b.column)
                        .map(x => (
                          <button
                            key={x.soundId}
                            aria-pressed={current.soundId === x.soundId}
                            onClick={() => choose(x.soundId)}
                          >
                            <b>{x.symbol}</b>
                            <small>{x.guideVi?.split(' · ')[0]}</small>
                          </button>
                        ))}
                    </div>
                  </section>
                ))}
              </div>
            </>
          );
        }}
      </Remote>
      {user?.nextStep === 'Learn' && (
        <section className="paper aqua shelf">
          <h2>Bài luyện phát âm.</h2>
          <List
            id="listLessons"
            input={{ query: { module: 'Pronounce' } }}
            render={l => (
              <Lesson
                key={l.lessonId}
                item={l}
              />
            )}
          />
        </section>
      )}
    </>
  );
}
export function Dictionary({ id, page }: { id?: string; page: string }) {
  const [q, set] = useState(''),
    [direction, choose] = useState<Schema['Direction']>('EnVi');
  if (page === 'sounds') return <Pronunciation />;
  return (
    <>
      <PageTitle
        page="dictionary"
        action={
          <Search
            onSearch={set}
            label={
              page === 'dictionary' ? 'Nhập từ cần tra' : 'Tìm trong danh sách'
            }
            required={page === 'dictionary'}
          />
        }
      >
        {page === 'dictionary' ? (
          <select
            value={direction}
            aria-label="Chiều tra"
            onChange={e => choose(e.target.value as Schema['Direction'])}
          >
            <option value="EnVi">Anh → Việt</option>
            <option value="ViEn">Việt → Anh</option>
          </select>
        ) : (
          <a href="#/dictionary">Tra từ</a>
        )}
        <a href="#/verbs">Động từ bất quy tắc</a>
        <a href="#/affixes">Tiền tố và hậu tố</a>
        <a href="#/sounds">Bảng IPA</a>
      </PageTitle>
      {page === 'dictionary' && id && !q ? (
        <Word wordId={id} />
      ) : (
        <section className="paper taped">
          {page === 'dictionary' && !q && (
            <>
              <h2>
                <SkillArt kind="Dictionary" />
                Tìm nghĩa và cách phát âm.
              </h2>
              <p>
                Chọn chiều tra, nhập một từ và nhấn Tìm để xem ví dụ và các cụm
                từ liên quan.
              </p>
            </>
          )}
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
        </section>
      )}
    </>
  );
}
function Cards({ deckId, review }: { deckId?: string; review: boolean }) {
  const summaryData = useSummaryData();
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
                                summaryData?.xp.reload();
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
      <PageTitle page="vocabulary">
        <a href="#/vocabulary">Từ vựng đề xuất</a>
        <a
          aria-current={review ? undefined : 'page'}
          href="#/decks"
        >
          Bộ từ cá nhân
        </a>
        {can('study.learn') && <a href="#/review">Ôn thẻ đến hạn</a>}
      </PageTitle>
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
