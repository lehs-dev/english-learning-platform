import { useState } from 'react';
import type { FormEvent } from 'react';

export type ActivityView = {
  id: string; position: number; type: string; schemaVersion: string;
  exerciseId?: string | null; evaluatorVersion?: string | null; text?: string | null;
  options?: { id: string; text: string }[] | null; blankCount?: number | null;
  maxPoints?: number | null; required?: boolean | null; error?: string | null;
};
// Shared UC-07 and UC-22 wire contract. No author DTOs or answer keys.
export type ActivityAnswer = { selectedOptionIds: string[] } | { answers: string[] } | { text: string };
export type ActivityResult = { correct: boolean | null; earnedPoints: number | null; maxPoints: number; feedback?: string | null };
export function ActivityRenderer({ activity, onSubmit, locked = false, scoreCapped = false }: {
  activity: ActivityView;
  onSubmit?: (exerciseId: string, answer: ActivityAnswer) => Promise<ActivityResult>;
  locked?: boolean;
  scoreCapped?: boolean;
}) {
  const [selected, setSelected] = useState<string[]>([]);
  const [answers, setAnswers] = useState<string[]>([]);
  const [text, setText] = useState('');
  const [result, setResult] = useState<ActivityResult | null>(null);
  const [error, setError] = useState('');
  const [pending, setPending] = useState(false);
  if (activity.type === 'instruction' && activity.schemaVersion === 'instruction/1' && !activity.error)
    return <p className="breakable" style={{ whiteSpace: 'pre-wrap' }}>{activity.text}</p>;
  if (activity.error || !activity.exerciseId || activity.evaluatorVersion !== activity.schemaVersion ||
    !['mcq/1', 'fill-blank/1', 'typing/1', 'typing/2'].includes(activity.schemaVersion) ||
    activity.schemaVersion.split('/')[0] !== activity.type)
    return <p role="alert">{activity.error ?? 'Block chưa được hỗ trợ.'}</p>;
  if ((activity.type === 'mcq' && (!activity.options || activity.options.length < 2)) ||
      (activity.type === 'fill-blank' && (!activity.blankCount || activity.blankCount < 1)))
    return <p role="alert">Block không hợp lệ.</p>;
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (pending || locked || !onSubmit || !activity.exerciseId) return;
    setPending(true); setError(''); setResult(null);
    const answer: ActivityAnswer = activity.type === 'mcq' ? { selectedOptionIds: selected } :
      activity.type === 'fill-blank' ? { answers: Array.from({ length: activity.blankCount ?? 0 }, (_, i) => answers[i] ?? '') } : { text };
    try { setResult(await onSubmit(activity.exerciseId, answer)); }
    catch (e) { setError(e instanceof Error ? e.message : 'Không thể chấm câu trả lời.'); }
    finally { setPending(false); }
  };
  const changed = () => { setResult(null); setError(''); };
  const valid = activity.type === 'mcq' ? selected.length > 0 : activity.type === 'fill-blank' ?
    Array.from({ length: activity.blankCount ?? 0 }, (_, i) => answers[i]?.trim()).every(Boolean) : !!text.trim();
  return <form onSubmit={submit}>
    <p className="breakable" style={{ whiteSpace: 'pre-wrap' }}>{activity.text}</p>
    <fieldset disabled={pending || locked}>
      <legend>{activity.type === 'mcq' ? 'Chọn đáp án' : activity.type === 'fill-blank' ? 'Điền khuyết' : 'Gõ đáp án'}</legend>
      {activity.type === 'mcq' && activity.options?.map(o => <label key={o.id}><input type="checkbox"
        checked={selected.includes(o.id)} onChange={e => { changed(); setSelected(p => e.target.checked ? [...p, o.id] : p.filter(id => id !== o.id)); }} /> {o.text}</label>)}
      {activity.type === 'fill-blank' && Array.from({ length: activity.blankCount ?? 0 }, (_, i) =>
        <label key={i}>Chỗ trống {i + 1}<input required maxLength={4000} value={answers[i] ?? ''}
          onChange={e => { changed(); setAnswers(p => { const next = [...p]; next[i] = e.target.value; return next; }); }} /></label>)}
      {activity.type === 'typing' && <label>Câu trả lời<textarea required maxLength={4000} value={text}
        onChange={e => { changed(); setText(e.target.value); }} /></label>}
    </fieldset>
    <button disabled={pending || locked || !valid || !onSubmit}>{pending ? 'Đang chấm…' : 'Kiểm tra đáp án'}</button>
    {error && <p role="alert">{error}</p>}
    {result && <div role="status"><strong>{result.correct === null ? 'Đã ghi nhận câu trả lời' : `${result.correct ? 'Chính xác' : 'Chưa chính xác'} · ${scoreCapped ? 0 : result.earnedPoints}/${result.maxPoints} điểm`}</strong>
      {result.feedback && <p className="breakable">{result.feedback}</p>}</div>}
  </form>;
}
