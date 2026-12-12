import { Button } from '../../../../shared/ui/Button.jsx';
import { StudyMaterialTextField } from './StudyMaterialFields.jsx';
import { createEmptyMaterialPair } from './studyMaterialDefinitions.js';

export function StudyMaterialPairEditor({
  module,
  video,
  pairs,
  disabled,
  onChange,
}) {
  const pronunciation = module === 'Pronunciation';
  const legend = {
    Typing: 'Cặp câu',
    Reading: 'Nội dung song ngữ',
    Pronunciation: 'Từ luyện âm',
    Video: 'Lời thoại video',
  }[module];
  return (
    <fieldset disabled={disabled}>
      <legend>{legend}</legend>
      {module === 'Video' && !video && (
        <p>Chọn video có sẵn để tải các đoạn thoại.</p>
      )}
      {pairs.map((pair, index) => {
        const cue = video?.cues[index];
        const update = (key, value) =>
          onChange(
            pairs.map((entry, i) =>
              i === index ? { ...entry, [key]: value } : entry
            )
          );
        return (
          <fieldset
            key={index}
            className="material-editor-entry"
          >
            <legend>
              {cue
                ? `Đoạn ${index + 1} · ${cue.start}–${cue.end} giây`
                : `Mục ${index + 1}`}
            </legend>
            <div className="material-fields">
              <StudyMaterialTextField
                label={pronunciation ? 'Từ mẫu' : 'Tiếng Anh'}
                value={pair.en}
                maxLength={2000}
                multiline={!pronunciation}
                onChange={value => update('en', value)}
              />
              <StudyMaterialTextField
                label={
                  pronunciation
                    ? 'Từ đối chiếu (tùy chọn)'
                    : 'Bản dịch tiếng Việt'
                }
                value={pair.vi}
                maxLength={2000}
                multiline={!pronunciation}
                onChange={value => update('vi', value)}
              />
            </div>
            {!pronunciation && (
              <details>
                <summary>Cách viết khác được chấp nhận</summary>
                <StudyMaterialTextField
                  label="Đáp án khác (mỗi dòng một đáp án)"
                  value={pair.alternates?.join('\n')}
                  maxLength={4000}
                  multiline
                  onChange={value => update('alternates', value.split('\n'))}
                />
              </details>
            )}
            {module !== 'Video' && (
              <Button
                onClick={() => onChange(pairs.filter((_, i) => i !== index))}
              >
                Bỏ mục {index + 1}
              </Button>
            )}
          </fieldset>
        );
      })}
      {module !== 'Video' && (
        <Button
          disabled={pairs.length >= 40}
          onClick={() => onChange([...pairs, createEmptyMaterialPair()])}
        >
          Thêm mục
        </Button>
      )}
    </fieldset>
  );
}
