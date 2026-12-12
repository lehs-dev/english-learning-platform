import { useEffect, useId, useRef } from 'react';
import { Button } from '../StudyControls.jsx';

export function TextAnswer({
  practice,
  submitLabel,
  submit,
  typing,
  expected,
  canShowHint,
  hintVisible,
  toggleHint,
}) {
  const { item, answer, busy, graded, next, draft, saveDraft } = practice;
  const hintId = useId();
  const answerHelpId = useId();
  const answerInput = useRef(null);
  const answerSubmit = useRef(null);
  const restoreAnswerFocus = useRef(false);
  const canSubmitText = !busy && (Boolean(graded) || Boolean(answer.trim()));

  useEffect(() => {
    if (!restoreAnswerFocus.current || busy) return;
    restoreAnswerFocus.current = false;
    const control = graded ? answerSubmit.current : answerInput.current;
    control?.focus({ preventScroll: true });
  }, [busy, item.id, graded]);

  function handleAnswerEnter(event) {
    if (
      event.key !== 'Enter' ||
      event.shiftKey ||
      event.altKey ||
      event.ctrlKey ||
      event.metaKey ||
      event.nativeEvent.isComposing ||
      event.nativeEvent.keyCode === 229
    )
      return;
    event.preventDefault();
    if (!canSubmitText || event.repeat) return;
    restoreAnswerFocus.current = true;
    event.currentTarget.form.requestSubmit();
  }

  return (
    <form
      onSubmit={event => {
        event.preventDefault();
        if (!canSubmitText) return;
        if (graded) next();
        else submit(answer);
      }}
    >
      <label className="study-label">
        Đáp án của bạn
        <textarea
          ref={answerInput}
          rows={2}
          aria-label="Đáp án của bạn"
          value={graded?.value ?? answer}
          disabled={Boolean(graded)}
          maxLength={2000}
          placeholder={typing ? 'Gõ câu tiếng Anh…' : 'Nhập đáp án…'}
          aria-describedby={typing && !graded ? answerHelpId : undefined}
          autoCapitalize="none"
          spellCheck={false}
          enterKeyHint="go"
          onKeyDown={handleAnswerEnter}
          onChange={event => draft(event.target.value)}
          onBlur={saveDraft}
        />
      </label>
      {typing && !graded && (
        <small
          id={answerHelpId}
          className="study-answer-help"
        >
          Có thể bỏ dấu câu cuối.
        </small>
      )}
      {!graded && canShowHint && (
        <div
          id={hintId}
          className="study-hint"
          hidden={!hintVisible}
        >
          <strong>{expected}</strong>
          <small>Câu này sẽ không được cộng điểm.</small>
        </div>
      )}
      <div className="study-actions">
        {!graded && (
          <>
            {canShowHint && (
              <Button
                className="btn study-button study-hint-toggle"
                onClick={toggleHint}
                disabled={busy}
                aria-label={
                  hintVisible ? 'Ẩn đáp án hỗ trợ' : 'Hiện đáp án hỗ trợ'
                }
                aria-expanded={hintVisible}
                aria-controls={hintId}
                title={hintVisible ? 'Ẩn đáp án hỗ trợ' : 'Hiện đáp án hỗ trợ'}
              >
                <span aria-hidden="true">💡</span>
              </Button>
            )}
            <Button
              disabled={busy}
              onClick={() => submit('', true)}
            >
              Bỏ qua
            </Button>
          </>
        )}
        <button
          ref={answerSubmit}
          type="submit"
          className="btn study-button study-primary"
          disabled={!canSubmitText}
          onClick={event => {
            if (event.detail === 0) restoreAnswerFocus.current = true;
          }}
        >
          <kbd aria-hidden="true">Enter</kbd>
          {submitLabel}
        </button>
      </div>
    </form>
  );
}
