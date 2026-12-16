import { statusLabel } from '../formatting/statusLabels.js';

export const formField = (
  title,
  key,
  type = 'text',
  options = null,
  required = false
) => ({
  title,
  key,
  type,
  options,
  required,
});

const selectOption = (value, title) => ({ value, title });

export const selectOptions = xs =>
  xs.map(x => (typeof x === 'object' ? x : selectOption(x, statusLabel(x))));
