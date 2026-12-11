import React, { useEffect, useRef, useState } from 'react';
import { academic, useRemote } from './academic';
import { courseLevels, courseSkills, courseTopics } from './course-metadata';
import { Button, Card, FilterSelect, Modal, SearchField } from './v6/ui';
import { QuestionAudio } from './shared/ActivityRenderer';
import { audioFiles, uploadStudioMedia } from './studio-media';

const skills = [...courseSkills, ...courseTopics.filter(topic => topic.value !== 'travel')];
const labelForSkill = value => skills.find(skill => skill.value === value)?.title ?? value;
const endpoint = '/teacher/demo/questions';

function QuestionEditor({ row, accountId, busy, onSave, onCancel }) {
  const [draft, setDraft] = useState(() => row ?? { prompt: '', level: 'A1', skill: 'reading', topic: '',
    options: ['', ''], correctIndex: 0, explanation: '', passage: '' });
  const field = key => ({ value: draft[key] ?? '', onChange: event => setDraft({ ...draft, [key]: event.target.value }) });
  const [audio, setAudio] = useState(null);
  const [ownsRights, setOwnsRights] = useState(false);
  const [attribution, setAttribution] = useState('');
  const [uploading, setUploading] = useState(false);
  const [audioError, setAudioError] = useState('');
  const controller = useRef(null);
  const enabled = useRemote('/studio/media/enabled', accountId);
  useEffect(() => () => controller.current?.abort(), []);

  async function save(event) {
    event.preventDefault();
    if (busy || uploading) return;
    if (!audio) return onSave(draft);
    if (!ownsRights || !attribution.trim()) {
      setAudioError('Xác nhận quyền sử dụng và ghi nguồn âm thanh.');
      return;
    }
    const request = new AbortController();
    controller.current = request;
    setUploading(true);
    setAudioError('');
    try {
      const audioAssetId = await uploadStudioMedia(audio.file, audioFiles, attribution.trim(), accountId, audio.key, request.signal);
      if (!request.signal.aborted) {
        setDraft(value => ({ ...value, audioAssetId }));
        setAudio(null);
        await onSave({ ...draft, audioAssetId });
      }
    } catch (error) {
      if (!request.signal.aborted) setAudioError(error.message);
    } finally {
      if (!request.signal.aborted) setUploading(false);
    }
  }

  function remove(index) {
    setDraft({ ...draft, options: draft.options.filter((_, i) => i !== index),
      correctIndex: draft.correctIndex === index ? 0 : draft.correctIndex > index ? draft.correctIndex - 1 : draft.correctIndex });
  }

  return <form className="academic-form" onSubmit={save}>
    <label>Câu hỏi<textarea required maxLength={2000} {...field('prompt')}/></label>
    <label>Trình độ<select required {...field('level')}>{courseLevels.map(level => <option key={level}>{level}</option>)}</select></label>
    <label>Kỹ năng<select required {...field('skill')}>{skills.map(skill => <option key={skill.value} value={skill.value}>{skill.title}</option>)}</select></label>
    <label>Chủ đề<input required maxLength={80} {...field('topic')}/></label>
    <label>Đoạn đọc<textarea maxLength={4000} {...field('passage')}/></label>
    {draft.audioAssetId && <>
      <QuestionAudio key={draft.audioAssetId} src={`/api/v1/studio/media/${draft.audioAssetId}/content`}/>
      <Button disabled={busy || uploading} onClick={() => setDraft(value => ({ ...value, audioAssetId: null }))}>Bỏ âm thanh</Button>
    </>}
    {enabled.value?.enabled && <label>Âm thanh câu hỏi (tùy chọn)<input type="file" accept=".mp3,.wav,.webm" disabled={busy || uploading}
      onChange={event => { const file = event.target.files?.[0]; setAudio(file ? { file, key: crypto.randomUUID() } : null); }}/></label>}
    {audio && <>
      <label>Nguồn âm thanh<input required maxLength={160} value={attribution} disabled={uploading}
        onChange={event => { setAttribution(event.target.value); setAudio(file => ({ ...file, key: crypto.randomUUID() })); }}/></label>
      <label className="academic-checkbox"><input type="checkbox" required checked={ownsRights} disabled={uploading}
        onChange={event => setOwnsRights(event.target.checked)}/> Tôi có quyền sử dụng âm thanh này</label>
    </>}
    {audioError && <p role="alert">{audioError}</p>}
    <fieldset><legend>Lựa chọn và đáp án đúng</legend>
      {draft.options.map((option, index) => <div className="academic-question-option" key={index}>
        <input type="radio" name="correctIndex" aria-label={`Chọn lựa chọn ${index + 1} là đáp án đúng`}
          checked={draft.correctIndex === index} onChange={() => setDraft({ ...draft, correctIndex: index })}/>
        <input required aria-label={`Lựa chọn ${index + 1}`} maxLength={600} value={option}
          onChange={event => setDraft({ ...draft, options: draft.options.map((value, i) => i === index ? event.target.value : value) })}/>
        {draft.options.length > 2 && <Button onClick={() => remove(index)}>Bỏ lựa chọn {index + 1}</Button>}
      </div>)}
      <Button disabled={draft.options.length >= 8} onClick={() => setDraft({ ...draft, options: [...draft.options, ''] })}>Thêm lựa chọn</Button>
    </fieldset>
    <label>Lời giải<textarea required maxLength={2000} {...field('explanation')}/></label>
    <div className="v6-actions"><Button type="submit" primary disabled={busy || uploading}>
      {uploading ? 'Đang kiểm tra âm thanh…' : busy ? 'Đang lưu…' : 'Lưu câu hỏi'}</Button>
      <Button disabled={busy} onClick={onCancel}>Hủy</Button></div>
  </form>;
}

