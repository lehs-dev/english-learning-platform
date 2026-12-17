import { createContext, useContext, type ReactNode } from 'react';
import { Brand } from '../../shared/ui/Brand';
import { SkillArt } from '../../shared/ui/SkillArt';
import { go } from '../../shared/navigation/useHashRoute';
import { useAccount } from '../../shared/api/session';
import { useQuery } from '../../shared/api/useQuery';

export const skills = {
  typing: [
    'Học qua gõ câu',
    'Typing',
    'sky',
    'Gõ câu',
    'Nghe và gõ lại từng câu.',
    'Luyện gõ',
  ],
  vocabulary: [
    'Từ vựng',
    'Vocabulary',
    'lilac',
    'Từ vựng',
    'Học từ mới, ôn đúng lúc.',
    'Thẻ từ',
  ],
  grammar: [
    'Ngữ pháp',
    'Grammar',
    'peach',
    'Ngữ pháp',
    'Học theo từng chủ điểm.',
    'Cấu trúc',
  ],
  dictionary: [
    'Từ điển',
    'Dictionary',
    'sand',
    'Từ điển',
    'Nghĩa, cách đọc và ví dụ.',
    'Anh ⇄ Việt',
  ],
  sounds: [
    'Phát âm',
    'Pronunciation',
    'aqua',
    'Phát âm',
    'Nghe và tự ghi âm.',
    'IPA',
  ],
  reading: [
    'Đọc & dịch',
    'Reading',
    'mint',
    'Đọc & dịch',
    'Dịch câu, đọc song ngữ.',
    'Song ngữ',
  ],
  videos: [
    'Video luyện tập',
    'Video',
    'pink',
    'Video',
    'Luyện nghe qua video.',
    'Nghe hiểu',
  ],
  paths: [
    'Lộ trình học tập',
    'Roadmap',
    'sky',
    'Lộ trình',
    'Học lần lượt từng chương.',
    'Theo cấp độ',
  ],
} as const;
export type Skill = keyof typeof skills;
const extras: Record<string, string[]> = {
  '': ['Trang chủ', 'Home', 'sand'],
  friends: ['Tiến độ & Bạn bè', 'Friends', 'coral'],
  lessons: ['Kho bài học', 'Teacher', 'mint'],
  schedule: ['Lịch học', 'Grammar', 'sand'],
  'khoa-hoc': ['Lớp học', 'Teacher', 'peach'],
  chat: ['Tin nhắn', 'Messages', 'aqua'],
  notifications: ['Thông báo', 'Bell', 'pink'],
  apply: ['Đăng ký dạy', 'Teacher', 'lilac'],
  profile: ['Cài đặt', 'Settings', 'sand'],
};
const menu: Record<string, readonly string[]> = { ...extras, ...skills };
const aliases: Record<string, string> = {
  verbs: 'dictionary',
  affixes: 'dictionary',
  review: 'vocabulary',
  decks: 'vocabulary',
  oxford: 'vocabulary',
  'giao-vien': 'khoa-hoc',
  enrolled: 'khoa-hoc',
  goals: 'profile',
  progress: 'friends',
  ranking: 'friends',
  xp: 'friends',
};
export function PageTitle({
  page,
  children,
  action,
}: {
  page: string;
  children?: ReactNode;
  action?: ReactNode;
}) {
  const [title, kind, tone] = menu[page];
  return (
    <section className={'paper ribbon ' + tone}>
      <div className="bar">
        <h1>
          <SkillArt kind={kind} />
          {title}.
        </h1>
        {action}
      </div>
      {children && <div className="tabs">{children}</div>}
    </section>
  );
}
function useSummary() {
  const day = useQuery('getDay', {}),
    xp = useQuery('getXp', {});
  return { day, xp };
}
const Summary = createContext<ReturnType<typeof useSummary> | null>(null);
export const useSummaryData = () => useContext(Summary);
export function Notebook({
  page,
  children,
  exit,
  unread,
}: {
  page: string;
  children: ReactNode;
  exit: ReactNode;
  unread: boolean;
}) {
  const { user, can } = useAccount();
  const active = aliases[page] ?? page;
  const summary = useSummary(),
    { day, xp } = summary;
  const links = [
    '',
    'typing',
    'vocabulary',
    'grammar',
    'dictionary',
    'sounds',
    'reading',
    'videos',
    ...(can('social.use') ? ['friends'] : []),
    'paths',
    'schedule',
    'lessons',
    'khoa-hoc',
    ...(can('social.use') ? ['chat'] : []),
    'notifications',
    ...(can('teacher.apply') ? ['apply'] : []),
    'profile',
  ];
  return (
    <Summary.Provider value={summary}>
      <div className="desk notebook">
        <aside className="paper rail">
          <a
            className="book-brand"
            href="#/"
            aria-label="EStudy"
          >
            <Brand />
          </a>
          <nav aria-label="Điều hướng chính">
            <select
              aria-label="Chuyển màn hình"
              value={links.includes(active) ? active : 'more'}
              onChange={e => go('/' + e.target.value)}
            >
              {!links.includes(active) && (
                <option
                  value="more"
                  disabled
                >
                  Điều hướng
                </option>
              )}
              {links.map(k => (
                <option
                  value={k}
                  key={k}
                >
                  {menu[k][0]}
                  {k === 'notifications' && unread ? ' •' : ''}
                </option>
              ))}
            </select>
            {links.map(k => (
              <a
                key={k}
                href={'#/' + k}
                className={menu[k][2]}
                aria-current={k === active ? 'page' : undefined}
              >
                <SkillArt kind={menu[k][1]} />
                {menu[k][0]}
                {k === 'notifications' && unread && (
                  <strong aria-label="Chưa đọc">●</strong>
                )}
              </a>
            ))}
          </nav>
          <div className="rail-foot">
            <a
              className="student"
              href="#/profile"
            >
              <span className="initial">
                {user?.avatarUrl ? (
                  <img
                    alt=""
                    src={user.avatarUrl}
                  />
                ) : (
                  user?.displayName.slice(0, 1)
                )}
              </span>
              <span>
                <b>{user?.displayName}</b>
                <small>{day.value?.plan?.startLevel ?? xp.value?.label}</small>
              </span>
              <SkillArt kind="Settings" />
            </a>
            <div className="split">
              <a href="#/schedule">
                <b>{day.value?.streakDays ?? '–'}</b> ngày liền
              </a>
              <a href="#/xp">
                <b>{xp.value?.totalXp ?? '–'}</b> XP
              </a>
            </div>
          </div>
          <div className="rail-exit">{exit}</div>
        </aside>
        <main>{children}</main>
      </div>
    </Summary.Provider>
  );
}
