import { useEffect, useState } from 'react';
import { Brand } from '../../shared/ui/Brand.jsx';
import { contentDefault } from '../self-study/data/authoredCatalog.js';
import { skillByRoute, StudyGlyph } from '../self-study/StudyUI.jsx';
import { isVocabularyFocus } from '../self-study/vocabulary/vocabularyRoutes.js';
import { isCoursePage } from './LearnerPage.jsx';

const nav = [
  { id: '', name: 'Trang chủ', icon: '🏠', color: 'yellow' },
  ...contentDefault.modules.filter(
    module =>
      !module.hidden && module.id !== 'tu-dien' && module.id !== 'giao-vien'
  ),
  { id: 'hoat-dong', name: 'Tiến độ & xếp hạng', icon: '🏆', color: 'peach' },
  { id: 'giao-vien', name: 'Học cùng giáo viên', icon: '👩🏻‍🏫', color: 'pink' },
];

export function LearnerLayout({
  route,
  parts,
  data,
  error,
  logout,
  onTour,
  page,
  children,
}) {
  const base = parts[0] || '';
  const activePage = isCoursePage(base) ? 'giao-vien' : base;
  const [menu, setMenu] = useState(false);
  const [gear, setGear] = useState(false);
  useEffect(() => {
    setMenu(false);
    setGear(false);
  }, [route]);
  return (
    <div
      className={isVocabularyFocus(parts) ? 'app vocabulary-focus' : 'app'}
      onKeyDown={event => {
        if (event.key === 'Escape') {
          setMenu(false);
          setGear(false);
        }
      }}
    >
      {menu && (
        <button
          type="button"
          className="academic-menu-shade"
          aria-label="Đóng điều hướng"
          onClick={() => setMenu(false)}
        />
      )}
      <aside className={menu ? 'sidebar open' : 'sidebar'}>
        <a
          href="#/"
          className="brand"
        >
          <Brand />
        </a>
        <nav data-tour="learner-nav">
          {nav.map(item => (
            <a
              data-tour={
                item.id === 'giao-vien' ? 'learner-teacher-courses' : undefined
              }
              key={item.id}
              href={'#/' + item.id}
              aria-current={item.id === activePage ? 'page' : undefined}
              className={'nav ' + (item.id === activePage ? 'active' : '')}
            >
              <span
                className={'nav-icon ' + item.color}
                aria-hidden="true"
              >
                {skillByRoute[item.id] ? (
                  <StudyGlyph kind={skillByRoute[item.id]} />
                ) : (
                  item.icon
                )}
              </span>
              {item.name}
            </a>
          ))}
        </nav>
        <div className="profile">
          <div className="profile-top">
            <span className="avatar">
              {data.avatarRevision ? (
                <img
                  className="academic-avatar"
                  src={'/api/v1/demo/profile/avatar?v=' + data.avatarRevision}
                  alt=""
                />
              ) : (
                '🌱'
              )}
            </span>
            <div>
              <b>{data.name}</b>
              <small>Trình độ {data.level} · Học viên</small>
            </div>
            <button
              type="button"
              className="profile-gear"
              data-tour="learner-settings"
              aria-label="Mở cài đặt"
              aria-expanded={gear}
              aria-controls={gear ? 'profile-menu' : undefined}
              onClick={() => setGear(!gear)}
            >
              ⚙
            </button>
          </div>
          {gear && (
            <div
              id="profile-menu"
              className="profile-menu"
            >
              <a href="#/cai-dat">⚙ Cài đặt & hồ sơ</a>
              <a href="#/hoat-dong">📅 Lịch hoạt động</a>
              <button
                onClick={() => {
                  setGear(false);
                  onTour();
                }}
              >
                ✦ Hướng dẫn giao diện
              </button>
              <button onClick={logout}>↪ Đăng xuất</button>
            </div>
          )}
          <div className="profile-stats">
            <span>
              🔥 {data.streak}
              <small>Ngày liên tiếp</small>
            </span>
            <span>
              ⭐ {data.xp}
              <small>Tổng XP</small>
            </span>
          </div>
        </div>
      </aside>
      <main>
        <div className="mobile-head">
          <button
            data-tour="learner-mobile"
            aria-label="Mở điều hướng"
            aria-expanded={menu}
            onClick={() => setMenu(!menu)}
          >
            ☰
          </button>
          <Brand />
        </div>
        {error && (
          <p
            role="alert"
            className="academic-error"
          >
            {error}
          </p>
        )}

        {page}
        <footer>
          {contentDefault.site.footer} ·{' '}
          <a href="#/phap-ly">Thông tin bản demo</a>
        </footer>
      </main>
      {children}
    </div>
  );
}
