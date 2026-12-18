import { nextTask, taskLink } from './Plan';
import { VocabularyPath } from './VocabularyPath';
import { PageTitle, useSummaryData } from './Notebook';
import { PlanProgress } from './Today';
import { useState } from 'react';
import { List, Search, Remote, Status, fields } from '../../shared/ui/Remote';
import { useAccount } from '../../shared/api/session';
import { useQuery, useCommand } from '../../shared/api/useQuery';
import type { Schema } from '../../shared/api/v2';
import { SkillArt } from '../../shared/ui/SkillArt';
import { modules, artFor, subjectArt } from './lessonLabels';
export { modules };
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
export function Lesson({ item: l }: { item: Schema['LessonCard'] }) {
  const { can } = useAccount();
  return (
    <article className="slip lesson-link">
      <SkillArt
        kind={
          l.module === 'Video' ? subjectArt(l.title, 'Video') : artFor(l.module)
        }
      />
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
function Path({ pathId, initial }: { pathId: string; initial: string | null }) {
  const [group, choose] = useState(initial);
  const { can } = useAccount();
  const { day } = useSummaryData()!;
  const plan = day.value?.plan;

  const path = useQuery('getPath', { path: { pathId } });
  return (
    <Remote data={path}>
      {p => {
        if (p.vocabulary)
          return (
            <VocabularyPath
              key={pathId}
              path={p}
            />
          );
        const next =
          plan?.pathId === pathId && can('study.learn')
            ? nextTask(day.value?.tasks)
            : undefined;
        const current =
          next &&
          p.groups.find(g =>
            g.items.some(i => i.lesson.lessonId === next.lessonId)
          );
        const chapter =
          p.groups.find(g => g.groupId === group) ?? current ?? p.groups[0];
        return (
          <div className="book-columns">
            <div className="stack">
              <section className="paper mint">
                <div className="bar">
                  <h1>{p.title}</h1>
                  {p.kind === 'Guided' || p.kind === 'Topic' ? (
                    <a
                      href="#/typing"
                      className="action"
                    >
                      ← Gõ câu
                    </a>
                  ) : p.kind === 'Core' || p.kind === 'Grammar' ? (
                    <a
                      href="#/grammar"
                      className="action"
                    >
                      ← Ngữ pháp
                    </a>
                  ) : (
                    <a
                      className="action"
                      href="#/goals"
                    >
                      Đổi mục tiêu
                    </a>
                  )}
                </div>
                {plan?.pathId === pathId && (
                  <>
                    <PlanProgress plan={plan} />
                    {next && (
                      <a
                        className="action primary"
                        href={taskLink(
                          next,
                          current?.items.find(
                            i => i.lesson.lessonId === next.lessonId
                          )?.lesson
                        )}
                      >
                        Tiếp theo · {next.title} →
                      </a>
                    )}
                    <a href="#/schedule">
                      {plan.dailyMinutes} phút mỗi ngày · Xem lịch →
                    </a>
                  </>
                )}
                {p.groups.length > 1 && (
                  <select
                    aria-label="Chọn chương"
                    className="chapter-select"
                    value={chapter.groupId}
                    onChange={e => choose(e.target.value)}
                  >
                    {p.groups.map(g => (
                      <option
                        value={g.groupId}
                        key={g.groupId}
                      >
                        {g.title}
                      </option>
                    ))}
                  </select>
                )}
                <p>
                  Phiên bản {p.versionNo} · {p.lessonCount} bài
                </p>
              </section>
              {chapter ? (
                <section className="paper taped">
                  <small>
                    Chương {chapter.sortNo}/{p.groups.length}
                  </small>
                  <h1>{chapter.title}</h1>
                  <div className="lesson-pair">
                    {chapter.items.map(x => (
                      <Lesson
                        key={x.sortNo}
                        item={x.lesson}
                      />
                    ))}
                  </div>
                </section>
              ) : (
                <p>Chưa có chương nào.</p>
              )}
            </div>
            <section className="paper sand path-index">
              <h2>
                <SkillArt kind="Grammar" />
                Mục lục.
              </h2>
              <div className="chapters">
                {p.groups.map(g => (
                  <button
                    key={g.groupId}
                    aria-pressed={g === chapter}
                    onClick={() => choose(g.groupId)}
                  >
                    <small>
                      Chương {g.sortNo} · {g.items.length} bài
                    </small>
                    {g.title}
                  </button>
                ))}
              </div>
            </section>
          </div>
        );
      }}
    </Remote>
  );
}
export function Library({
  page,
  id,
  params,
}: {
  page: string;
  id?: string;
  params: URLSearchParams;
}) {
  const { day } = useSummaryData()!;
  const plan = day.value?.plan;
  const preset = Object.keys(modules).find(
    k => k === params.get('module') && k !== 'Class'
  ) as Schema['Module'] | undefined;
  const [q, find] = useState(''),
    [cefr, set] = useState<Schema['Level']>(),
    [module, choose] = useState(preset),
    [topicId, topic] = useState(params.get('topic') ?? '');
  const roadmap = page === 'paths';
  const detail = roadmap && !params.has('all');
  const topics = useQuery(
    'listTopics',
    detail || page === 'progress' ? null : { query: { module, limit: 100 } }
  );
  const query = {
    q: q || undefined,
    cefr,
    module,
    topicId: topicId || undefined,
  };
  if (detail && (id || plan || day.loading || day.error))
    return (
      <>
        {!id && (
          <PageTitle
            page="paths"
            action={
              <a
                className="action"
                href="#/paths?all"
              >
                Đổi lộ trình
              </a>
            }
          >
            <a href="#/schedule">Bài học mỗi ngày</a>
            <a href="#/progress">Lịch sử</a>
            <a href="#/paths">Lộ trình của tôi</a>
          </PageTitle>
        )}
        {id ? (
          <Path
            pathId={id}
            initial={params.get('group')}
          />
        ) : (
          <Remote data={day}>
            {d =>
              d.plan && (
                <Path
                  pathId={d.plan.pathId}
                  initial={params.get('group')}
                />
              )
            }
          </Remote>
        )}
      </>
    );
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
  const data = useQuery(
    import.meta.env.MODE === 'mock' ? 'getPreferences' : 'getStudySettings',
    u?.nextStep === 'Learn' ? {} : null
  );
  if (!u) return null;
  return (
    <>
      <PageTitle page="profile">
        <span>Hồ sơ</span>
        {u.nextStep === 'Learn' && (
          <>
            <a href="#/goals">Trình độ & mục tiêu</a>
            {u.permissions.includes('social.use') && (
              <a href="#/friends">Bạn bè</a>
            )}
            <a href="#/xp">Điểm XP</a>
            {u.permissions.includes('teacher.apply') && (
              <a href="#/apply">Đăng ký dạy</a>
            )}
          </>
        )}
      </PageTitle>
      <div className={u.nextStep === 'Learn' ? 'split' : 'stack'}>
        <div className="stack">
          <section className="paper pink taped">
            <h2>
              <SkillArt kind="Settings" />
              Hồ sơ.
            </h2>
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
          </section>
          {u.nextStep === 'Learn' &&
            u.permissions.includes('teacher.apply') && (
              <section className="paper lilac">
                <h2>
                  <SkillArt kind="Teacher" />
                  Đăng ký dạy.
                </h2>
                <p>
                  Gửi hồ sơ giảng viên và theo dõi kết quả xét duyệt. Sau khi
                  được duyệt, tài khoản sẽ chuyển sang vai trò giảng viên.
                </p>
                <a
                  className="action"
                  href="#/apply"
                >
                  Mở hồ sơ giảng viên →
                </a>
              </section>
            )}
        </div>
        <Remote data={data}>
          {({ preferences: p }) =>
            p && (
              <form
                onSubmit={e => {
                  const get = fields(e);
                  job.run(
                    import.meta.env.MODE === 'mock'
                      ? 'patchPreferences'
                      : 'saveStudySettings',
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
                <section className="paper graph peach">
                  <div className="bar">
                    <h2>
                      <SkillArt kind="Roadmap" />
                      Mục tiêu.
                    </h2>
                    <a
                      className="action"
                      href="#/goals"
                    >
                      Chỉnh sửa
                    </a>
                  </div>
                  <div className="slip">
                    {p.targetLevel
                      ? (p.currentLevel ?? 'Bắt đầu từ đầu') +
                        ' → ' +
                        p.targetLevel +
                        ' · ' +
                        p.minutesPerDay +
                        ' phút mỗi ngày'
                      : 'Tự học tự do'}
                  </div>
                </section>
                <section className="paper sky">
                  <h2>
                    <SkillArt kind="Pronunciation" />
                    Giọng tiếng Anh.
                  </h2>
                  <label>
                    Giọng đọc
                    <select
                      name="accent"
                      defaultValue={p.accent}
                    >
                      <option value="US">Anh – Mỹ</option>
                      <option value="UK">Anh – Anh</option>
                    </select>
                  </label>
                </section>
                <section className="paper mint graph">
                  <h2>Quyền riêng tư.</h2>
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
                  <button
                    className="primary"
                    disabled={job.busy}
                  >
                    Lưu cài đặt
                  </button>
                </section>
              </form>
            )
          }
        </Remote>
      </div>
      <Status job={job} />
    </>
  );
}
