import { createContext, useContext, type ReactNode } from 'react';
import { SkillArt } from '../../shared/ui/SkillArt';
import { Rail } from '../../shared/ui/WorkspaceUI';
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
  knowledge: ['Kiến thức của tôi', 'Progress', 'sky'],
  schedule: ['Lịch học', 'Grammar', 'sand'],
  'khoa-hoc': ['Học với giáo viên', 'Teacher', 'peach'],
  chat: ['Tin nhắn', 'Messages', 'aqua'],
  notifications: ['Thông báo', 'Bell', 'pink'],
  profile: ['Cài đặt', 'Settings', 'sand'],
};
const menu: Record<string, readonly string[]> = { ...extras, ...skills };
const aliases: Record<string, string> = {
  apply: 'profile',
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
  const { can } = useAccount();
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
    ...(import.meta.env.MODE === 'mock' ? [] : ['knowledge']),
    'schedule',
    'lessons',
    'khoa-hoc',
    ...(can('social.use') ? ['chat'] : []),
    'notifications',
  ];
  return (
    <Summary.Provider value={summary}>
      <div className="desk notebook">
        <Rail
          active={active}
          links={Object.fromEntries(links.map(k => [k, menu[k]]))}
          exit={exit}
          unread={unread}
          subtitle={day.value?.plan?.startLevel ?? xp.value?.label}
        >
          <div className="split">
            <a href="#/schedule">
              <b>{day.value?.streakDays ?? '–'}</b> ngày liền
            </a>
            <a href="#/xp">
              <b>{xp.value?.totalXp ?? '–'}</b> XP
            </a>
          </div>
        </Rail>
        <main>{children}</main>
      </div>
    </Summary.Provider>
  );
}
