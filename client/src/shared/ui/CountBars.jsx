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
