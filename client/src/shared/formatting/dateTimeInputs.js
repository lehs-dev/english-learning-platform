export const formatDateTimeLocal = x =>
  x ? new Date(Date.parse(x) + 7 * 3600000).toISOString().slice(0, 16) : '';

export const localDateTimeToIso = x =>
  x ? new Date(x + '+07:00').toISOString() : '';
