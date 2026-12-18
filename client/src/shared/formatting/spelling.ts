// Visual alignment with a sample the learner can already see. Never grades an answer.
// Indices are native selection offsets. Complex scripts and long pastes stay native.
export const canPaint = (text: string) =>
  text.length <= 200 && /^[\x20-\x7e‘’“”–—…]*$/.test(text);

export type Ink = 'match' | 'slip' | 'gap' | undefined;
function letters(text: string) {
  return text
    .toLowerCase()
    .replace(/[‘’]/g, "'")
    .replace(/[“”]/g, '"')
    .replace(/[.!?,;:\s]+$/, '');
}

export function spelling(
  value: string,
  sample?: string | null,
  submitted = false
) {
  if (!sample || !canPaint(value) || !canPaint(sample)) return;
  const typed = letters(value);
  const model = letters(sample);
  if (!model) return;
  const marks: Ink[] = Array(value.length);
  let i = typed.length;
  let j = model.length;
  // Align to the nearest prefix while typing. A missed or extra character
  // should not turn every following letter red.
  const cost = Array.from({ length: i + 1 }, () => new Uint16Array(j + 1));
  for (let y = 0; y <= j; y++) cost[0][y] = y;
  for (let x = 1; x <= i; x++) {
    cost[x][0] = x;
    for (let y = 1; y <= j; y++) {
      cost[x][y] = Math.min(
        cost[x - 1][y] + 1,
        cost[x][y - 1] + 1,
        cost[x - 1][y - 1] + Number(typed[x - 1] !== model[y - 1])
      );
    }
  }
  if (!submitted) {
    j = Math.min(i, j);
    for (let y = 0; y <= model.length; y++) if (cost[i][y] < cost[i][j]) j = y;
  }
  const complete = j === model.length && !cost[i][j];
  let range: [number, number] | undefined;
  const mismatch = (start: number, end: number) => {
    range = [start, range?.[0] === end ? range[1] : end];
  };
  while (i || j) {
    if (i && j && typed[i - 1] === model[j - 1]) {
      marks[--i] = 'match';
      j--;
    } else if (i && j && cost[i][j] === cost[i - 1][j - 1] + 1) {
      marks[--i] = 'slip';
      mismatch(i, i + 1);
      j--;
    } else if (i && cost[i][j] === cost[i - 1][j] + 1) {
      marks[--i] = 'slip';
      mismatch(i, i + 1);
    } else {
      marks[i] = 'gap';
      mismatch(i, i);
      j--;
    }
  }
  return { marks, range, complete };
}
