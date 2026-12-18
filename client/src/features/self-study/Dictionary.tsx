import { useCollection } from '../../shared/api/useCollection';
import { SaveWord } from './SaveWord';
import { PageTitle, useSummaryData } from '../learner/Notebook';
import { SkillArt } from '../../shared/ui/SkillArt';
import { Lesson } from '../learner/Library';
import { useRef, useState } from 'react';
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
const grammarLabels = new Map(
  Object.entries({
    verb: 'Động từ',
    noun: 'Danh từ',
    adjective: 'Tính từ',
    adverb: 'Trạng từ',
    pronoun: 'Đại từ',
    preposition: 'Giới từ',
    conjunction: 'Liên từ',
    determiner: 'Từ hạn định',
    interjection: 'Thán từ',
  })
);
const partLabel = (name: string) =>
  grammarLabels.get(name.toLowerCase()) ?? name;

function Pronunciations({ word }: { word: Schema['Word'] }) {
  const player = useRef<HTMLAudioElement>(null);
  const [error, fail] = useState(false);
  async function play(id: string) {
    const audio = player.current;
    if (!audio) return;
    fail(false);
    audio.src = urlFor('getDictionaryAudio', { assetId: id });
    try {
      await audio.play();
    } catch (e) {
      if (!(e instanceof DOMException && e.name === 'AbortError')) fail(true);
    }
  }
  return (
    <>
      <audio ref={player} />
      <div className="split pronunciation-row">
        {(
          [
            ['US', word.ipaUs, word.audioUsId],
            ['UK', word.ipaUk, word.audioUkId],
          ] as const
        ).map(([accent, ipa, audioId]) => (
          <div key={accent}>
            <b>{accent}</b> {ipa}
            {audioId ? (
              <button
                type="button"
                onClick={() => play(audioId)}
                aria-label={'Nghe ' + word.headword + ' giọng ' + accent}
              >
                <svg
                  viewBox="0 0 24 24"
                  width="17"
                  height="17"
                  stroke="currentColor"
                  strokeWidth="1.7"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  fill="none"
                  aria-hidden="true"
                >
                  <path d="M3 9h4l5-5v16l-5-5H3zM16 9a4 4 0 0 1 0 6M19 6a8 8 0 0 1 0 12" />
                </svg>
              </button>
            ) : (
              <small>Chưa có âm mẫu</small>
            )}
          </div>
        ))}
      </div>
      {error && (
        <p role="alert">Không phát được âm mẫu. Nhấn loa để thử lại.</p>
      )}
    </>
  );
}

function FeaturedWord() {
  const verbs = useQuery('listIrregularVerbs', { query: { limit: 1 } });
  return (
    <Remote data={verbs}>
      {v =>
        v.items.length ? (
          <Word wordId={v.items[0].wordId} />
        ) : (
          <section className="paper taped">
            <h2>
              <SkillArt kind="Dictionary" />
              Tìm nghĩa và cách phát âm.
            </h2>
            <p>
              Chọn chiều tra, nhập một từ và nhấn Tìm để xem ví dụ và các cụm từ
              liên quan.
            </p>
          </section>
        )
      }
    </Remote>
  );
}

