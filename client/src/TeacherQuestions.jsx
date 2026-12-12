import React, { useId, useState } from 'react';
import { academic, useRemote } from './academic';
import { Button, Card, FilterSelect, Modal, SearchField } from './v6/ui';
import { QuestionAudio } from './shared/ActivityRenderer';

const endpoint = '/teacher/demo/questions';
const optionLabels = ['A', 'B', 'C', 'D'];
const questionLevels = ['A1', 'A2', 'B1', 'B2', 'C1'];
const maxQuestions = 100;

function QuestionEditor({ row, busy, onSave, onCancel }) {
  const [prompt, setPrompt] = useState(row?.prompt ?? '');
  const [level, setLevel] = useState(
    questionLevels.includes(row?.level) ? row.level : ''
  );
  const [options, setOptions] = useState(() =>
    optionLabels.map((_, index) => row?.options?.[index] ?? '')
  );
  const [correctIndex, setCorrectIndex] = useState(
    optionLabels[row?.correctIndex] ? row.correctIndex : null
  );
  const [explanation, setExplanation] = useState(row?.explanation ?? '');
  const explanationHelp = useId();

  return (
    <form
      className="academic-form"
      onSubmit={event => {
        event.preventDefault();
        if (!busy && level && correctIndex !== null) {
          onSave({
            prompt,
            level,
            options,
            correctIndex,
            explanation: explanation.trim(),
            revision: row?.revision,
          });
        }
      }}
    >
      <label>
        Trình độ
        <select
          aria-label="Trình độ"
          required
          value={level}
          onChange={event => setLevel(event.target.value)}
        >
          <option value="">Chọn trình độ</option>
          {questionLevels.map(item => (
            <option
              key={item}
              value={item}
            >
              {item}
            </option>
          ))}
        </select>
      </label>
      <label>
        Câu hỏi
        <textarea
          required
          maxLength={2000}
          value={prompt}
          onChange={event => setPrompt(event.target.value)}
        />
      </label>
      <fieldset>
        <legend>Chọn một đáp án đúng</legend>
        {options.map((option, index) => (
          <div
            className="academic-question-option"
            key={index}
          >
            <input
              type="radio"
              name="correctIndex"
              required
              aria-label={`Đáp án đúng ${optionLabels[index]}`}
              checked={correctIndex === index}
              onChange={() => setCorrectIndex(index)}
            />
            <label>
              {optionLabels[index]}
              <input
                required
                maxLength={600}
                aria-label={`Lựa chọn ${optionLabels[index]}`}
                value={option}
                onChange={event =>
                  setOptions(values =>
                    values.map((value, i) =>
                      i === index ? event.target.value : value
                    )
                  )
                }
              />
            </label>
          </div>
        ))}
      </fieldset>
      <label>
        Giải thích đáp án (tùy chọn)
        <textarea
          maxLength={2000}
          value={explanation}
          aria-describedby={explanationHelp}
          onChange={event => setExplanation(event.target.value)}
        />
      </label>
      <small id={explanationHelp}>
        Học viên xem lý do đáp án đúng sau khi nộp bài.
      </small>
      <div className="v6-actions">
        <Button
          type="submit"
          primary
          disabled={busy}
        >
          {busy ? 'Đang lưu…' : 'Lưu câu hỏi'}
        </Button>
        <Button
          disabled={busy}
          onClick={onCancel}
        >
          Hủy
        </Button>
      </div>
    </form>
  );
}

function useQuestions(accountId) {
  const [page, setPage] = useState(1);
  const [query, setQuery] = useState('');
  const [level, setLevel] = useState('');
  const [archived, setArchived] = useState(false);
  const params = new URLSearchParams({
    page: String(page),
    q: query,
    level,
    archived: String(archived),
  });
  const remote = useRemote(`${endpoint}?${params}`, accountId);
  return {
    remote,
    page,
    setPage,
    query,
    level,
    archived,
    setQuery: value => {
      setPage(1);
      setQuery(value);
    },
    setLevel: value => {
      setPage(1);
      setLevel(value);
    },
    setArchived: value => {
      setPage(1);
      setArchived(value);
    },
  };
}

