import type { ActivityView } from './activityModels.ts';

// SessionActivityDto.Payload is JSON. Validate it at the rendering boundary;
// the renderer's field types come from the API's public activity projection.
export type ActivityPayload = {
  text?: ActivityView['text'];
  prompt?: ActivityView['text'];
  options?: ActivityView['options'];
  questions?: ActivityView['questions'];
  hasVideo?: boolean;
};

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function readOptions(value: unknown) {
  if (!Array.isArray(value)) return null;
  const options: NonNullable<ActivityView['options']> = [];
  for (const option of value) {
    if (
      !isObject(option) ||
      typeof option.id !== 'string' ||
      typeof option.text !== 'string'
    )
      return null;
    options.push({ id: option.id, text: option.text });
  }
  return options;
}

function readQuestions(value: unknown) {
  if (!Array.isArray(value)) return null;
  const questions: NonNullable<ActivityView['questions']> = [];
  for (const question of value) {
    if (
      !isObject(question) ||
      typeof question.id !== 'string' ||
      typeof question.prompt !== 'string' ||
      (question.passage != null && typeof question.passage !== 'string') ||
      (question.hasAudio != null && typeof question.hasAudio !== 'boolean')
    )
      return null;
    const options = readOptions(question.options);
    if (!options) return null;
    questions.push({
      id: question.id,
      prompt: question.prompt,
      options,
      passage: typeof question.passage === 'string' ? question.passage : null,
      ...(typeof question.hasAudio === 'boolean'
        ? { hasAudio: question.hasAudio }
        : {}),
    });
  }
  return questions;
}

export function readActivityPayload(value: unknown): ActivityPayload | null {
  if (!isObject(value)) return null;
  if (
    (value.text != null && typeof value.text !== 'string') ||
    (value.prompt != null && typeof value.prompt !== 'string') ||
    (value.hasVideo != null && typeof value.hasVideo !== 'boolean')
  )
    return null;

  const options = value.options == null ? null : readOptions(value.options);
  const questions =
    value.questions == null ? null : readQuestions(value.questions);
  if (value.options != null && !options) return null;
  if (value.questions != null && !questions) return null;

  return {
    text: typeof value.text === 'string' ? value.text : null,
    prompt: typeof value.prompt === 'string' ? value.prompt : null,
    hasVideo: value.hasVideo === true,
    options,
    questions,
  };
}
