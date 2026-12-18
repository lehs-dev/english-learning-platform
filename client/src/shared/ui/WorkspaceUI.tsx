import type { ReactNode } from 'react';
import { useAccount } from '../api/session';
import { go } from '../navigation/useHashRoute';
import { Brand } from './Brand';
import { SkillArt } from './SkillArt';

export function Avatar({ name, src }: { name: string; src?: string | null }) {
  const initials = name.trim().split(/\s+/);
  return (
    <span
      className="portrait"
      aria-hidden="true"
    >
      {initials.length === 1 ? name[0] : initials[0][0] + initials.at(-1)![0]}
      {src && (
        <img
          key={src}
          src={src}
          alt=""
          referrerPolicy="no-referrer"
          onError={e => {
            e.currentTarget.hidden = true;
          }}
        />
      )}
    </span>
  );
}

export const staffIcons: Record<string, [string, string]> = {
  '': ['Home', 'sky'],
  manage: ['Teacher', 'mint'],
  students: ['Friends', 'coral'],
  questions: ['Messages', 'lilac'],
  approvals: ['Grammar', 'peach'],
  accounts: ['Friends', 'sky'],
  teachers: ['Teacher', 'mint'],
  roles: ['Settings', 'lilac'],
  editor: ['Vocabulary', 'peach'],
  classroom: ['Briefcase', 'sand'],
  publish: ['Roadmap', 'sky'],
  imports: ['Dictionary', 'mint'],
  settings: ['Progress', 'aqua'],
  moderate: ['Health', 'coral'],
  audit: ['Reading', 'sand'],
  chat: ['Messages', 'aqua'],
  friends: ['Friends', 'pink'],
  notifications: ['Bell', 'coral'],
};
export function Rail({
  active,
  links,
  subtitle,
  children,
  exit,
  unread,
  role,
}: {
  active: string;
  links: Record<string, readonly string[]>;
  subtitle?: string;
  children?: ReactNode;
  exit: ReactNode;
  unread: boolean;
  role?: string;
}) {
  const { user } = useAccount();
  const found = Object.hasOwn(links, active);
  return (
    <aside className="paper rail">
      <a
        className="book-brand"
        href="#/"
        aria-label="EStudy"
      >
        <Brand />
      </a>
      {role && <span className="rail-role">{role}</span>}
      <nav aria-label="Điều hướng chính">
        <select
          aria-label="Chuyển màn hình"
          value={found ? active : 'more'}
          onChange={e => go('/' + e.target.value)}
        >
          {!found && (
            <option
              value="more"
              disabled
            >
              {active === 'profile' ? 'Cài đặt' : 'Điều hướng'}
            </option>
          )}
          {Object.entries(links).map(([k, [name]]) => (
            <option
              value={k}
              key={k}
            >
              {name}
              {k === 'notifications' && unread ? ' •' : ''}
            </option>
          ))}
        </select>
        {Object.entries(links).map(([k, [name, art, color]]) => (
          <a
            key={k}
            href={'#/' + k}
            className={color}
            aria-current={active === k ? 'page' : undefined}
          >
            <SkillArt kind={art} />
            {name}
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
          aria-label="Cài đặt"
          title="Cài đặt"
          aria-current={active === 'profile' ? 'page' : undefined}
        >
          <Avatar
            name={user?.displayName ?? ''}
            src={user?.avatarUrl}
          />
          <span>
            <b>{user?.displayName}</b>
            <small>{subtitle}</small>
          </span>
          <SkillArt kind="Settings" />
        </a>
        {children}
      </div>
      <div className="rail-exit">{exit}</div>
    </aside>
  );
}
export function Heading({
  title,
  icon,
  tone = 'sky',
  action,
  children,
}: {
  title: string;
  icon: string;
  tone?: string;
  action?: ReactNode;
  children?: ReactNode;
}) {
  return (
    <header className={'paper ribbon ' + tone}>
      <div className="bar">
        <h1>
          <SkillArt kind={icon} />
          {title}
        </h1>
        {action}
      </div>
      {children && <div className="tabs">{children}</div>}
    </header>
  );
}
export function Metric({
  icon,
  label,
  value,
  tone,
  href,
}: {
  icon: string;
  label: string;
  value: number;
  tone: string;
  href?: string;
}) {
  const body = (
    <>
      <div>
        <small>{label}</small>
        <strong>{value.toLocaleString('vi')}</strong>
      </div>
      <SkillArt kind={icon} />
    </>
  );
  const className = 'paper metric ' + tone;
  return href ? (
    <a
      className={className}
      href={href}
    >
      {body}
    </a>
  ) : (
    <div className={className}>{body}</div>
  );
}
export function Blank({
  icon,
  children,
}: {
  icon: string;
  children: ReactNode;
}) {
  return (
    <div className="calm-empty">
      <SkillArt kind={icon} />
      <p>{children}</p>
    </div>
  );
}
