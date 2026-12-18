import { subjectArt } from './lessonLabels';
import { useCollection } from '../../shared/api/useCollection';
import { go } from '../../shared/navigation/useHashRoute';
import { useEffect, useState } from 'react';
import { PageTitle } from './Notebook';
import { Lesson, levels, modes } from './Library';
import { useQuery } from '../../shared/api/useQuery';
import { useAccount } from '../../shared/api/session';
import { SkillArt } from '../../shared/ui/SkillArt';
import { List, Remote, Search } from '../../shared/ui/Remote';
import type { Schema } from '../../shared/api/v2';

function LevelFilter({
  value,
  set,
}: {
  value?: Schema['Level'];
  set: (v?: Schema['Level']) => void;
}) {
  return (
    <div className="tabs">
      <button
        aria-pressed={!value}
        onClick={() => set()}
      >
        Tất cả
      </button>
      {levels.map(l => (
        <button
          key={l}
          aria-pressed={l === value}
          onClick={() => set(l)}
        >
          {l}
        </button>
      ))}
    </div>
  );
}
function PathLink({ p }: { p: Schema['Path'] }) {
  return (
    <a
      className="slip path-link"
      href={
        '#/paths/' +
        p.pathId +
        '?from=' +
        (p.kind === 'Core' ? 'grammar' : 'typing')
      }
    >
      <span className="bar">
        <strong>
          {p.minLevel}
          {p.maxLevel !== p.minLevel && '–' + p.maxLevel}
        </strong>
        <SkillArt kind="Roadmap" />
      </span>
      <b>{p.title}</b>
      <small>{p.lessonCount} bài　→</small>
    </a>
  );
}
export function Typing() {
  const topics = useCollection('listTopics', { query: { module: 'Typing' } });
  const routes = useCollection('listPaths', {
    query: { kind: 'Topic', module: 'Typing' },
  });
  return (
    <>
      <PageTitle
        page="typing"
        action={
          <a
            className="action"
            href="#/lessons?module=Typing"
          >
            Tất cả bài gõ →
          </a>
        }
      >
        <span>Từ vựng · Mảnh câu · Câu hoàn chỉnh</span>
        <span>Nghe và gõ</span>
        <span>Kiểm tra từng câu</span>
        <a href="#/progress">Lịch sử học</a>
      </PageTitle>
      <section className="paper taped graph level-list">
        <h2>
          <SkillArt kind="Roadmap" />
          Lộ trình đề xuất.
        </h2>
        <List
          id="listPaths"
          input={{ query: { kind: 'Guided', module: 'Typing' } }}
          render={p => (
            <PathLink
              key={p.pathId}
              p={p}
            />
          )}
          empty="Chưa có lộ trình gõ câu. Bạn có thể chọn bài theo chủ đề bên dưới."
        />
      </section>
      <Remote data={routes}>
        {paths => (
          <Remote data={topics}>
            {items => {
              const groups = new Map<string, Schema['Topic'][]>();
              for (const t of items) {
                if (items.some(c => c.parentId === t.topicId)) continue;
                const name =
                  items.find(x => x.topicId === t.parentId)?.title ??
                  'Chủ đề luyện gõ';
                groups.set(name, [...(groups.get(name) ?? []), t]);
              }
              return (
                <>
                  {[...groups].map(([title, items], i) => (
                    <section
                      className={'paper ' + (i % 2 ? 'peach taped' : 'sand')}
                      key={title}
                    >
                      <div className="bar">
                        <h2>
                          <SkillArt kind={i % 2 ? 'Teacher' : 'Home'} />
                          {title}.
                        </h2>
                        <b>{items.length} chủ đề</b>
                      </div>
                      <div className="topic-grid">
                        {items.map(t => {
                          const route = paths.find(
                            p => p.topicId === t.topicId
                          );
                          return (
                            <a
                              className="slip"
                              href={
                                route
                                  ? '#/paths/' + route.pathId + '?from=typing'
                                  : '#/lessons?module=Typing&topic=' + t.topicId
                              }
                              key={t.topicId}
                            >
                              <SkillArt kind={subjectArt(t.title, 'Roadmap')} />
                              <span>
                                {t.title}
                                <small>
                                  {route
                                    ? route.minLevel +
                                      ' · ' +
                                      route.lessonCount +
                                      ' bài'
                                    : 'Chọn bài →'}
                                </small>
                              </span>
                            </a>
                          );
                        })}
                      </div>
                    </section>
                  ))}
                  {!groups.size && (
                    <a href="#/lessons?module=Typing">Tìm bài theo chủ đề →</a>
                  )}
                </>
              );
            }}
          </Remote>
        )}
      </Remote>
    </>
  );
}
export function Vocabulary() {
  const { can } = useAccount();
  const sets = useQuery('listPaths', {
    query: { kind: 'Vocabulary', limit: 100 },
  });
  return (
    <>
      <PageTitle page="vocabulary">
        <a href="#/decks">Từ vựng của tôi</a>
        <a
          aria-current="page"
          href="#/vocabulary"
        >
          Từ vựng đề xuất
        </a>
        <a href="#/oxford">Tìm bộ từ</a>
      </PageTitle>
      <section className="paper sand taped">
        <h2>
          <SkillArt kind="Vocabulary" />
          Bộ từ vựng đề xuất.
        </h2>
        <Remote data={sets}>
          {v => {
            const featured = v.items
              .filter(p => /oxford/i.test(p.title))
              .slice(0, 2);
            function card(p: Schema['Path']) {
              const info = p.vocabulary;
              return (
                <a
                  key={p.pathId}
                  className="slip word-set"
                  href={'#/paths/' + p.pathId + '?from=vocabulary'}
                >
                  <div className="bar">
                    <h2>{p.title}</h2>
                    <SkillArt kind={subjectArt(p.title, 'Vocabulary')} />
                  </div>
                  <div className="bar">
                    <span>
                      {p.minLevel}–{p.maxLevel}
                    </span>
                    <strong>
                      {info
                        ? info.completedWordCount + '/' + info.wordCount + ' từ'
                        : p.lessonCount + ' bài'}
                    </strong>
                  </div>
                  {info && (
                    <progress
                      max={info.wordCount || 1}
                      value={info.completedWordCount}
                      aria-label={p.title}
                    />
                  )}
                </a>
              );
            }
            return (
              <>
                <div className="featured-sets">
                  <div className="slip word-set">
                    <div className="bar">
                      <h2>Bộ từ của bạn</h2>
                      <SkillArt kind="Vocabulary" />
                    </div>
                    <p>Lưu từ khi tra nghĩa hoặc tạo thẻ của riêng bạn.</p>
                    <div className="bar">
                      <a
                        href="#/decks"
                        className="action"
                      >
                        ＋ Tạo bộ từ
                      </a>
                      {can('study.learn') && <a href="#/review">Ôn tập →</a>}
                    </div>
                  </div>
                  {featured.map(card)}
                </div>
                <div className="topic-grid">
                  {v.items.filter(p => !featured.includes(p)).map(card)}
                </div>
                {v.nextCursor && <a href="#/oxford">Xem tất cả bộ từ →</a>}
              </>
            );
          }}
        </Remote>
      </section>
      <section className="paper sky shelf">
        <h2>
          <SkillArt kind="Teacher" />
          Luyện tập theo chủ đề.
        </h2>
        <List
          id="listLessons"
          input={{ query: { module: 'Vocab' } }}
          render={l => (
            <Lesson
              key={l.lessonId}
              item={l}
            />
          )}
        />
      </section>
    </>
  );
}
function GrammarChapters({ pathId }: { pathId: string }) {
  const detail = useQuery('getPath', { path: { pathId } });
  const { can } = useAccount();
  return (
    <Remote data={detail}>
      {p => (
        <>
          <h2>
            {p.title}{' '}
            <small>
              · {p.groups.length} nhóm · {p.lessonCount} bài
            </small>
          </h2>
          <div className="grammar-chapters">
            {p.groups.map(g => (
              <article
                className="slip"
                key={g.groupId}
              >
                <h3>
                  <b>{g.sortNo}</b>
                  {g.title}
                </h3>
                {g.items.map(({ lesson: l, sortNo }) => (
                  <div
                    key={sortNo}
                    className="rule-row"
                  >
                    <span aria-hidden="true" />
                    <a
                      href={
                        can('study.learn')
                          ? '#/study/' + l.lessonId + '?mode=' + l.defaultMode
                          : '#/login'
                      }
                    >
                      {l.title}
                      <small>{l.minutes} phút</small>
                    </a>
                    {can('study.learn') &&
                      l.availableModes.includes('Quiz') && (
                        <a
                          className="rule-quiz"
                          href={'#/study/' + l.lessonId + '?mode=Quiz'}
                          aria-label={'Luyện tập ' + l.title}
                        >
                          Luyện →
                        </a>
                      )}
                  </div>
                ))}
              </article>
            ))}
          </div>
        </>
      )}
    </Remote>
  );
}
export function Grammar() {
  const [cefr, set] = useState<Schema['Level']>('A1'),
    [core, select] = useState(false);
  const paths = useCollection('listPaths', {
    query: {
      module: 'Grammar',
      kind: core ? 'Core' : 'Grammar',
      cefr: core ? undefined : cefr,
    },
  });
  return (
    <>
      <PageTitle
        page="grammar"
        action={
          <a
            href="#/lessons?module=Grammar"
            className="action"
          >
            Tất cả bài →
          </a>
        }
      >
        <button
          aria-pressed={!core}
          onClick={() => select(false)}
        >
          Theo lộ trình
        </button>
        <button
          aria-pressed={core}
          onClick={() => select(true)}
        >
          Ngữ pháp cốt lõi
        </button>
      </PageTitle>
      <section className="paper sand taped grammar-list">
        {!core && (
          <div className="tabs">
            {levels.map(l => (
              <button
                key={l}
                aria-pressed={l === cefr}
                onClick={() => set(l)}
              >
                {l}
              </button>
            ))}
          </div>
        )}
        <Remote data={paths}>
          {rows =>
            !rows.length ? (
              <>
                <p>Chưa có lộ trình phù hợp. Chọn bài ngữ pháp bên dưới.</p>
                <List
                  id="listLessons"
                  input={{
                    query: { module: 'Grammar', cefr: core ? undefined : cefr },
                  }}
                  render={l => (
                    <Lesson
                      key={l.lessonId}
                      item={l}
                    />
                  )}
                />
              </>
            ) : core ? (
              <>
                <h2>
                  <SkillArt kind="Grammar" />
                  Ngữ pháp cốt lõi.{' '}
                  <small>
                    {rows.length} nhóm ·{' '}
                    {rows.reduce((n, p) => n + p.lessonCount, 0)} bài
                  </small>
                </h2>
                <div className="rows">
                  {rows.map(p => (
                    <PathLink
                      key={p.pathId}
                      p={p}
                    />
                  ))}
                </div>
              </>
            ) : (
              rows.map(p => (
                <GrammarChapters
                  key={p.pathId}
                  pathId={p.pathId}
                />
              ))
            )
          }
        </Remote>
      </section>
      {!core && (
        <section className="paper sky level-list">
          <h2>
            <SkillArt kind="Roadmap" />
            Các cấp độ khác.
          </h2>
          <div className="rows">
            {levels.map(
              (l, i) =>
                l !== cefr && (
                  <button
                    className="slip byline"
                    key={l}
                    onClick={() => {
                      set(l);
                      window.scrollTo(0, 0);
                    }}
                  >
                    <strong>{l}</strong>
                    {
                      [
                        'Khởi đầu',
                        'Sơ cấp',
                        'Trung cấp',
                        'Trung cao cấp',
                        'Cao cấp',
                        'Thành thạo',
                      ][i]
                    }{' '}
                    →
                  </button>
                )
            )}
          </div>
        </section>
      )}
    </>
  );
}
function TopicFilter({
  module,
  topicId,
  select,
}: {
  module: 'Sentence' | 'Video';
  topicId?: string;
  select: (id?: string) => void;
}) {
  const topics = useCollection('listTopics', { query: { module } });
  return (
    <Remote data={topics}>
      {all => (
        <select
          aria-label="Chủ đề"
          value={topicId ?? ''}
          onChange={e => select(e.target.value || undefined)}
        >
          <option value="">Tất cả chủ đề</option>
          {all
            .filter(t => !all.some(c => c.parentId === t.topicId))
            .map(t => (
              <option
                key={t.topicId}
                value={t.topicId}
              >
                {t.title}
              </option>
            ))}
        </select>
      )}
    </Remote>
  );
}
function RandomSentence({
  cefr,
  topicId,
}: {
  cefr?: Schema['Level'];
  topicId?: string;
}) {
  const { can } = useAccount();
  const [draw, setDraw] = useState(false);
  const pool = useCollection(
    'listLessons',
    draw ? { query: { module: 'Sentence', mode: 'ViEn', cefr, topicId } } : null
  );
  useEffect(() => {
    const lessons = pool.value;
    if (lessons?.length)
      go(
        '/study/' +
          lessons[Math.floor(Math.random() * lessons.length)].lessonId +
          '?mode=ViEn'
      );
  }, [pool.value]);
  if (!can('study.learn')) return null;
  if (draw)
    return (
      <Remote data={pool}>
        {lessons =>
          lessons.length ? null : <p>Chưa có bài dịch Việt – Anh phù hợp.</p>
        }
      </Remote>
    );
  return <button onClick={() => setDraw(true)}>Dịch ngẫu nhiên</button>;
}
export function Reading() {
  const [cefr, set] = useState<Schema['Level']>(),
    [topicId, select] = useState<string>();
  return (
    <>
      <PageTitle page="reading">
        <span>Đọc bài song ngữ</span>
        <span>Dịch hai chiều Anh – Việt</span>
        <span>Kiểm tra từng câu</span>
      </PageTitle>
      <LevelFilter
        value={cefr}
        set={set}
      />
      <div className="split">
        {(['Sentence', 'Passage'] as const).map((module, i) => (
          <section
            className="paper reading-shelf"
            key={module}
          >
            <div className="bar">
              <h2>
                <SkillArt kind={i ? 'Reading' : 'Messages'} />
                {i ? 'Dịch đoạn văn.' : 'Dịch từng câu.'}
              </h2>
              <a
                className="action"
                href={'#/lessons?module=' + module}
              >
                Tất cả bài →
              </a>
            </div>
            <p>
              {i
                ? 'Đọc đối chiếu hai ngôn ngữ hoặc thử dịch một đoạn.'
                : 'Chọn một chủ đề và chiều dịch để luyện từng câu.'}
            </p>
            {!i && (
              <div className="bar exercise-filter">
                <TopicFilter
                  module="Sentence"
                  topicId={topicId}
                  select={select}
                />
                <RandomSentence
                  key={[topicId, cefr].join('-')}
                  topicId={topicId}
                  cefr={cefr}
                />
              </div>
            )}
            <List
              id="listLessons"
              input={{
                query: {
                  module,
                  cefr,
                  topicId: i ? undefined : topicId,
                  limit: i ? 3 : 6,
                },
              }}
              render={l => (
                <Lesson
                  key={l.lessonId}
                  item={l}
                />
              )}
            />
          </section>
        ))}
      </div>
      <section className="paper mint shelf taped">
        <h2>
          <SkillArt kind="Reading" />
          Đọc & dịch báo song ngữ.
        </h2>
        <List
          id="listLessons"
          input={{ query: { module: 'News', cefr } }}
          render={l => (
            <Lesson
              key={l.lessonId}
              item={l}
            />
          )}
        />
      </section>
    </>
  );
}
export function Videos() {
  const [topicId, select] = useState<string>(),
    [difficulty, filter] = useState<number>(),
    [q, search] = useState(''),
    [cefr, set] = useState<Schema['Level']>();
  const { can } = useAccount();
  return (
    <>
      <PageTitle page="videos">
        <TopicFilter
          module="Video"
          topicId={topicId}
          select={select}
        />
        <select
          aria-label="Độ khó"
          value={difficulty ?? ''}
          onChange={e => filter(Number(e.target.value) || undefined)}
        >
          <option value="">Mọi độ khó</option>
          <option value="1">Dễ</option>
          <option value="2">Vừa</option>
          <option value="3">Khó</option>
        </select>
        <Search
          label="Tìm video"
          onSearch={search}
        />
        <LevelFilter
          value={cefr}
          set={set}
        />
      </PageTitle>
      <div className="video-shelf">
        <List
          id="listLessons"
          input={{
            query: {
              module: 'Video',
              q: q || undefined,
              cefr,
              topicId,
              difficulty,
            },
          }}
          header={v => {
            const first = v.items[0];
            if (!first) return null;
            return (
              <>
                <div className="book-columns">
                  <section className="paper taped">
                    <h2>
                      <SkillArt kind="Video" />
                      Gợi ý bắt đầu.
                    </h2>
                    <div className="video-preview">
                      <div className="poster">
                        <SkillArt kind={subjectArt(first.title, 'Video')} />
                      </div>
                      <div>
                        <h2>{first.title}</h2>
                        <p>
                          {first.cefr} · {first.minutes} phút
                        </p>
                        {can('study.learn') && (
                          <a
                            className="action"
                            href={
                              '#/study/' +
                              first.lessonId +
                              '?mode=' +
                              first.defaultMode
                            }
                          >
                            ▷ Bắt đầu
                          </a>
                        )}
                      </div>
                    </div>
                  </section>
                  <section className="paper sand">
                    <h2>Cách luyện tập.</h2>
                    {first.availableModes.map(m =>
                      can('study.learn') ? (
                        <a
                          key={m}
                          className="slip"
                          href={'#/study/' + first.lessonId + '?mode=' + m}
                        >
                          <SkillArt kind={m === 'Quiz' ? 'Grammar' : 'Video'} />
                          {modes[m]} →
                        </a>
                      ) : (
                        <span key={m}>{modes[m]}</span>
                      )
                    )}
                  </section>
                </div>
                <h2>Khám phá.</h2>
              </>
            );
          }}
          render={l => (
            <Lesson
              key={l.lessonId}
              item={l}
            />
          )}
        />
      </div>
    </>
  );
}
