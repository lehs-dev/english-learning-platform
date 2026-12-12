export function Metrics({ items }) {
  return (
    <div className="ws-metrics v6-metrics">
      {items.map(([title, value, click]) => (
        <button
          className="ws-metric"
          key={title}
          type="button"
          disabled={!click}
          onClick={click}
        >
          <small>{title}</small>
          <strong>{value}</strong>
          {click && <span>Xem chi tiết →</span>}
        </button>
      ))}
    </div>
  );
}
