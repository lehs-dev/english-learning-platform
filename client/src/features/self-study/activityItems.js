export function createTextActivityItem(id, prompt, accepted, extra = {}) {
  return {
    id,
    type: 'text',
    prompt,
    accepted: Array.isArray(accepted) ? accepted : [accepted],
    ...extra,
  };
}

export function createChoiceActivityItem(
  id,
  prompt,
  options,
  correct,
  extra = {}
) {
  return { id, type: 'choice', prompt, options, correct, ...extra };
}
