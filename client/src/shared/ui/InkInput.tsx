import {
  useLayoutEffect,
  useRef,
  useState,
  type ComponentPropsWithoutRef,
  type RefObject,
} from 'react';
import { canPaint, spelling, type Ink } from '../formatting/spelling';

type Props = Omit<ComponentPropsWithoutRef<'input'>, 'value'> & {
  value: string;
  sample?: string | null;
  fieldRef?: RefObject<HTMLInputElement>;
};
type Stroke = { at: number; erase: boolean; serial: number };

function Letters({
  text,
  marks,
  stroke,
}: {
  text: string;
  marks?: Ink[];
  stroke?: Stroke;
}) {
  return (
    <>
      {text.split('').map((letter, i) => (
        <span
          key={i + letter}
          data-ink={marks?.[i]}
          data-stroke={stroke?.at === i && !stroke.erase ? 'write' : undefined}
        >
          {stroke?.erase && stroke.at === i && (
            <i
              key={stroke.serial}
              className="ink-erase"
            />
          )}
          {letter}
        </span>
      ))}
      {marks?.[text.length] === 'gap' && <span data-ink="gap" />}
    </>
  );
}

export function MarkedAnswer({
  text,
  sample,
}: {
  text: string;
  sample: string;
}) {
  const comparison = spelling(text, sample, true);
  if (!comparison) return <>{text}</>;
  return (
    <span className="marked-answer">
      <Letters
        text={text}
        marks={comparison.marks}
      />
    </span>
  );
}

// Keep selection, mobile keyboard, caret, paste and IME on a real input.
// The letter layer is decorative, never a second editable control.
export function InkInput({
  value,
  sample,
  fieldRef,
  onChange,
  onCompositionStart,
  onCompositionEnd,
  ...props
}: Props) {
  const local = useRef<HTMLInputElement>(null);
  const field = fieldRef ?? local;
  const [composing, compose] = useState(false);
  const clip = useRef<HTMLSpanElement>(null);
  const [stroke, paint] = useState<Stroke>();
  const eligible = !!value && !composing && canPaint(value);
  function sync() {
    if (clip.current && field.current)
      clip.current.scrollLeft = field.current.scrollLeft;
  }
  useLayoutEffect(sync, [value, eligible]);
  const painted = eligible;
  const comparison = painted ? spelling(value, sample) : undefined;
  return (
    <span
      className="ink-field"
      data-painted={painted}
      data-tone={
        comparison?.range
          ? 'revise'
          : comparison?.complete
            ? 'match'
            : undefined
      }
    >
      <input
        autoCapitalize="off"
        autoComplete="off"
        autoCorrect="off"
        spellCheck={false}
        {...props}
        value={value}
        ref={field}
        onScroll={sync}
        onChange={e => {
          const { value: next, selectionStart } = e.currentTarget;
          const erase = next.length < value.length;
          const at = (selectionStart ?? next.length) - Number(!erase);
          paint(s => ({ at, erase, serial: (s?.serial ?? 0) + 1 }));
          onChange?.(e);
        }}
        onCompositionStart={e => {
          compose(true);
          onCompositionStart?.(e);
        }}
        onCompositionEnd={e => {
          compose(false);
          onCompositionEnd?.(e);
        }}
      />
      {painted && (
        <span
          ref={clip}
          className="ink-clip"
          aria-hidden="true"
        >
          <span className="ink-line">
            <Letters
              text={value}
              marks={comparison?.marks}
              stroke={stroke}
            />
            {stroke?.erase && stroke.at === value.length && (
              <span
                key={stroke.serial}
                className="ink-erase"
              />
            )}
          </span>
        </span>
      )}
    </span>
  );
}
