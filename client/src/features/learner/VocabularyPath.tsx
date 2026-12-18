import { useState } from 'react';
import { useCollection } from '../../shared/api/useCollection';
import { useAccount } from '../../shared/api/session';
import type { Schema, Result } from '../../shared/api/v2';
import { List, Remote } from '../../shared/ui/Remote';
import { SkillArt } from '../../shared/ui/SkillArt';
import { SaveWord } from '../self-study/SaveWord';
import { subjectArt } from './lessonLabels';

type Path = Result<'getPath'>;

function Topics({
  pathId,
  level,
  topicId,
  select,
}: {
  pathId: string;
  level: Schema['Level'];
  topicId?: string;
  select: (id?: string) => void;
}) {
  const topics = useCollection('listTopics', { query: { module: 'Vocab' } });
  const entries = useCollection('getVocabularyProgress', {
    path: { pathId },
    query: { level },
  });
  return (
    <Remote data={topics}>
      {names => (
        <Remote data={entries}>
          {rows => {
            const counts = new Map<string, { total: number; done: number }>();
            for (const w of rows)
              for (const id of new Set(w.topicIds)) {
                const c = counts.get(id) ?? { total: 0, done: 0 };
                c.total++;
                if (w.completed) c.done++;
                counts.set(id, c);
              }
            return (
              <section className="paper sand taped">
                <div className="bar">
                  <h2>
                    <SkillArt kind="Vocabulary" />
                    Chủ đề {level} <small>· {counts.size} chủ đề</small>
                  </h2>
                  <button
                    aria-pressed={!topicId}
                    onClick={() => select()}
                  >
                    Tất cả
                  </button>
                </div>
                <div className="topic-grid">
                  {[...counts].map(([id, c]) => {
                    const title =
                      names.find(t => t.topicId === id)?.title ??
                      'Chủ đề ' + id;
                    return (
                      <button
                        className="slip topic-choice"
                        key={id}
                        aria-pressed={id === topicId}
                        onClick={() => select(id)}
                      >
                        <SkillArt kind={subjectArt(title, 'Vocabulary')} />
                        <span>
                          {title}
                          <small>
                            {c.done}/{c.total} từ
                          </small>
                        </span>
                      </button>
                    );
                  })}
                </div>
              </section>
            );
          }}
        </Remote>
      )}
    </Remote>
  );
}

export function VocabularyPath({ path: p }: { path: Path }) {
  const { can } = useAccount();
  const [level, choose] = useState<Schema['Level']>(),
    [topicId, select] = useState<string>(),
    [saving, save] = useState<string>();
  const stats = p.vocabulary!;
  const lessons = new Map(
    p.groups.flatMap(g =>
      g.items.map(x => [x.lesson.lessonId, x.lesson] as const)
    )
  );
  function setLevel(l?: Schema['Level']) {
    choose(l);
    select(undefined);
    save(undefined);
  }
  return (
    <>
      <section className="paper lilac release-summary">
        <div className="bar">
          <h1>
            <SkillArt kind={subjectArt(p.title, 'Vocabulary')} />
            {p.title}
          </h1>
          <a
            href="#/vocabulary"
            className="action"
          >
            ← Bộ từ vựng
          </a>
        </div>
        <div className="bar">
          <strong>
            Đã học {stats.completedWordCount}/{stats.wordCount} từ
          </strong>
          <small>
            Phiên bản {p.versionNo} · {p.lessonCount} bài
          </small>
        </div>
        <progress
          aria-label="Tiến độ bộ từ"
          max={stats.wordCount || 1}
          value={stats.completedWordCount}
        />
        <div className="tabs">
          <button
            aria-pressed={!level}
            onClick={() => setLevel()}
          >
            Tất cả
          </button>
          {[...stats.levels]
            .sort((a, b) => a.level.localeCompare(b.level))
            .map(x => (
              <button
                key={x.level}
                aria-pressed={x.level === level}
                onClick={() => setLevel(x.level)}
              >
                {x.level} · {x.completedWordCount}/{x.wordCount}
              </button>
            ))}
        </div>
      </section>
      {level && (
        <Topics
          pathId={p.pathId}
          level={level}
          topicId={topicId}
          select={select}
        />
      )}
      <section className="paper word-progress">
        <div className="bar">
          <h2>Danh sách từ.</h2>
          <a href="#/decks">Bộ từ của tôi →</a>
        </div>
        <List
          id="getVocabularyProgress"
          input={{ path: { pathId: p.pathId }, query: { level, topicId } }}
          empty="Chưa có từ ở mục này."
          render={w => {
            const key = w.level + ':' + w.word.wordId;
            return (
              <article
                className="slip"
                key={key}
              >
                <div className="bar">
                  <a href={'#/dictionary/' + w.word.wordId}>
                    {w.completed ? '✓ ' : ''}
                    <strong>
                      {w.word.headword} · {w.level}
                    </strong>
                    <small>
                      {w.word.ipaUs ?? w.word.ipaUk} {w.word.shortMeaningVi}
                    </small>
                  </a>
                  {can('study.learn') && (
                    <div className="bar">
                      {w.lessonIds.map(id => {
                        const l = lessons.get(id);
                        return (
                          l && (
                            <a
                              className="action"
                              key={id}
                              title={l.title}
                              href={'#/study/' + id + '?mode=' + l.defaultMode}
                            >
                              {w.lessonIds.length > 1
                                ? l.title
                                : w.completed
                                  ? 'Ôn lại'
                                  : 'Học'}{' '}
                              →
                            </a>
                          )
                        );
                      })}
                      <button
                        aria-expanded={saving === key}
                        onClick={() => save(saving === key ? undefined : key)}
                      >
                        ＋ Lưu
                      </button>
                    </div>
                  )}
                </div>
                {saving === key && <SaveWord wordId={w.word.wordId} />}
              </article>
            );
          }}
        />
      </section>
    </>
  );
}
