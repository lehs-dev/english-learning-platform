import { SearchIcon } from './SearchIcon.jsx';

export function SearchField({
  value,
  onChange,
  placeholder = 'Tìm kiếm…',
  ariaLabel = 'Tìm kiếm',
  disabled,
  maxLength,
}) {
  return (
    <div className="v61-search">
      <SearchIcon />
      <input
        type="search"
        aria-label={ariaLabel}
        placeholder={placeholder}
        value={value}
        disabled={disabled}
        maxLength={maxLength}
        onChange={event => onChange(event.target.value)}
      />
      {value && (
        <button
          type="button"
          aria-label="Xóa từ khóa"
          disabled={disabled}
          onClick={() => onChange('')}
        >
          ×
        </button>
      )}
    </div>
  );
}