function Word({ wordId }: { wordId: string }) {
  const data = useQuery('getWord', { path: { wordId } });
  return (
    <Remote data={data}>
      {w => (
        <>
          <div className="book-columns dictionary-entry">
            <section className="paper taped">
              <div className="headword">
                <h1 lang="en">{w.headword}</h1>
                {w.displayLevel && <b>{w.displayLevel}</b>}
                {w.partsOfSpeech.map(pos => (
                  <small key={pos}>{partLabel(pos)}</small>
                ))}
                <SaveWord wordId={wordId} />
              </div>
              <Pronunciations word={w} />
              {w.affixes.length > 0 && (
                <div className="tabs">
                  <b>Cấu tạo từ</b>
                  {w.affixes.map(a => (
                    <a
                      key={a.affixId}
                      href={'#/affixes/' + a.affixId}
                    >
                      {a.form} · {a.meaningVi}
                    </a>
                  ))}
                </div>
              )}
              {w.shortMeaningVi && <h2>{w.shortMeaningVi}</h2>}
              {w.explanationVi && <p>{w.explanationVi}</p>}
              {w.forms.length > 0 && (
                <div className="tabs">
                  {w.forms.map(x => (
                    <span key={x.label + x.form}>
                      {x.label} · {x.form}
                    </span>
                  ))}
                </div>
              )}
              {w.groups.map(g => (
                <details
                  open
                  className="slip senses"
                  key={g.partOfSpeech}
                >
                  <summary>
                    {partLabel(g.partOfSpeech)} · {g.senses.length} nghĩa
                  </summary>
                  {g.senses.map((s, i) => (
                    <article key={s.senseId}>
                      <span>{i + 1}</span>
                      <h3>
                        {s.meaningVi} <small>{s.cefr}</small>
                      </h3>
                      {s.definitionEn && <p lang="en">{s.definitionEn}</p>}
                      {s.explanationVi && <p>{s.explanationVi}</p>}
                      {s.examples.map(e => (
                        <div
                          key={e.textEn}
                          className="sense-example"
                        >
                          <b lang="en">{e.textEn}</b>
                          <small>{e.textVi}</small>
                        </div>
                      ))}
                      {[s.synonyms, s.antonyms].map(
                        (xs, i) =>
                          xs.length > 0 && (
                            <p key={i}>
                              {i ? 'Trái nghĩa' : 'Đồng nghĩa'} ·{' '}
                              {xs
                                .map(
                                  y =>
                                    y.headword +
                                    (y.meaningVi
                                      ? ' (' + y.meaningVi + ')'
                                      : '')
                                )
                                .join(', ')}
                            </p>
                          )
                      )}
                    </article>
                  ))}
                </details>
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
                    <small>{partLabel(f.partOfSpeech)}</small>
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
const summary = (w: Schema['WordSummary'], onClick?: () => void) => (
  <a
    onClick={onClick}
    key={w.wordId}
    href={'#/dictionary/' + w.wordId}
  >
    <h2>
      {w.headword}
      {w.displayLevel && ' · ' + w.displayLevel}
    </h2>
    {w.ipaUs && w.ipaUs + ' · '}
    {w.shortMeaningVi}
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
function Formations({ q, id }: { q: string; id?: string }) {
  const [kind, pick] = useState<Schema['AffixKind']>('Prefix');
  const all = useCollection('listAffixes', {
    query: { q: id ? undefined : q || undefined },
  });
  return (
    <Remote data={all}>
      {items => {
        if (id) {
          const active = items.find(x => x.affixId === id);
          return (
            <>
              <div className="bar">
                <h2>
                  {active && (
                    <>
                      {active.form} · {active.meaningVi}
                    </>
                  )}
                </h2>
                <a
                  className="action"
                  href="#/affixes"
                >
                  ← Cấu tạo từ
                </a>
              </div>
              <List
                id="getAffixWords"
                input={{ path: { affixId: id }, query: { q: q || undefined } }}
                render={w => summary(w)}
              />
            </>
          );
        }
        const visible = items.filter(a => a.kind === kind);
        return (
          <>
            <h2>
              <SkillArt kind="Vocabulary" />
              Cấu tạo từ.
            </h2>
            <div className="tabs">
              {(['Prefix', 'Suffix'] as const).map(t => (
                <button
                  key={t}
                  aria-pressed={t === kind}
                  onClick={() => pick(t)}
                >
                  {t === 'Prefix' ? 'Tiền tố' : 'Hậu tố'} ·{' '}
                  {items.filter(x => x.kind === t).length}
                </button>
              ))}
            </div>
            {visible.length ? (
              <div className="topic-grid">
                {visible.map(a => (
                  <a
                    className="slip formation"
                    href={'#/affixes/' + a.affixId}
                    key={a.affixId}
                  >
                    <b>{a.form}</b>
                    {a.meaningVi}
                  </a>
                ))}
              </div>
            ) : (
              <p>Chưa có kết quả trong nhóm này.</p>
            )}
          </>
        );
      }}
    </Remote>
  );
}
function Irregulars({ q }: { q: string }) {
  const all = useCollection('listIrregularVerbs', {
    query: { q: q || undefined },
  });
  const [initial, pick] = useState('');
  return (
    <Remote data={all}>
      {items => {
        const verbs = [...items].sort((a, b) =>
          a.infinitive.localeCompare(b.infinitive, 'en')
        );
        const initials = [
          ...new Set(verbs.map(x => x.infinitive[0].toUpperCase())),
        ];
        const rows = verbs.filter(
          v => !initial || v.infinitive.toUpperCase().startsWith(initial)
        );
        return (
          <>
            <div className="bar">
              <h2>
                <SkillArt kind="Grammar" />
                Động từ bất quy tắc.
              </h2>
              <b>{rows.length} động từ</b>
            </div>
            <div className="tabs">
              <button
                aria-pressed={!initial}
                onClick={() => pick('')}
              >
                Tất cả
              </button>
              {initials.map(i => (
                <button
                  key={i}
                  aria-pressed={initial === i}
                  onClick={() => pick(i)}
                >
                  {i}
                </button>
              ))}
            </div>
            {!rows.length ? (
              <p>Chưa tìm thấy động từ phù hợp.</p>
            ) : (
              <div className="verb-table">
                <table aria-label="Động từ bất quy tắc">
                  <thead>
                    <tr>
                      <th>Nguyên thể</th>
                      <th>Quá khứ</th>
                      <th>Phân từ II</th>
                      <th>Nghĩa</th>
                    </tr>
                  </thead>
                  <tbody>
                    {rows.map(v => (
                      <tr key={v.wordId}>
                        <th scope="row">
                          <a href={'#/dictionary/' + v.wordId}>
                            {v.infinitive}
                          </a>
                        </th>
                        <td>{v.pastSimple.join(', ')}</td>
                        <td>{v.pastParticiple.join(', ')}</td>
                        <td>{v.meaningVi}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </>
        );
      }}
    </Remote>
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
      {page === 'dictionary' && !q ? (
        id ? (
          <Word wordId={id} />
        ) : (
          <FeaturedWord />
        )
      ) : (
        <section className="paper taped">
          {page === 'affixes' ? (
            <Formations
              q={q}
              id={id}
            />
          ) : page === 'verbs' ? (
            <Irregulars
              q={q}
              key={q}
            />
          ) : (
            q && (
              <List
                id="searchDictionary"
                input={{ query: { q, direction } }}
                render={w =>
                  summary(w, w.wordId === id ? () => set('') : undefined)
                }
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
