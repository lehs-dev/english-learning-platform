import { useState } from 'react';
import { List, Search, Remote, Status, fields } from '../../shared/ui/Remote';
import { useAccount } from '../../shared/api/session';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import type { Schema } from '../../shared/api/v2';
import { SkillArt } from '../../shared/ui/SkillArt';
export const modules = {
  Typing: 'Gõ câu',
  Vocab: 'Từ vựng',
  Grammar: 'Ngữ pháp',
  Pronounce: 'Phát âm',
  Sentence: 'Dịch câu',
  Passage: 'Đọc và dịch',
  News: 'Báo song ngữ',
  Video: 'Video',
  Class: 'Lớp học',
};
export const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'] as const;
export const modes = {
  Typing: 'Gõ câu',
  Dictation: 'Nghe chép',
  Shadowing: 'Nói nhại',
  Flashcards: 'Thẻ từ',
  Deep: 'Học sâu',
  Standard: 'Tiêu chuẩn',
  Quiz: 'Trắc nghiệm',
  ListenSpeak: 'Nghe và nói',
  ViEn: 'Việt → Anh',
  EnVi: 'Anh → Việt',
  Read: 'Đọc',
};
function Lesson({ item: l }: { item: Schema['LessonCard'] }) {
  const { can } = useAccount();
  return (
    <article className="bar">
      <SkillArt kind={l.module} />
      <div>
        <small>
          {modules[l.module]} · {l.cefr} · {l.minutes} phút
        </small>
        <h2>{l.title}</h2>
      </div>
      {can('study.learn') && (
        <div className="bar">
          {l.availableModes.includes('Quiz') && (
            <a
              className="action"
              href={'#/study/' + l.lessonId + '?mode=Quiz&intent=Test'}
            >
              Kiểm tra
            </a>
          )}
          {l.availableModes.map(m => (
            <a
              className="action"
              key={m}
              href={'#/study/' + l.lessonId + '?mode=' + m}
            >
              {modes[m]}
            </a>
          ))}
        </div>
      )}
    </article>
  );
}
function Path({ pathId }: { pathId: string }) {
  const path = useQuery('getPath', { path: { pathId } });
  const [level, set] = useState<Schema['Level']>();
  return (
    <Remote data={path}>
      {p => (
        <>
          <h1>{p.title}</h1>
          <p>
            Phiên bản {p.versionNo} · {p.lessonCount} bài
          </p>
          {p.vocabulary && (
            <>
              <h2>
                {p.vocabulary.completedWordCount}/{p.vocabulary.wordCount} từ
              </h2>
              <div className="bar">
                <button onClick={() => set(undefined)}>Tất cả</button>
                {p.vocabulary.levels.map(s => (
                  <button
                    key={s.level}
                    aria-pressed={level === s.level}
                    onClick={() => set(s.level)}
                  >
                    {s.level} · {s.completedWordCount}/{s.wordCount}
                  </button>
                ))}
              </div>
              <List
                id="getVocabularyProgress"
                input={{ path: { pathId }, query: { level } }}
                render={w => (
                  <a
                    key={w.level + w.word.wordId}
                    href={'#/dictionary/' + w.word.wordId}
                  >
                    {w.completed ? '✓ ' : ''}
                    {w.word.headword} · {w.level} · {w.word.shortMeaningVi}
                  </a>
                )}
              />
            </>
          )}
          {p.groups.map(g => (
            <div key={g.groupId}>
              <h2>{g.title}</h2>
              {g.items.map(x => (
                <Lesson
                  key={x.sortNo}
                  item={x.lesson}
                />
              ))}
            </div>
          ))}
        </>
      )}
    </Remote>
  );
}
export function Library({ page, id }: { page: string; id?: string }) {
  const [q, find] = useState(''),
    [cefr, set] = useState<Schema['Level']>(),
    [module, choose] = useState<Schema['Module']>(),
    [topicId, topic] = useState('');
  const topics = useQuery('listTopics', { query: { module, limit: 100 } });
  const query = { q, cefr, module, topicId: topicId || undefined };
  return (
    <section className="sheet">
      <div className="bar">
        <a href="#/lessons">Kho bài</a>
        <a href="#/paths">Lộ trình</a>
        <a href="#/oxford">Oxford 3000 / 5000</a>
        <a href="#/progress">Lịch sử</a>
      </div>
      {page === 'progress' ? (
        <List
          id="listLessonProgress"
          input={{}}
          render={p => (
            <article key={p.lessonId}>
              <h2>
                Bài {p.lessonId} {p.firstCompletedAt ? '· Đã xong' : ''}
              </h2>
              {p.lastAttemptId && (
                <a href={'#/attempt/' + p.lastAttemptId}>Xem lượt gần nhất</a>
              )}
            </article>
          )}
        />
      ) : id ? (
        <Path pathId={id} />
      ) : (
        <>
          <h1>
            {page === 'lessons'
              ? 'Tự học'
              : page === 'oxford'
                ? 'Bộ từ Oxford'
                : 'Lộ trình học'}
          </h1>
          <Search
            onSearch={find}
            label="Tìm theo tên"
          />
          <div className="bar">
            <select
              value={module ?? ''}
              aria-label="Kỹ năng"
              onChange={e => {
                choose((e.target.value as Schema['Module']) || undefined);
                topic('');
              }}
            >
              <option value="">Mọi kỹ năng</option>
              {Object.entries(modules)
                .filter(([k]) => k !== 'Class')
                .map(([k, v]) => (
                  <option
                    key={k}
                    value={k}
                  >
                    {v}
                  </option>
                ))}
            </select>
            <select
              value={cefr ?? ''}
              aria-label="Trình độ"
              onChange={e =>
                set((e.target.value as Schema['Level']) || undefined)
              }
            >
              <option value="">Mọi trình độ</option>
              {levels.map(l => (
                <option key={l}>{l}</option>
              ))}
            </select>
            <Remote data={topics}>
              {t => (
                <select
                  aria-label="Chủ đề"
                  value={topicId}
                  onChange={e => topic(e.target.value)}
                >
                  <option value="">Mọi chủ đề</option>
                  {t.items.map(t => (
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
          </div>
          {page === 'lessons' ? (
            <List
              id="listLessons"
              input={{ query }}
              render={l => (
                <Lesson
                  key={l.lessonId}
                  item={l}
                />
              )}
            />
          ) : (
            <List
              id="listPaths"
              input={{
                query: {
                  ...query,
                  kind: page === 'oxford' ? 'Vocabulary' : undefined,
                },
              }}
              render={p => (
                <a
                  href={'#/paths/' + p.pathId}
                  key={p.pathId}
                >
                  {p.title} · {p.minLevel}–{p.maxLevel} · {p.lessonCount} bài{' '}
                  {p.vocabulary && ' · ' + p.vocabulary.wordCount + ' từ'}
                </a>
              )}
            />
          )}
        </>
      )}
    </section>
  );
}
export function Ranking() {
  const [period, set] = useState<Schema['Period']>('Week');
  return (
    <section className="sheet">
      <h1>Bảng xếp hạng</h1>
      <div className="bar">
        <button
          aria-pressed={period === 'Week'}
          onClick={() => set('Week')}
        >
          Tuần
        </button>
        <button
          aria-pressed={period === 'Month'}
          onClick={() => set('Month')}
        >
          Tháng
        </button>
      </div>
      <List
        id="getLeaderboard"
        input={{ query: { period } }}
        render={r => (
          <div
            className="bar"
            key={r.rank + r.displayName}
          >
            <strong>
              #{r.rank} · {r.displayName} {r.isMe && '(bạn)'}
            </strong>{' '}
            Cấp {r.levelNo} · {r.periodXp} XP
          </div>
        )}
      />
    </section>
  );
}
export function Profile() {
  const { user: u, refresh } = useAccount(),
    job = useCommand();
  const data = useQuery('getPreferences', u?.nextStep === 'Learn' ? {} : null);
  if (!u) return null;
  return (
    <section className="sheet">
      <h1>Hồ sơ</h1>
      <p>
        @{u.handle} · {u.publicCode}
      </p>
      <form
        onSubmit={e => {
          const get = fields(e);
          job.run(
            'patchProfile',
            {
              body: {
                displayName: get('name'),
                avatarUrl: get('avatar') || null,
                expectedStamp: u.stamp,
              },
            },
            refresh
          );
        }}
      >
        <label>
          Tên hiển thị
          <input
            required
            name="name"
            defaultValue={u.displayName}
          />
        </label>
        <label>
          Đường dẫn ảnh đại diện
          <input
            type="url"
            name="avatar"
            defaultValue={u.avatarUrl ?? ''}
          />
        </label>
        <button disabled={job.busy}>Cập nhật hồ sơ</button>
      </form>
      <Remote data={data}>
        {({ preferences: p }) =>
          p && (
            <form
              onSubmit={e => {
                const get = fields(e);
                job.run(
                  'patchPreferences',
                  {
                    body: {
                      accent: get('accent') as Schema['Accent'],
                      inRanking: !!get('rank'),
                      allowFriendRequests: !!get('friends'),
                      expectedStamp: p.stamp,
                    },
                  },
                  () => {
                    data.reload();
                    job.notify('Đã lưu cài đặt.');
                  }
                );
              }}
            >
              <h2>Cài đặt</h2>
              <label>
                Giọng đọc
                <select
                  name="accent"
                  defaultValue={p.accent}
                >
                  <option>US</option>
                  <option>UK</option>
                </select>
              </label>
              <label className="option">
                <input
                  type="checkbox"
                  name="rank"
                  defaultChecked={p.inRanking}
                />
                Hiện trên bảng xếp hạng
              </label>
              <label className="option">
                <input
                  type="checkbox"
                  name="friends"
                  defaultChecked={p.allowFriendRequests}
                />
                Nhận lời mời kết bạn
              </label>
              <button disabled={job.busy}>Lưu cài đặt</button>
            </form>
          )
        }
      </Remote>
      <Status job={job} />
    </section>
  );
}
