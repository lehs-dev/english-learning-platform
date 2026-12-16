import { Button } from '../../../../shared/ui/Button.jsx';
import { StudyMaterialTextField } from './StudyMaterialFields.jsx';
import { createEmptyMaterialQuestion } from './studyMaterialDefinitions.js';

export function StudyMaterialQuestionEditor({
  module,
  questions,
  disabled,
  onChange,
}) {
  return (
    <fieldset disabled={disabled}>
      <legend>
        {module === 'Reading' ? 'Câu hỏi đọc hiểu' : 'Câu hỏi luyện tập'}
      </legend>
      {module === 'Grammar' && (
        <p>
          Dùng một chỗ trống <kbd>___</kbd> trong đề nếu muốn câu xuất hiện ở
          chế độ Điền từ.
        </p>
      )}
      {questions.map((question, index) => {
        const update = patch =>
          onChange(
            questions.map((entry, i) =>
              i === index ? { ...entry, ...patch } : entry
            )
          );
        return (
          <fieldset
            key={index}
            className="material-editor-entry"
          >
            <legend>Câu {index + 1}</legend>
            <StudyMaterialTextField
              label="Đề bài"
              value={question.prompt}
              maxLength={1000}
              onChange={value => update({ prompt: value })}
            />
            {question.options.map((option, position) => (
              <div
                className="material-option"
                key={position}
              >
                <StudyMaterialTextField
                  label={'Phương án ' + (position + 1)}
                  value={option}
                  maxLength={500}
                  onChange={value =>
                    update({
                      options: question.options.map((old, i) =>
                        i === position ? value : old
                      ),
                      correct:
                        option && option === question.correct
                          ? value
                          : question.correct,
                    })
                  }
                />
                <label>
                  <input
                    type="radio"
                    name={'correct-' + index}
                    checked={Boolean(option && question.correct === option)}
                    disabled={!option.trim()}
                    onChange={() => update({ correct: option })}
                  />{' '}
                  Đáp án đúng
                </label>
                <Button
                  aria-label={'Bỏ phương án ' + (position + 1)}
                  disabled={question.options.length <= 2}
                  onClick={() =>
                    update({
                      options: question.options.filter(
                        (_, i) => i !== position
                      ),
                      correct:
                        question.correct === option ? '' : question.correct,
                    })
                  }
                >
                  Bỏ
                </Button>
              </div>
            ))}
            <Button
              disabled={question.options.length >= 6}
              onClick={() => update({ options: [...question.options, ''] })}
            >
              Thêm phương án
            </Button>
            <StudyMaterialTextField
              label="Giải thích"
              value={question.explanation}
              maxLength={1500}
              multiline
              onChange={value => update({ explanation: value })}
            />
            <Button
              onClick={() => onChange(questions.filter((_, i) => i !== index))}
            >
              Bỏ câu {index + 1}
            </Button>
          </fieldset>
        );
      })}
      <Button
        disabled={questions.length >= 40}
        onClick={() => onChange([...questions, createEmptyMaterialQuestion()])}
      >
        Thêm câu hỏi
      </Button>
    </fieldset>
  );
}
