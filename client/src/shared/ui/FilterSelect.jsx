import { selectOptions } from './formFields.js';

export function FilterSelect({ title, value, onChange, items }) {
  return (
    <label className="v61-filter">
      <span>{title}</span>
      <select
        aria-label={title}
        value={value}
        onChange={e => onChange(e.target.value)}
      >
        <option value="">Tất cả</option>
        {selectOptions(items).map(o => (
          <option
            key={o.value}
            value={o.value}
          >
            {o.title}
          </option>
        ))}
      </select>
    </label>
  );
}
