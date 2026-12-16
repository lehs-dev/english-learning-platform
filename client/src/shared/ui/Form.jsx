import { useState } from 'react';
import { FormFields } from './FormFields.jsx';
import { Button } from './Button.jsx';

export function Form({
  initial = {},
  fields,
  onSave,
  onCancel,
  children,
  submit = 'Lưu',
  extra,
  busy = false,
}) {
  const [values, setValues] = useState(initial);
  const set = (key, value) => setValues(old => ({ ...old, [key]: value }));
  return (
    <form
      className="v6-form"
      aria-busy={busy}
      onSubmit={event => {
        event.preventDefault();
        if (!busy) onSave(values);
      }}
    >
      <FormFields
        fields={typeof fields === 'function' ? fields(values) : fields}
        value={values}
        onChange={set}
      />
      {children?.(values, set)}
      <div className="v6-actions">
        <Button
          primary
          type="submit"
          disabled={busy}
        >
          {busy ? 'Đang lưu…' : submit}
        </Button>
        {extra?.(values)}
        {onCancel && (
          <Button
            disabled={busy}
            onClick={onCancel}
          >
            Hủy
          </Button>
        )}
      </div>
    </form>
  );
}
