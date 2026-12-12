import { useState } from 'react';
import { requestApi } from '../../../../shared/api/useRemote.js';
import { Button } from '../../../../shared/ui/Button.jsx';
import {
  maximumQuizQuestions,
  questionBankEndpoint,
  questionLevels,
} from './questionBankDefinitions.js';
import { QuestionBankEditor } from './QuestionBankEditor.jsx';
import { QuestionBankFilters } from './QuestionBankFilters.jsx';
import { QuestionBankPagination } from './QuestionBankPagination.jsx';
import { useQuestionBank } from './useQuestionBank.js';

const normalizeQuestionBankId = id =>
  id.replace(/^(\w{8})(\w{4})(\w{4})(\w{4})(\w{12})$/, '$1-$2-$3-$4-$5');

export function QuizComposer({
  accountId,
  busy,
  currentQuiz,
  defaultTitle = '',
  onSave,
}) {
  const bank = useQuestionBank(accountId);
  const [title, setTitle] = useState(currentQuiz?.prompt ?? defaultTitle);
  const [questions, setQuestions] = useState(
    () =>
      currentQuiz?.questions.map(row => ({
        ...row,
        id: normalizeQuestionBankId(row.id),
      })) ?? []
  );
  const originalIds = new Set(
    currentQuiz?.questions.map(row => normalizeQuestionBankId(row.id))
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
  const room = maximumQuizQuestions - questions.length;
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
      const data = await requestApi(
        `${questionBankEndpoint}/select`,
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
      const row = await requestApi(questionBankEndpoint, draft, accountId);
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
        <QuestionBankEditor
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
      <QuestionBankFilters bank={bank} />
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
      <QuestionBankPagination bank={bank} />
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