function BankFilters({ bank, includeArchived }) {
  return (
    <div className="v6-toolbar">
      <SearchField
        value={bank.query}
        onChange={bank.setQuery}
        placeholder="Tìm theo câu hỏi"
      />
      <FilterSelect
        title="Lọc theo trình độ"
        value={bank.level}
        onChange={bank.setLevel}
        items={questionLevels}
      />
      {includeArchived && (
        <label>
          <input
            type="checkbox"
            checked={bank.archived}
            onChange={event => bank.setArchived(event.target.checked)}
          />{' '}
          Đã lưu trữ
        </label>
      )}
    </div>
  );
}

function BankPages({ bank }) {
  const { remote, page, setPage } = bank;
  return (
    <>
      {remote.error && (
        <p role="alert">
          {remote.error}{' '}
          <Button onClick={() => remote.reload().catch(() => {})}>
            Thử lại
          </Button>
        </p>
      )}
      {remote.loading && !remote.value && (
        <p role="status">Đang tải câu hỏi…</p>
      )}
      {remote.value?.items.length === 0 && <p>Chưa tìm thấy câu hỏi.</p>}
      {(page > 1 || remote.value?.hasMore) && (
        <div className="v6-actions">
          <Button
            disabled={page === 1 || remote.loading}
            onClick={() => setPage(page - 1)}
          >
            Trang trước
          </Button>
          <span>Trang {page}</span>
          <Button
            disabled={!remote.value?.hasMore || remote.loading}
            onClick={() => setPage(page + 1)}
          >
            Trang sau
          </Button>
        </div>
      )}
    </>
  );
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
    try {
      await academic(path, body, accountId);
      setEditor(null);
      await bank.remote.reload();
    } catch (error) {
      setError(error.message);
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card
      title="Ngân hàng câu hỏi"
      extra={
        <Button
          primary
          disabled={busy}
          onClick={() => {
            setError('');
            setEditor({});
          }}
        >
          Thêm câu hỏi
        </Button>
      }
    >
      <p>Mỗi câu có trình độ A1–C1, bốn lựa chọn và một đáp án đúng.</p>
      <BankFilters
        bank={bank}
        includeArchived
      />
      {!editor && error && (
        <p
          role="alert"
          className="academic-error"
        >
          {error}
        </p>
      )}
      {bank.remote.value?.items.length > 0 && (
        <div className="academic-list">
          {bank.remote.value.items.map(row => (
            <details key={row.id}>
              <summary>
                {row.prompt}{' '}
                <span className="study-tag">
                  {row.level || 'Chưa có trình độ'}
                </span>
              </summary>
              {!row.canUseInQuiz && (
                <p>
                  Câu cũ cần có trình độ A1–C1 và đủ bốn lựa chọn văn bản để đưa
                  vào bài tập mới.
                </p>
              )}
              {row.uses != null && <p>{row.uses} Quiz sử dụng câu hỏi này</p>}
              {row.passage && <p className="breakable">{row.passage}</p>}
              {row.audioAssetId && (
                <QuestionAudio
                  src={`/api/v1/studio/media/${row.audioAssetId}/content`}
                />
              )}
              <ol type="A">
                {row.options.map((option, index) => (
                  <li key={index}>
                    {option}
                    {row.correctIndex === index ? ' · Đáp án đúng' : ''}
                  </li>
                ))}
              </ol>
              {row.explanation && (
                <p
                  className="breakable"
                  style={{ whiteSpace: 'pre-wrap' }}
                >
                  <strong>Giải thích đáp án</strong> ·{' '}
                  <span>{row.explanation}</span>
                </p>
              )}
              <div className="v6-actions">
                {!row.archivedAt && (
                  <Button
                    disabled={busy}
                    onClick={() => {
                      setError('');
                      setEditor({ row });
                    }}
                  >
                    Sửa câu hỏi
                  </Button>
                )}
                {(row.passage || row.audioAssetId) && (
                  <Button
                    disabled={busy}
                    onClick={() => {
                      setError('');
                      setEditor({ template: row });
                    }}
                  >
                    Tạo bản văn bản
                  </Button>
                )}
                {!row.archivedAt && (
                  <Button
                    disabled={busy}
                    onClick={() =>
                      run(`${endpoint}/${row.id}/archive`, {
                        revision: row.revision,
                      })
                    }
                  >
                    Lưu trữ
                  </Button>
                )}
              </div>
            </details>
          ))}
        </div>
      )}
      <BankPages bank={bank} />
      {editor && (
        <Modal
          title={editor.row ? 'Sửa câu hỏi' : 'Thêm câu hỏi'}
          close={() => !busy && setEditor(null)}
        >
          {error && (
            <p
              role="alert"
              className="academic-error"
            >
              {error}
            </p>
          )}
          {editor.template && (
            <p>Viết đầy đủ ngữ cảnh vào câu hỏi để dùng trong trắc nghiệm.</p>
          )}
          <QuestionEditor
            row={editor.row ?? editor.template}
            busy={busy}
            onCancel={() => {
              setError('');
              setEditor(null);
            }}
            onSave={draft =>
              run(editor.row ? `${endpoint}/${editor.row.id}` : endpoint, draft)
            }
          />
        </Modal>
      )}
    </Card>
  );
}

