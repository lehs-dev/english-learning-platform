import { formatDuration } from '../formatting/dateTime.js';

export function WeekActivity({ days }) {
  const max = Math.max(1, ...days.map(day => day.durationSeconds));
  return (
    <ol className="academic-week">
      {days.map(day => {
        const label = `${day.date.slice(8)}/${day.date.slice(5, 7)}`;
        const progress = day.durationSeconds
          ? formatDuration(day.durationSeconds)
          : day.sessions
            ? `${day.sessions} phiên`
            : '–';
        const title = `${label} · ${day.sessions} phiên · ${formatDuration(day.durationSeconds)}${day.checkedIn ? ' · Đã điểm danh' : ''}`;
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
