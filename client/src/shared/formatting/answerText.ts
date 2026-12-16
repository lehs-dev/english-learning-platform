type AnswerWordDifference = {
  kind: 'same' | 'missing' | 'extra';
  text: string;
};

export function normalizeAnswerText(value: unknown): string {
  return String(value ?? '')
    .normalize('NFC')
    .toLowerCase()
    .trim()
    .replace(/[’‘]/g, "'")
    .replace(/[“”]/g, '"')
    .replace(/[.!?,;:\s]+$/g, '')
    .replace(/\s+/g, ' ');
}

export function diffAnswerWords(
  actual: string,
  expected: string,
  prepare: (value: string) => string = normalizeAnswerText
): AnswerWordDifference[] {
  const actualWords = prepare(actual).split(' ').filter(Boolean);
  const expectedWords = prepare(expected).split(' ').filter(Boolean);
  const lengths = Array.from({ length: actualWords.length + 1 }, () =>
    Array<number>(expectedWords.length + 1).fill(0)
  );
  for (
    let actualIndex = actualWords.length - 1;
    actualIndex >= 0;
    actualIndex--
  )
    for (
      let expectedIndex = expectedWords.length - 1;
      expectedIndex >= 0;
      expectedIndex--
    )
      lengths[actualIndex][expectedIndex] =
        actualWords[actualIndex] === expectedWords[expectedIndex]
          ? 1 + lengths[actualIndex + 1][expectedIndex + 1]
          : Math.max(
              lengths[actualIndex + 1][expectedIndex],
              lengths[actualIndex][expectedIndex + 1]
            );
  let actualIndex = 0;
  let expectedIndex = 0;
  const differences: AnswerWordDifference[] = [];
  while (
    actualIndex < actualWords.length ||
    expectedIndex < expectedWords.length
  ) {
    if (
      actualIndex < actualWords.length &&
      expectedIndex < expectedWords.length &&
      actualWords[actualIndex] === expectedWords[expectedIndex]
    ) {
      differences.push({ kind: 'same', text: actualWords[actualIndex] });
      actualIndex++;
      expectedIndex++;
    } else if (
      expectedIndex < expectedWords.length &&
      (actualIndex === actualWords.length ||
        lengths[actualIndex][expectedIndex + 1] >=
          lengths[actualIndex + 1][expectedIndex])
    ) {
      differences.push({
        kind: 'missing',
        text: expectedWords[expectedIndex++],
      });
    } else
      differences.push({ kind: 'extra', text: actualWords[actualIndex++] });
  }
  return differences;
}