const bankId = id =>
  id.replace(/^(\w{8})(\w{4})(\w{4})(\w{4})(\w{12})$/, '$1-$2-$3-$4-$5');

export function QuizComposer({
  accountId,
  busy,
  currentQuiz,
  defaultTitle = '',
  onSave,
}) {
  const bank = useQuestions(accountId);
  const [title, setTitle] = useState(currentQuiz?.prompt ?? defaultTitle);
  const [questions, setQuestions] = useState(
    () =>
      currentQuiz?.questions.map(row => ({ ...row, id: bankId(row.id) })) ?? []
  );
  const originalIds = new Set(
    currentQuiz?.questions.map(row => bankId(row.id))
  );
  const [create, setCreate] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [automatic, setAutomatic] = useState({
    count: '20',
    minLevel: 'A1',
    maxLevel: 'C1',
  });
  const count = Number(automatic.count);
  const room = maxQuestions - questions.length;
  const validRange =
    questionLevels.indexOf(automatic.minLevel) <=
    questionLevels.indexOf(automatic.maxLevel);
  const validCount = Number.isInteger(count) && count >= 1 && count <= room;
  const waiting = busy || saving;

  async function chooseAutomatically() {
    if (waiting || !validRange || !validCount) return;
    setSaving(true);
    setError('');
    try {
      const data = await academic(
        `${endpoint}/select`,
        {
          ...automatic,
          count,
          excludeIds: questions.map(row => row.id),
        },
        accountId
      );
      setQuestions(previous => [...previous, ...data.items]);
    } catch (error) {
      setError(error.message);
    } finally {
      setSaving(false);
    }
  }

  async function quickCreate(draft) {
    setSaving(true);
    setError('');
    try {
      const row = await academic(endpoint, draft, accountId);
      setQuestions(previous => [...previous, row]);
      setCreate(false);
      await bank.remote.reload();
    } catch (error) {
      setError(error.message);
    } finally {
      setSaving(false);
    }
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
        ? previous.map(question =>
            question.id === row.id ? refreshed : question
          )
        : [...previous, refreshed];
    });
  }

  if (create)
    return (
      <>
        <h3>Tạo nhanh câu hỏi</h3>
        {error && (
          <p
            role="alert"
            className="academic-error"
          >
            {error}
          </p>
        )}
        <QuestionEditor
          busy={saving}
          onSave={quickCreate}
          onCancel={() => setCreate(false)}
        />
      </>
    );

  return (
    <form
      className="academic-form teacher-quiz-composer"
      noValidate
      onSubmit={event => {
        event.preventDefault();
        if (!waiting && title.trim() && questions.length)
          onSave({
            title: title.trim(),
            questionIds: questions.map(row => row.id),
            refreshQuestionIds: questions
              .filter(row => row.refresh)
              .map(row => row.id),
          });
      }}
    >
      <label>
        Tên bộ trắc nghiệm
        <input
          value={title}
          maxLength={160}
          required
          disabled={waiting}
          onChange={event => setTitle(event.target.value)}
        />
      </label>
      <fieldset
        className="teacher-quiz-auto"
        disabled={waiting || room === 0}
      >
        <legend>Chọn tự động từ ngân hàng</legend>
        <div className="teacher-quiz-auto-fields">
          <label>
            Số câu chọn tự động
            <input
              type="number"
              min={1}
              max={room || 1}
              value={automatic.count}
              onChange={event =>
                setAutomatic({ ...automatic, count: event.target.value })
              }
            />
          </label>
          <label>
            Từ trình độ
            <select
              aria-label="Từ trình độ"
              value={automatic.minLevel}
              onChange={event =>
                setAutomatic({ ...automatic, minLevel: event.target.value })
              }
            >
              {questionLevels.map(level => (
                <option key={level}>{level}</option>
              ))}
            </select>
          </label>
          <label>
            Đến trình độ
            <select
              aria-label="Đến trình độ"
              value={automatic.maxLevel}
              onChange={event =>
                setAutomatic({ ...automatic, maxLevel: event.target.value })
              }
            >
              {questionLevels.map(level => (
                <option key={level}>{level}</option>
              ))}
            </select>
          </label>
        </div>
        {!validRange && (
          <small>Chọn mức kết thúc bằng hoặc cao hơn mức bắt đầu.</small>
        )}
        {room > 0 && count > room && (
          <small>Có thể thêm tối đa {room} câu vào bài tập này.</small>
        )}
        <Button
          disabled={!validRange || !validCount}
          onClick={chooseAutomatically}
        >
          Thêm tự động
        </Button>
      </fieldset>
      {error && (
        <p
          role="alert"
          className="academic-error"
        >
          {error}
        </p>
      )}
      <h3>Câu hỏi đã chọn ({questions.length})</h3>
      <ol>
        {questions.map((row, index) => (
          <li key={row.id}>
            {row.prompt}
            {row.level && (
              <small className="teacher-quiz-level">{row.level}</small>
            )}
            <div className="v6-actions">
              <Button
                disabled={index === 0 || waiting}
                onClick={() => move(index, -1)}
              >
                Lên
              </Button>
              <Button
                disabled={index === questions.length - 1 || waiting}
                onClick={() => move(index, 1)}
              >
                Xuống
              </Button>
              <Button
                disabled={waiting}
                onClick={() =>
                  setQuestions(previous =>
                    previous.filter(item => item.id !== row.id)
                  )
                }
              >
                Bỏ câu hỏi
              </Button>
            </div>
          </li>
        ))}
      </ol>
      <div className="study-between">
        <h3>Chọn từng câu</h3>
        <Button
          disabled={room === 0 || waiting}
          onClick={() => {
            setError('');
            setCreate(true);
          }}
        >
          Tạo nhanh
        </Button>
      </div>
      <BankFilters bank={bank} />
      {bank.remote.value?.items.map(row => {
        const selected = questions.find(question => question.id === row.id);
        const canRefresh =
          selected && originalIds.has(row.id) && !selected.refresh;
        return (
          <div
            className="study-between"
            key={row.id}
          >
            <span>
              {row.prompt}
              {row.level && (
                <small className="teacher-quiz-level">{row.level}</small>
              )}
              {!row.canUseInQuiz &&
                ' · Cần câu văn bản có 4 lựa chọn và trình độ A1–C1'}
            </span>
            <Button
              disabled={
                waiting ||
                !row.canUseInQuiz ||
                (selected ? !canRefresh : room === 0)
              }
              aria-label={`${canRefresh ? 'Cập nhật từ ngân hàng' : 'Chọn'} ${row.prompt}`}
              onClick={() => select(row)}
            >
              {canRefresh ? 'Cập nhật từ ngân hàng' : 'Chọn'}
            </Button>
          </div>
        );
      })}
      <BankPages bank={bank} />
      <Button
        type="submit"
        primary
        disabled={!title.trim() || !questions.length || waiting}
      >
        {busy ? 'Đang lưu…' : 'Lưu trắc nghiệm'}
      </Button>
    </form>
  );
}
