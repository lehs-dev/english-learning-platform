import { useId, useState } from 'react';
import { Button } from '../../../../shared/ui/Button.jsx';
import {
  questionLevels,
  questionOptionLabels,
} from './questionBankDefinitions.js';

export function QuestionBankEditor({ row, busy, onSave, onCancel }) {
  const [prompt, setPrompt] = useState(row?.prompt ?? '');
  const [level, setLevel] = useState(
    questionLevels.includes(row?.level) ? row.level : ''
  );
  const [options, setOptions] = useState(() =>
    questionOptionLabels.map((_, index) => row?.options?.[index] ?? '')
  );
  const [correctIndex, setCorrectIndex] = useState(
    questionOptionLabels[row?.correctIndex] ? row.correctIndex : null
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
              aria-label={`Đáp án đúng ${questionOptionLabels[index]}`}
              checked={correctIndex === index}
              onChange={() => setCorrectIndex(index)}
            />
            <label>
              {questionOptionLabels[index]}
              <input
                required
                maxLength={600}
                aria-label={`Lựa chọn ${questionOptionLabels[index]}`}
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
