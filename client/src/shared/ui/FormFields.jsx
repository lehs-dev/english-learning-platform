import { selectOptions } from './formFields.js';
import {
  formatDateTimeLocal,
  localDateTimeToIso,
} from '../formatting/dateTimeInputs.js';

export function FormFields({ fields, value, onChange }) {
  return (
    <div className="v6-fields">
      {fields.map(
        ({
          title,
          key,
          type,
          options: opts,
          required,
          disabled,
          maxLength,
        }) => (
          <label
            key={key}
            className={type === 'textarea' || type === 'multi' ? 'v6-wide' : ''}
          >
            {type !== 'checkbox' && (
              <span>
                {title}
                {required ? ' *' : ''}
              </span>
            )}
            {type === 'textarea' ? (
              <textarea
                required={required}
                disabled={disabled}
                maxLength={maxLength}
                value={value[key] ?? ''}
                onChange={e => onChange(key, e.target.value)}
              />
            ) : type === 'select' ? (
              <select
                disabled={disabled}
                required={required}
                value={value[key] ?? ''}
                onChange={e => onChange(key, e.target.value)}
              >
                <option value="">— Chọn —</option>
                {selectOptions(opts || []).map(o => (
                  <option
                    key={o.value}
                    value={o.value}
                  >
                    {o.title}
                  </option>
                ))}
              </select>
            ) : type === 'multi' ? (
              <div className="v6-checks">
                {selectOptions(opts || []).map(o => (
                  <label key={o.value}>
                    <input
                      type="checkbox"
                      disabled={disabled}
                      checked={(value[key] || []).includes(o.value)}
                      onChange={e =>
                        onChange(
                          key,
                          e.target.checked
                            ? [...(value[key] || []), o.value]
                            : (value[key] || []).filter(x => x !== o.value)
                        )
                      }
                    />
                    {o.title}
                  </label>
                ))}
              </div>
            ) : type === 'checkbox' ? (
              <span>
                <input
                  type="checkbox"
                  checked={!!value[key]}
                  disabled={disabled}
                  onChange={e => onChange(key, e.target.checked)}
                />{' '}
                {title}
              </span>
            ) : (
              <input
                required={required}
                disabled={disabled}
                maxLength={maxLength}
                type={type}
                value={
                  type === 'datetime-local'
                    ? formatDateTimeLocal(value[key])
                    : (value[key] ?? '')
                }
                onChange={e =>
                  onChange(
                    key,
                    type === 'number'
                      ? e.target.value === ''
                        ? null
                        : Number(e.target.value)
                      : type === 'datetime-local'
                        ? e.target.value
                          ? localDateTimeToIso(e.target.value)
                          : ''
                        : e.target.value
                  )
                }
              />
            )}
          </label>
        )
      )}
    </div>
  );
}
