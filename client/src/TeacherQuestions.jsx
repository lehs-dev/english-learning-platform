import React, { useId, useState } from 'react';
import { academic, useRemote } from './academic';
import { Button, Card, Modal, SearchField } from './v6/ui';
import { QuestionAudio } from './shared/ActivityRenderer';

const endpoint = '/teacher/demo/questions';
const optionLabels = ['A', 'B', 'C', 'D'];
const maxQuestions = 100;

function QuestionEditor({ row, busy, onSave, onCancel }) {
  const [prompt, setPrompt] = useState(row?.prompt ?? '');
  const [options, setOptions] = useState(() => optionLabels.map((_, index) => row?.options[index] ?? ''));
  const [correctIndex, setCorrectIndex] = useState(row?.correctIndex < optionLabels.length ? row.correctIndex : null);
  const [explanation, setExplanation] = useState(row?.explanation ?? '');
  const explanationHelp = useId();

  return <form className="academic-form" onSubmit={event => {
    event.preventDefault();
    if (!busy && correctIndex !== null) {
      onSave({ prompt, options, correctIndex, explanation: explanation.trim(), revision: row?.revision });
    }
  }}>
    <label>Câu hỏi<textarea required maxLength={2000} value={prompt} onChange={event => setPrompt(event.target.value)}/></label>
    <fieldset><legend>Chọn một đáp án đúng</legend>
      {options.map((option, index) => <div className="academic-question-option" key={index}>
        <input type="radio" name="correctIndex" required aria-label={`Đáp án đúng ${optionLabels[index]}`}
          checked={correctIndex === index} onChange={() => setCorrectIndex(index)}/>
        <label>{optionLabels[index]}<input required maxLength={600} aria-label={`Lựa chọn ${optionLabels[index]}`} value={option}
          onChange={event => setOptions(values => values.map((value, i) => i === index ? event.target.value : value))}/></label>
      </div>)}
    </fieldset>
    <label>Giải thích đáp án (tùy chọn)
      <textarea maxLength={2000} value={explanation} aria-describedby={explanationHelp}
        onChange={event => setExplanation(event.target.value)}/>
    </label>
    <small id={explanationHelp}>Học viên xem lý do đáp án đúng sau khi nộp bài.</small>
    <div className="v6-actions"><Button type="submit" primary disabled={busy}>{busy ? 'Đang lưu…' : 'Lưu câu hỏi'}</Button>
      <Button disabled={busy} onClick={onCancel}>Hủy</Button></div>
  </form>;
}

function useQuestions(accountId) {
  const [page, setPage] = useState(1);
  const [query, setQuery] = useState('');
  const [archived, setArchived] = useState(false);
  const params = new URLSearchParams({ page: String(page), q: query, archived: String(archived) });
  const remote = useRemote(`${endpoint}?${params}`, accountId);
  return { remote, page, setPage, query, archived,
    setQuery: value => { setPage(1); setQuery(value); },
    setArchived: value => { setPage(1); setArchived(value); } };
}

function BankFilters({ bank, includeArchived }) {
  return <div className="v6-toolbar">
    <SearchField value={bank.query} onChange={bank.setQuery} placeholder="Tìm theo câu hỏi"/>
    {includeArchived && <label><input type="checkbox" checked={bank.archived}
      onChange={event => bank.setArchived(event.target.checked)}/> Đã lưu trữ</label>}
  </div>;
}

function BankPages({ bank }) {
  const { remote, page, setPage } = bank;
  return <>
    {remote.error && <p role="alert">{remote.error} <Button onClick={() => remote.reload().catch(() => {})}>Thử lại</Button></p>}
    {remote.loading && !remote.value && <p role="status">Đang tải câu hỏi…</p>}
    {remote.value?.items.length === 0 && <p>Chưa tìm thấy câu hỏi.</p>}
    {(page > 1 || remote.value?.hasMore) && <div className="v6-actions">
      <Button disabled={page === 1 || remote.loading} onClick={() => setPage(page - 1)}>Trang trước</Button>
      <span>Trang {page}</span>
      <Button disabled={!remote.value?.hasMore || remote.loading} onClick={() => setPage(page + 1)}>Trang sau</Button>
    </div>}
  </>;
}

