export function Button({ children, primary = false, danger = false, ...p }) {
  return (
    <button
      type="button"
      className={
        'btn v6-button ' +
        (primary ? 'dark ' : '') +
        (danger ? 'v6-danger' : '')
      }
      {...p}
    >
      {children}
    </button>
  );
}