function useQuestions(accountId) {
  const [page, setPage] = useState(1);
  const [query, setQuery] = useState('');
  const [filters, setFilters] = useState({ level: '', skill: '', topic: '', archived: 'false' });
  const params = new URLSearchParams({ page: String(page), q: query, ...filters });
  const remote = useRemote(`${endpoint}?${params}`, accountId);
  const filter = (key, value) => { setPage(1); setFilters(previous => ({ ...previous, [key]: value })); };
  return { remote, page, setPage, query, setQuery: value => { setPage(1); setQuery(value); }, filters, filter };
}

function BankFilters({ bank, includeArchived }) {
  return <div className="v6-toolbar">
    <SearchField value={bank.query} onChange={bank.setQuery} placeholder="Tìm theo câu hỏi"/>
    <FilterSelect title="Trình độ" value={bank.filters.level} onChange={value => bank.filter('level', value)} items={courseLevels}/>
    <FilterSelect title="Kỹ năng" value={bank.filters.skill} onChange={value => bank.filter('skill', value)} items={skills}/>
    <label>Chủ đề<input value={bank.filters.topic} onChange={event => bank.filter('topic', event.target.value)}/></label>
    {includeArchived && <label><input type="checkbox" checked={bank.filters.archived === 'true'}
      onChange={event => bank.filter('archived', String(event.target.checked))}/> Đã lưu trữ</label>}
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
  return <Card title="Ngân hàng câu hỏi" extra={<Button primary onClick={() => setEditor({})}>Thêm câu hỏi</Button>}>
    <BankFilters bank={bank} includeArchived/>
    {error && <p role="alert" className="academic-error">{error}</p>}
    {bank.remote.value?.items.length > 0 && <div className="academic-list">{bank.remote.value.items.map(row =>
      <details key={row.id}><summary>{row.prompt} · {row.level} · {labelForSkill(row.skill)} · {row.topic}</summary>
        {row.uses != null && <p>{row.uses} Quiz sử dụng câu hỏi này</p>}
        {row.passage && <p className="breakable">{row.passage}</p>}
        {row.audioAssetId && <QuestionAudio src={`/api/v1/studio/media/${row.audioAssetId}/content`}/>}
        <ol>{row.options.map((option, index) => <li key={index}>{option}{row.correctIndex === index ? ' · Đáp án đúng' : ''}</li>)}</ol>
        {row.explanation && <p className="breakable">{row.explanation}</p>}
        <div className="v6-actions">
          {!row.archivedAt && <Button disabled={busy} onClick={() => setEditor({ row })}>Sửa câu hỏi</Button>}
          <Button disabled={busy} onClick={() => run(`${endpoint}/${row.id}/clone`, { revision: row.revision })}>Nhân bản</Button>
          {!row.archivedAt && <Button disabled={busy} onClick={() => run(`${endpoint}/${row.id}/archive`, { revision: row.revision })}>Lưu trữ</Button>}
        </div>
      </details>)}</div>}
    <BankPages bank={bank}/>
    {editor && <Modal title={editor.row ? 'Sửa câu hỏi' : 'Thêm câu hỏi'} close={() => !busy && setEditor(null)}>
      <QuestionEditor row={editor.row} accountId={accountId} busy={busy} onCancel={() => setEditor(null)}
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
    <QuestionEditor accountId={accountId} busy={saving} onSave={quickCreate} onCancel={() => setCreate(false)}/></>;

  return <form className="academic-form" onSubmit={event => {
    event.preventDefault();
    if (!busy && questions.length) onSave({ title: title.trim(), questionIds: questions.map(row => row.id),
      refreshQuestionIds: questions.filter(row => row.refresh).map(row => row.id) });
  }}>
    <label>Tên Quiz<input value={title} maxLength={160} required onChange={event => setTitle(event.target.value)}/></label>
    <h3>Câu hỏi trong Quiz ({questions.length}/20)</h3>
    <ol>{questions.map((row, index) => <li key={row.id}>{row.prompt}
      <div className="v6-actions"><Button disabled={index === 0 || busy} onClick={() => move(index, -1)}>Lên</Button>
        <Button disabled={index === questions.length - 1 || busy} onClick={() => move(index, 1)}>Xuống</Button>
        <Button disabled={busy} onClick={() => setQuestions(previous => previous.filter(item => item.id !== row.id))}>Bỏ câu hỏi</Button></div>
    </li>)}</ol>
    <div className="study-between"><h3>Chọn từ ngân hàng</h3>
      <Button disabled={questions.length >= 20 || busy} onClick={() => setCreate(true)}>Tạo nhanh</Button></div>
    <BankFilters bank={bank}/>
    {bank.remote.value?.items.map(row => {
      const selected = questions.find(question => question.id === row.id);
      const canRefresh = selected && originalIds.has(row.id) && !selected.refresh;
      return <div className="study-between" key={row.id}>
        <span>{row.prompt} · {row.level}</span>
        <Button disabled={busy || (selected ? !canRefresh : questions.length >= 20)}
          aria-label={`${canRefresh ? 'Cập nhật từ ngân hàng' : 'Chọn'} ${row.prompt}`} onClick={() => select(row)}>
          {canRefresh ? 'Cập nhật từ ngân hàng' : 'Chọn'}</Button>
      </div>;
    })}
    <BankPages bank={bank}/>
    <Button type="submit" primary disabled={!title.trim() || !questions.length || busy}>{busy ? 'Đang lưu…' : 'Lưu Quiz vào bài học'}</Button>
  </form>;
}