export function TeacherQuestionBank({ accountId }) {
  const bank = useQuestions(accountId);
  const [editor, setEditor] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  async function run(path, body) {
    if (busy) return;
    setBusy(true);
    setError('');
    try { await academic(path, body, accountId); setEditor(null); await bank.remote.reload(); }
    catch (error) { setError(error.message); }
    finally { setBusy(false); }
  }
  return <Card title="Ngân hàng câu hỏi" extra={<Button primary disabled={busy} onClick={() => { setError(''); setEditor({}); }}>Thêm câu hỏi</Button>}>
    <BankFilters bank={bank} includeArchived/>
    {!editor && error && <p role="alert" className="academic-error">{error}</p>}
    {bank.remote.value?.items.length > 0 && <div className="academic-list">{bank.remote.value.items.map(row =>
      <details key={row.id}><summary>{row.prompt}</summary>
        {row.uses != null && <p>{row.uses} Quiz sử dụng câu hỏi này</p>}
        {row.passage && <p className="breakable">{row.passage}</p>}
        {row.audioAssetId && <QuestionAudio src={`/api/v1/studio/media/${row.audioAssetId}/content`}/>}
        <ol type="A">{row.options.map((option, index) => <li key={index}>{option}{row.correctIndex === index ? ' · Đáp án đúng' : ''}</li>)}</ol>
        {row.explanation && <p className="breakable" style={{ whiteSpace: 'pre-wrap' }}>
          <strong>Giải thích đáp án</strong> · <span>{row.explanation}</span>
        </p>}
        <div className="v6-actions">
          {!row.archivedAt && <Button disabled={busy} onClick={() => { setError(''); setEditor({ row }); }}>Sửa câu hỏi</Button>}
          {!row.canUseInQuiz && <Button disabled={busy} onClick={() => { setError(''); setEditor({ template: row }); }}>Tạo bản văn bản</Button>}
          {!row.archivedAt && <Button disabled={busy} onClick={() => run(`${endpoint}/${row.id}/archive`, { revision: row.revision })}>Lưu trữ</Button>}
        </div>
      </details>)}</div>}
    <BankPages bank={bank}/>
    {editor && <Modal title={editor.row ? 'Sửa câu hỏi' : 'Thêm câu hỏi'} close={() => !busy && setEditor(null)}>
      {error && <p role="alert" className="academic-error">{error}</p>}
      {editor.template && <p>Viết đầy đủ ngữ cảnh vào câu hỏi để dùng trong trắc nghiệm.</p>}
      <QuestionEditor row={editor.row ?? editor.template} busy={busy} onCancel={() => { setError(''); setEditor(null); }}
        onSave={draft => run(editor.row ? `${endpoint}/${editor.row.id}` : endpoint, draft)}/>
    </Modal>}
  </Card>;
}

const bankId = id => id.replace(/^(\w{8})(\w{4})(\w{4})(\w{4})(\w{12})$/, '$1-$2-$3-$4-$5');

export function QuizComposer({ accountId, busy, currentQuiz, onSave }) {
  const bank = useQuestions(accountId);
  const [title, setTitle] = useState(currentQuiz?.prompt ?? '');
  const [questions, setQuestions] = useState(() => currentQuiz?.questions.map(row => ({ ...row, id: bankId(row.id) })) ?? []);
  const originalIds = new Set(currentQuiz?.questions.map(row => bankId(row.id)));
  const [create, setCreate] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  async function quickCreate(draft) {
    setSaving(true);
    setError('');
    try {
      const row = await academic(endpoint, draft, accountId);
      setQuestions(previous => [...previous, row]);
      setCreate(false);
      await bank.remote.reload();
    } catch (error) { setError(error.message); }
    finally { setSaving(false); }
  }

  function move(index, offset) {
    const target = index + offset;
    setQuestions(previous => {
      const ordered = [...previous];
      [ordered[index], ordered[target]] = [ordered[target], ordered[index]];
      return ordered;
    });
  }

  function select(row) {
    setQuestions(previous => {
      const refreshed = { ...row, refresh: originalIds.has(row.id) };
      return previous.some(question => question.id === row.id)
        ? previous.map(question => question.id === row.id ? refreshed : question)
        : [...previous, refreshed];
    });
  }

  if (create) return <><h3>Tạo nhanh câu hỏi</h3>
    {error && <p role="alert" className="academic-error">{error}</p>}
    <QuestionEditor busy={saving} onSave={quickCreate} onCancel={() => setCreate(false)}/></>;

  return <form className="academic-form" onSubmit={event => {
    event.preventDefault();
    if (!busy && questions.length) onSave({ title: title.trim(), questionIds: questions.map(row => row.id),
      refreshQuestionIds: questions.filter(row => row.refresh).map(row => row.id) });
  }}>
    <label>Tên bộ trắc nghiệm<input value={title} maxLength={160} required onChange={event => setTitle(event.target.value)}/></label>
    <h3>Câu hỏi đã chọn ({questions.length})</h3>
    <ol>{questions.map((row, index) => <li key={row.id}>{row.prompt}
      <div className="v6-actions"><Button disabled={index === 0 || busy} onClick={() => move(index, -1)}>Lên</Button>
        <Button disabled={index === questions.length - 1 || busy} onClick={() => move(index, 1)}>Xuống</Button>
        <Button disabled={busy} onClick={() => setQuestions(previous => previous.filter(item => item.id !== row.id))}>Bỏ câu hỏi</Button></div>
    </li>)}</ol>
    <div className="study-between"><h3>Chọn từ ngân hàng</h3>
      <Button disabled={questions.length >= maxQuestions || busy} onClick={() => setCreate(true)}>Tạo nhanh</Button></div>
    <BankFilters bank={bank}/>
    {bank.remote.value?.items.map(row => {
      const selected = questions.find(question => question.id === row.id);
      const canRefresh = selected && originalIds.has(row.id) && !selected.refresh;
      return <div className="study-between" key={row.id}>
        <span>{row.prompt}{!row.canUseInQuiz && ' · Cần bản văn bản có 4 lựa chọn'}</span>
        <Button disabled={busy || !row.canUseInQuiz || (selected ? !canRefresh : questions.length >= maxQuestions)}
          aria-label={`${canRefresh ? 'Cập nhật từ ngân hàng' : 'Chọn'} ${row.prompt}`} onClick={() => select(row)}>
          {canRefresh ? 'Cập nhật từ ngân hàng' : 'Chọn'}</Button>
      </div>;
    })}
    <BankPages bank={bank}/>
    <Button type="submit" primary disabled={!title.trim() || !questions.length || busy}>{busy ? 'Đang lưu…' : 'Lưu trắc nghiệm'}</Button>
  </form>;
}
