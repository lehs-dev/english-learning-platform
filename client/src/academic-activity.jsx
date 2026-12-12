import React from 'react';

export const moduleName = name =>
  ({
    Typing: 'Gõ câu',
    Vocabulary: 'Từ vựng',
    Grammar: 'Ngữ pháp',
    Pronunciation: 'Phát âm',
    Reading: 'Đọc & dịch',
    Video: 'Video',
    Course: 'Khóa học',
    Quiz: 'Quiz',
  })[name] || name;

export const dateTime = new Intl.DateTimeFormat('vi-VN', {
  timeZone: 'Asia/Ho_Chi_Minh',
  day: '2-digit',
  month: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
});

export function duration(seconds) {
  if (seconds < 60) return `${seconds} giây`;
  const minutes = Math.floor(seconds / 60);
  return minutes < 60
    ? `${minutes} phút`
    : `${Math.floor(minutes / 60)} giờ ${minutes % 60} phút`;
}

export function CountBars({ items, empty = 'Chưa có dữ liệu.' }) {
  if (items.length === 0) return <p className="muted">{empty}</p>;
  const total = items.reduce((sum, [, value]) => sum + value, 0);
  return (
    <ul className="academic-count-bars">
      {items.map(([label, value]) => (
        <li key={label}>
          <div>
            <span>{label}</span>
            <b>{value}</b>
          </div>
          <progress
            aria-label={label}
            value={value}
            max={total || 1}
          />
        </li>
      ))}
    </ul>
  );
}

export function WeekActivity({ days }) {
  const max = Math.max(1, ...days.map(day => day.durationSeconds));
  return (
    <ol className="academic-week">
      {days.map(day => {
        const label = `${day.date.slice(8)}/${day.date.slice(5, 7)}`;
        const progress = day.durationSeconds
          ? duration(day.durationSeconds)
          : day.sessions
            ? `${day.sessions} phiên`
            : '–';
        const title = `${label} · ${day.sessions} phiên · ${duration(day.durationSeconds)}${day.checkedIn ? ' · Đã điểm danh' : ''}`;
        return (
          <li
            key={day.date}
            title={title}
            aria-label={title}
          >
            <small>{progress}</small>
            <span
              className="academic-week-track"
              aria-hidden="true"
            >
              <i style={{ height: (day.durationSeconds / max) * 100 + '%' }} />
            </span>
            <time dateTime={day.date}>{label}</time>
          </li>
        );
      })}
    </ol>
  );
}
