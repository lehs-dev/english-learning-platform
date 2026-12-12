export function StudyMaterialTextField({
  label,
  value,
  onChange,
  maxLength,
  required,
  multiline = false,
  readOnly = false,
}) {
  const props = {
    value: value ?? '',
    onChange: event => onChange(event.target.value),
    maxLength,
    required,
    readOnly,
  };
  return (
    <label>
      {label}
      {multiline ? (
        <textarea
          {...props}
          rows={3}
        />
      ) : (
        <input
          {...props}
          type="text"
        />
      )}
    </label>
  );
}

export function StudyMaterialSelectField({
  label,
  value,
  onChange,
  choices,
  blank = 'Chọn…',
  disabled = false,
}) {
  return (
    <label>
      {label}
      <select
        value={value ?? ''}
        onChange={event => onChange(event.target.value)}
        disabled={disabled}
      >
        {blank && <option value="">{blank}</option>}
        {Object.entries(choices).map(([key, text]) => (
          <option
            key={key}
            value={key}
          >
            {text}
          </option>
        ))}
      </select>
    </label>
  );
}
