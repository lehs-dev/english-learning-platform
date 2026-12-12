import { useState } from 'react';
import { Runner } from './Runner.jsx';

export function useStudyMode(ctx, fallback) {
  const key = 'estudy:study-mode:' + ctx.data.id + ':' + ctx.parts.join('/');
  const [selection, setSelection] = useState(null);
  const mode =
    selection?.key === key
      ? selection.mode
      : sessionStorage.getItem(key) || fallback;
  return [
    mode,
    value => {
      sessionStorage.setItem(key, value);
      setSelection({ key, mode: value });
    },
  ];
}

export function ModePicker({
  modes,
  mode,
  setMode,
  disabled,
  label = 'Chế độ luyện',
}) {
  return (
    <div
      className="study-modes"
      role="group"
      aria-label={label}
    >
      {modes.map(([value, title]) => (
        <button
          key={value}
          type="button"
          aria-pressed={value === mode}
          disabled={disabled}
          onClick={() => setMode(value)}
        >
          {title}
        </button>
      ))}
    </div>
  );
}
export const practiceModes = {
  Typing: [
    ['translate', 'Dịch sang Anh'],
    ['copy', 'Gõ lại'],
    ['listen', 'Nghe chép'],
  ],
  Grammar: [
    ['choice', 'Trắc nghiệm'],
    ['fill', 'Điền từ'],
  ],
  Reading: [
    ['read', 'Xác nhận đã đọc'],
    ['comprehension', 'Đọc hiểu'],
    ['translate', 'Dịch sang Anh'],
  ],
  Pronunciation: [
    ['imitate', 'Nghe & nhại'],
    ['contrast', 'Phân biệt từ'],
  ],
  Video: [
    ['dictation', 'Nghe chép'],
    ['shadowing', 'Nghe & nhại'],
    ['quiz', 'Chọn nghĩa'],
    ['translate', 'Dịch'],
  ],
};

export function MaterialModes({ material, mode, setMode }) {
  const modes = practiceModes[material.module].filter(([key]) =>
    material.modes.includes(key)
  );
  return modes.length > 1 && <ModePicker {...{ modes, mode, setMode }} />;
}

export function MaterialRunner({ material, mode, ...props }) {
  const { id, title, module, level, practice } = material;
  const preview = practice?.[mode];
  return (
    <Runner
      key={id + ':' + mode}
      activity={{
        id,
        title,
        module,
        level,
        mode,
        items: [],
        preview,
        resumeOnly: !preview,
      }}
      {...props}
    />
  );
}

export function availableMode(material, mode) {
  return material.modes.includes(mode) ? mode : material.modes[0];
}
