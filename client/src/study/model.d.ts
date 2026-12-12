export function answerDiff(
  actual: string,
  expected: string,
  prepare?: (value: string) => string
): { kind: 'same' | 'missing' | 'extra'; text: string }[];
