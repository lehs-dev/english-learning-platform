import React from 'react';
import { Link } from './StudyControls.jsx';
import { SkillArt } from '../../shared/ui/SkillArt.jsx';

const paths = {
  Home: 'M3 11 12 3 21 11M5 10v11h5v-7h4v7h5V10',
  Teacher: 'M2 9 12 4 22 9 12 14 2 9Zm4 2v6q6 5 12 0v-6m4-2v7',
  Typing:
    'M4 6h16a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1Zm3 4h.01m3.3 0h.01m3.3 0h.01m3.3 0h.01M7 14h.01m3.3 0h7',
  Vocabulary:
    'M7 4h11a2 2 0 0 1 2 2v13H7a3 3 0 0 1 0-6h13M4 16V7a3 3 0 0 1 3-3m3 4h6m-6 2h4',
  Grammar: 'M5 3h10l4 4v14H5V3Zm9 0v5h5M8 12h8m-8 4h6',
  Pronunciation:
    'M9 6a3 3 0 0 1 6 0v5a3 3 0 0 1-6 0V6Zm-3 5a6 6 0 0 0 12 0m-6 6v4m-3 0h6',
  Reading:
    'M12 6C9 4 6 4 3 5v13c3-1 6-1 9 1 3-2 6-2 9-1V5c-3-1-6-1-9 1Zm0 0v13M6 9l3 1m-3 3 3 1m6-4 3-1m-3 5 3-1',
  Video:
    'M4 4h16a1 1 0 0 1 1 1v14a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1Zm6 4 6 4-6 4V8Z',
  Roadmap: 'M3 6l6-3 6 3 6-3v15l-6 3-6-3-6 3V6Zm6-3v15m6-12v15',
  Progress: 'M3 20h18M6 16v-4m6 4V9m6 7V5M5 7l5-3 4 1 4-3',
  Settings:
    'M10 3h4l.6 2.4 1.4.8 2.4-.7 2 3.5-1.8 1.7v1.6l1.8 1.7-2 3.5-2.4-.7-1.4.8-.6 2.4h-4l-.6-2.4-1.4-.8-2.4.7-2-3.5 1.8-1.7V10l-1.8-1.7 2-3.5 2.4.7 1.4-.8L10 3Z M12 8.7a2.8 2.8 0 1 0 0 5.6 2.8 2.8 0 0 0 0-5.6Z',
};

export const skillByRoute = {
  'go-cau': 'Typing',
  'tu-vung': 'Vocabulary',
  'ngu-phap': 'Grammar',
  'phat-am': 'Pronunciation',
  'luyen-dich-thuat': 'Reading',
  video: 'Video',
  'lo-trinh': 'Roadmap',
  'ban-be': 'Progress',
  'hoat-dong': 'Progress',
};

export function StudyGlyph({ kind }) {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.65"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d={paths[kind] || paths.Reading} />
    </svg>
  );
}

const labels = {
  Typing: 'Gõ câu',
  Grammar: 'Ngữ pháp',
  Reading: 'Đọc & dịch',
  Pronunciation: 'Phát âm',
  Video: 'Video',
  Roadmap: 'Lộ trình',
  Progress: 'Tiến độ',
};
export function StudyHero({ title, kind, sub, back, action }) {
  return (
    <header className={back ? 'study-hero is-lesson' : 'study-hero'}>
      <div className="study-hero-copy">
        {back ? (
          <a
            className="study-back"
            href={'#' + back}
          >
            ← {labels[kind] || 'Quay lại'}
          </a>
        ) : (
          <span className="study-eyebrow">
            <StudyGlyph kind={kind} />
            {kind === 'Progress' || kind === 'Settings'
              ? 'Góc học viên'
              : 'Góc tự học'}
          </span>
        )}
        <h1>{title}</h1>
        {sub && <p>{sub}</p>}
        {action && (
          <Link
            className="btn study-button study-primary study-hero-action"
            to={action.to}
          >
            {action.label} →
          </Link>
        )}
      </div>
      <SkillArt kind={kind} />
    </header>
  );
}

export function LessonPath({ lessons, done }) {
  const next = lessons.find(lesson => !done.includes(lesson.id));
  return (
    <ol className="study-lesson-path">
      {lessons.map((lesson, index) => {
        const complete = done.includes(lesson.id);
        const current = lesson === next;
        return (
          <li
            key={lesson.id}
            className={complete ? 'is-complete' : ''}
          >
            <a
              aria-current={current ? 'step' : undefined}
              className={'study-tile' + (current ? ' study-next' : '')}
              href={'#/' + lesson.id}
            >
              <span
                className="study-path-step"
                aria-hidden="true"
              >
                {complete ? '✓' : index + 1}
              </span>
              <div>
                <b>{lesson.title}</b>
                <small>
                  {lesson.itemCount} câu · {lesson.modes.length} chế độ
                </small>
              </div>
              {(complete || current) && (
                <span className="study-tag">
                  {complete ? 'Đã học' : 'Tiếp theo'}
                </span>
              )}
              <span
                className="study-arrow"
                aria-hidden="true"
              >
                →
              </span>
            </a>
          </li>
        );
      })}
    </ol>
  );
}
