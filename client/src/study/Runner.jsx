import React, { useEffect, useId, useLayoutEffect, useRef, useState } from 'react';
import { start, update } from './store.js';
import { answerDiff } from './model.js';
import { speak } from './speech.js';
import { Recorder } from './Recorder.jsx';
import { StudyHistory, StudyXp } from './StudyHistory.jsx';
import { useRemote } from '../academic';
import { ConfirmAction } from '../v6/ui';
import { FlashCardRound } from './VocabularyFlashCard.jsx';
export const Button = ({ primary = false, children, ...p }) =>
  <button type="button" className={'btn study-button' + (primary ? ' study-primary' : '')} {...p}>
    {children}
  </button>;
export const Link = ({ to, children, ...p }) =>
  <a className="btn study-button" href={'#' + to} {...p}>
    {children}
  </a>;
export { speak } from './speech.js';

export function AudioButton({
  text,
  data,
  notify,
  children = '🔊 Nghe mẫu',
  rate = 1,
  onEnd,
  iconOnly = false,
  ...buttonProps
}) {
  const stop = useRef(null);
  const [error, setError] = useState('');
  useEffect(() => {
    setError('');
    return () => stop.current?.();
  }, [text, data.accent, rate]);
  return <>
    <Button
      {...buttonProps}
      aria-label={error && iconOnly ? 'Thử phát lại' : buttonProps['aria-label']}
      onClick={() => {
        setError('');
        stop.current = speak(
          text,
          data.accent,
          rate,
          message => {
            setError(message);
            notify?.(message);
          },
          onEnd
        );
      }}
    >
      {error && !iconOnly ? '🔊 Thử phát lại' : children}
    </Button>
    {error &&
      <small className={iconOnly ? 'study-sr-only' : undefined} role="alert">
        {error}
      </small>
    }
  </>;
}

export function Runner({
  activity,
  ctx,
  back,
  onPlay,
  onComplete,
  onTestState,
  flashCards,
  onSessionHeadingChange
}) {
  const { data, patch, notify, openDictionary, refresh } = ctx;
  const history = data.sessions || [];
  const videoTest = activity.module === 'Video';
  const sameActivity = entry => entry.activityId === activity.id && entry.mode === activity.mode;
  const activeRetry = history.find(
    entry =>
      entry.isRetry &&
      entry.activityId.startsWith(activity.id + ':retry:') &&
      entry.mode === activity.mode &&
      entry.status === 'InProgress'
  );
  const [s, S] = useState(null),
    [error, E] = useState(''),
    [flip, F] = useState(false),
    [rate, Rate] = useState(1);
  const [answer, A] = useState(''),
    [busy, B] = useState(false);
  const [restart, setRestart] = useState(null);
  const [hintOpen, setHintOpen] = useState(false);
  const hintId = useId();
  const answerHelpId = useId();
  const [selectedIntent, I] = useState(
    () => history.find(entry => sameActivity(entry) && entry.status === 'InProgress')?.intent ?? 'Study'
  );
  const activeVideoTest =
    videoTest &&
    history.some(entry => sameActivity(entry) && entry.status === 'InProgress' && entry.intent === 'Test');
  const intent = activeVideoTest ? 'Test' : selectedIntent;
  const [heard, setHeard] = useState('');
  const speechRequired =
    (activity.module === 'Typing' && activity.mode === 'listen') ||
    (activity.module === 'Pronunciation' && activity.mode === 'contrast') ||
    (videoTest && (activity.mode === 'dictation' || activity.mode === 'quiz'));
  const pending = useRef(false);
  const startedFlash = useRef(false);
  const sessionRef = useRef(null);
  const draftWrite = useRef(Promise.resolve());
  const answerInput = useRef(null);
  const answerSubmit = useRef(null);
  const restoreAnswerFocus = useRef(false);
  const active = history.find(x => sameActivity(x) && x.intent === intent && x.status === 'InProgress');
  const item = s?.items[s.index],
    graded = item && s.answers[item.id],
    r = s?.result;
  const writtenAnswer = item?.type === 'text';
  const typing = activity.module === 'Typing';
  const completedDetail = useRemote(s?.status === 'Completed' ? '/demo/history/' + s.id : null, data.id);
  const preview = active?.items[active.index] ?? activity.preview?.sample ?? activity.items[0];
  const itemCount = activity.preview?.count ?? activity.items.length;
  const displayedSession = s ?? active ?? (activity.resumeOnly ? activeRetry : null);
  const sessionTitle = displayedSession?.title;
  const sessionItemCount = displayedSession?.items.length;
  const title = sessionTitle ?? activity.title;
  const isScored =
    activity.preview?.scored ?? activity.items.some(i => i.type === 'choice' || i.type === 'text');
  const sample = item ?? preview;
  const sampleKey = sample && JSON.stringify([sample.id, sample.cue ?? sample.audio, data.accent]);
  const audioBlocked = speechRequired && heard !== sampleKey;
  const expected = item?.type === 'choice' ? item.correct : item?.accepted?.[0];
  const draftKey = item &&('estudy:study-draft:' + data.id + ':' + s.id + ':' + item.id);

  useLayoutEffect(() => {
    onSessionHeadingChange?.(
      sessionTitle
        ? {
            activityId: activity.id,
            mode: activity.mode,
            title: sessionTitle,
            itemCount: sessionItemCount,
   }
        : null
    );
  }, [onSessionHeadingChange, activity.id, activity.mode, sessionTitle, sessionItemCount]);

  useEffect(() => {
    if (!item) return;
    A(sessionStorage.getItem(draftKey) ?? s.drafts[item.id] ?? '');
    F(false);
    setHintOpen(false);
  }, [draftKey]);

  useEffect(() => {
    if (!restoreAnswerFocus.current || busy) return;
    restoreAnswerFocus.current = false;
    const control = graded ? answerSubmit.current : answerInput.current;
    control?.focus({ preventScroll: true });
  }, [busy, draftKey, graded]);

  useEffect(() => {
    if (!flashCards || startedFlash.current || (!activity.items.length && !active)) return;
    startedFlash.current = true;
    begin();
  }, [flashCards, activity.items.length, active]);

  async function request(act) {
    if (pending.current) return null;
    pending.current = true;
    B(true);
    E('');
    try {
      await draftWrite.current;
      return await act()
    } catch (e) {
      E(e.message);
      if (e.code === 'academic.session_changed') {
        show(null);
        await refresh().catch(() => {})
      }
      return null;
    } finally {
      pending.current = false;
      B(false)
    }
  }

  function show(session) {
    sessionRef.current = session;
    S(session);
    if (session) onTestState?.(session.intent === 'Test' && session.status === 'InProgress');
  }
  async function write(session, action, p = {}) {
    const input = { ...p, expectedRevision: session.revision };
    const key = JSON.stringify([session.id, action, input]);
    const storageKey = 'estudy:study-request:' + data.id + ':' + session.id;
    const saved = JSON.parse(sessionStorage.getItem(storageKey) || 'null');
    const requestKey = saved?.key === key ? saved.requestKey : crypto.randomUUID();
    sessionStorage.setItem(storageKey, JSON.stringify({ key, requestKey }));
    const result = await update(data.id, session.id, action, { ...input, requestKey });
    sessionStorage.removeItem(storageKey);
    return result;
  }
  function begin(resume = true, retrySessionId) {
    return request(async () => {
      const openingTest = intent === 'Test' && !retrySessionId;
      if (openingTest) onTestState?.(true);
      let session;
      try {
        session = await start(data.id, activity, intent, resume, retrySessionId);
        if (session.pausedAt) session = (await write(session, 'resume')).session;
        show(session);
        await refresh();
      } catch (error) {
        if (openingTest && !session) onTestState?.(false);
        throw error;
      }
    });
  }
  function resumeRetry(session) {
    request(async () => {
      if (session.pausedAt) session = (await write(session, 'resume')).session;
      show(session);
      await refresh();
    });
  }
  function restartSession() {
    if (!restart) return;
    return request(async () => {
      await write(restart, 'abandon');
      setRestart(null);
      try {
        show(await start(data.id, activity, restart.intent, false));
      } finally {
        await refresh().catch(() => {});
      }
    });
  }
  function command(action, p = {}) {
    return request(async () => {
      const out = await write(sessionRef.current, action, p);
      show(out.session);
      if (action === 'answer' || action === 'answer-next') {
        sessionStorage.removeItem(draftKey);
        if (item.type === 'rating') {
          await refresh();
          if (out.xpGranted) notify('Ôn từ đến hạn · +' + out.xpGranted + ' XP');
        }
      }
      if (out.session.status === 'Completed') {
        await refresh();
        notify(out.xpGranted ? 'Hoàn thành · +' + out.xpGranted + ' XP' : 'Đã lưu kết quả');
        onComplete?.(out.session);
      }
      return out;
    });
  }
  function draft(value) {
    A(value);
    sessionStorage.setItem(draftKey, value)
  }
  function saveDraft() {
    if (!item || graded || pending.current || answer === (s.drafts[item.id] ?? '') || s.pausedAt) return;
    draftWrite.current = draftWrite.current
      .then(async () => {
        const out = await write(sessionRef.current, 'draft', { itemId: item.id, value: answer });
        show(out.session);
      })
      .catch(e => E(e.message));
  }
  function pause() {
    return request(async () => {
      await write(sessionRef.current, 'pause', graded ? {} : { itemId: item.id, value: answer });
      await refresh();
      show(null);
      return true;
    });
  }
  function cancelTest(session) {
    request(async () => {
      await write(session, 'abandon');
      show(null);
      onTestState?.(false);
      await refresh();
    });
  }
  function audioSample() {
    if (onPlay && sample?.cue != null)
      return <Button onClick={() => onPlay(sample.cue, rate, () => setHeard(sampleKey))}>
        🔊 Phát đoạn video
      </Button>;
    return <AudioButton
      key={sampleKey}
      text={sample?.audio}
      data={data}
      rate={rate}
      onEnd={() => setHeard(sampleKey)}
    />;
  }
  function submit(value, skip = false) {
    if (!item || graded || busy || audioBlocked && !skip) return;
    return command(s.intent === 'Test' ? 'answer-next' : 'answer', { itemId: item.id, value, skip });
  }
  function next() {
    if (graded) return advance(s);
  }
  function advance(session) {
    const missing = session.items.findIndex((i, n) => n > session.index && !session.answers[i.id]);
    const other = session.items.findIndex((i, n) => n !== session.index && !session.answers[i.id]);
    return missing >= 0 || other >= 0
      ? command('move', { index: missing >= 0 ? missing : other })
      : command('finish');
  }

  async function markFlash(value) {
    if (!item || graded || busy) return;
    const result = await command('answer', { itemId: item.id, value });
    if (result?.session.status === 'InProgress') await advance(result.session);
  }

  function saveWord() {
    patch(previous => ({ saved: [...new Set([...previous.saved, item.word])] }))
      .then(() => notify('Đã lưu từ'))
      .catch(() => {});
  }

  const errorView = error &&
    <p role="alert" className="study-error">
      {error}
    </p>;
  if (flashCards) {
    if (!s || s.status === 'Abandoned')
      return <section className="study-card vocab-focus-loading">
        <h1>{activity.title}</h1>
        {activity.items.length || active ?
          <Button primary disabled={busy} onClick={() => begin()}>
            {busy ? 'Đang mở flashcard…' : 'Mở flashcard'}
          </Button>
         :
          <p className="muted">
            {activity.mode === 'review' ? 'Bạn đã ôn hết các từ đến hạn.' : 'Lượt này chưa có từ để học.'}
          </p>
        }
        {back && <Link to={back}>← Về bộ từ</Link>}
        {errorView}
      </section>;
    if (s.status === 'Completed')
      return <section className="study-card vocab-focus-loading vocab-focus-result">
        <span className="study-tag">{flashCards.label}</span>
        <h1>{activity.mode === 'review' ? 'Đã hoàn thành lượt ôn' : 'Đã hoàn thành lượt học'}</h1>
        <p>
          Bạn đã {activity.mode === 'review' ? 'ôn' : 'học'} {s.result.answered}/{s.result.totalItems} thẻ
          trong bộ {activity.title}.
        </p>
        {completedDetail.value &&
          <StudyXp awards={completedDetail.value.xpAwards} reason={completedDetail.value.xpReason} />
        }
        <div className="study-actions">
          {back && <Link to={back}>← Về bộ từ</Link>}
          {flashCards.next &&
            <Link to={flashCards.next} className="btn study-primary">
              Học lượt tiếp
            </Link>
          }
          {activity.mode === 'review' && activity.items.length > 0 &&
            <Button primary disabled={busy} onClick={() => begin()}>
              Ôn lượt tiếp
            </Button>
          }
        </div>
        {errorView}
      </section>;
    return <FlashCardRound
      title={activity.title}
      label={flashCards.label}
      session={s}
      item={item}
      word={flashCards.words.find(word => word.id === item.id)}
      graded={graded}
      busy={busy}
      audio={
        item.audio &&
          <AudioButton
            key={item.id}
            text={item.audio}
            data={data}
            notify={notify}
            iconOnly
            className="btn vocab-card-audio"
            aria-label="Nghe phát âm"
          >
            <svg
              viewBox="0 0 24 24"
              fill="none"
              stroke="currentColor"
              strokeWidth="1.8"
              strokeLinecap="round"
              strokeLinejoin="round"
              aria-hidden="true"
            >
              <path d="M11 5 6 9H3v6h3l5 4V5Zm4 4a4 4 0 0 1 0 6m3-9a8 8 0 0 1 0 12" />
            </svg>
          </AudioButton>
      }
      saved={data.saved.includes(item.word)}
      onSave={saveWord}
      onMark={markFlash}
      onContinue={next}
      onDefer={() => advance(s)}
      onPause={async () => {
        if (await pause() && back) location.hash = back;
      }}
      error={errorView}
    />;
  }
  const submitLabel = graded
    ? 'Tiếp tục →'
    : s?.intent === 'Test'
      ?(r.answered === r.totalItems - 1
        ? 'Nộp bài'
        : 'Tiếp tục →'): 'Kiểm tra';
  if (!itemCount && !active && !activeRetry && !s)
    return <p className="study-empty">Chưa có học liệu phù hợp. Hãy chọn bài khác.</p>;
  if (!s)
    return <>
      <section className="study-card study-setup">
        <div className="study-between">
          <div>
            <span className="study-kicker">PHIÊN LUYỆN TẬP</span>
            <h2>{title}</h2>
            <p className="muted">
              {sessionItemCount ?? itemCount} mục · {activity.level || 'Luyện tập cá nhân'} · Lưu tự động
              theo tài khoản
            </p>
          </div>
          <div className="study-actions">
            {activity.mode !== 'review' &&
              <label>Hình thức <select
                  value={intent}
                  disabled={busy || activeVideoTest || activity.resumeOnly}
                  onChange={e => I(e.target.value)}
                >
                  <option value="Study">Học</option>
                  <option value="Practice">Luyện tập</option>
                  {activity.mode !== 'copy' && (isScored || intent === 'Test') &&
                    <option value="Test">Kiểm tra</option>
                  }
                </select>
              </label>
            }
            {(!activity.resumeOnly || active) &&
              <Button primary disabled={busy || audioBlocked} onClick={() => begin()}>
                {active ? 'Tiếp tục phiên đang học' : 'Bắt đầu luyện →'}
              </Button>
            }
          </div>
        </div>
        {activity.resumeOnly && <p>Chế độ này chỉ mở để tiếp tục phiên đã bắt đầu.</p>}
        {speechRequired && sample &&
          <div className="study-actions">
            {audioSample()}
            <small>Nghe mẫu trước khi {active ? 'tiếp tục' : 'bắt đầu'} bài luyện.</small>
            {back && <Link to={back}>Chọn bài khác</Link>}
          </div>
        }
        {activeRetry &&
          <div className="study-actions">
            <Button disabled={busy} onClick={() => resumeRetry(activeRetry)}>
              Tiếp tục lượt ôn
            </Button>
            <small>
              Đã trả lời {Object.keys(activeRetry.answers).length}/{activeRetry.items.length}
            </small>
          </div>
        }
        {!active &&
          history.some(entry => entry.activityId === activity.id && entry.status === 'InProgress') &&
            <p>Có phiên đang học ở hình thức hoặc chế độ khác. Đổi lại lựa chọn để tiếp tục.</p>
          }
        {active &&
          <p>
            Đã trả lời {Object.keys(active.answers).length}/{active.items.length}. {!activity.resumeOnly &&
              <Button
                disabled={busy || audioBlocked}
                onClick={() => {
                  E('');
                  setRestart(active)
                }}
              >
                Bắt đầu lại
              </Button>
            }
            {videoTest && active.intent === 'Test' &&
              <Button disabled={busy} onClick={() => cancelTest(active)}>
                Hủy bài kiểm tra
              </Button>
            }
          </p>
        }
        {activity.mode === 'translate' &&
          <p>
            Điểm dựa trên các bản dịch tham chiếu. Các cách diễn đạt ngoài danh sách có thể chưa được chấp
            nhận.
          </p>
        }
        {!restart && errorView}
      </section>
      <StudyHistory accountId={data.id} activity={activity.id} mode={activity.mode} hideWhenEmpty />
      {restart &&
        <ConfirmAction
          title="Bắt đầu lại bài luyện"
          message="Lượt đang làm sẽ dừng và bạn sẽ bắt đầu một lượt mới."
          confirmLabel="Bắt đầu lượt mới"
          {...{ busy, error }}
          close={() => setRestart(null)}
          onConfirm={restartSession}
        />
      }
    </>;
  if (s.status === 'Abandoned')
    return <section className="study-card">
      <p>Phiên đã dừng.</p>
      <Button onClick={() => S(null)}>Về thiết lập</Button>
    </section>;
  if (s.status === 'Completed')
    return <section className="study-card study-result">
      <span className="study-kicker">ĐÃ LƯU KẾT QUẢ</span>
      <h2>{s.result.percent === null ? 'Bạn đã hoàn thành!' : `Kết quả ${s.result.percent}%`}</h2>
      <p>
        {s.result.percent === null ?
          `${s.result.answered} mục tự xác nhận/ôn nhớ, không tính điểm tự động.`
         :
          <>
            Đạt {s.result.earned}/{s.result.total} điểm
            {s.result.assisted > 0 && ` · ${s.result.assisted} câu đã xem đáp án`}
          </>
        }
      </p>
      <div className="study-actions">
        <Button
          primary
          onClick={() => {
            S(null)
          }}
        >
          Luyện lại
        </Button>
        {s.result.missedIds.length > 0 && !s.isRetry &&
          <Button disabled={busy} onClick={() => begin(false, s.id)}>
            Ôn {s.result.missedIds.length} câu chưa đạt điểm
          </Button>
        }
        {back && <Link to={back}>Về danh sách</Link>}
      </div>
      {errorView}
      {completedDetail.value &&
        <StudyXp awards={completedDetail.value.xpAwards} reason={completedDetail.value.xpReason} />
      }
      {completedDetail.error &&
        <p role="alert">
          {completedDetail.error} <Button onClick={() => completedDetail.reload().catch(() => {})}>Tải lại XP</Button>
        </p>
      }
      <StudyHistory accountId={data.id} activity={activity.id} mode={activity.mode} hideWhenEmpty />
      <h3>Chi tiết từng câu</h3>
      {s.items.map(i => {
        const response = s.answers[i.id];
        return <details key={i.id} className="study-review">
          <summary>
            {response?.correct === true ? '✓' : response?.correct === false ? '○' : '•'} {i.prompt}
          </summary>
          <p>Bạn trả lời: {response?.value || '(Bỏ qua)'}</p>
          {response?.assisted &&
            <p>{response.correct ? 'Đúng · ' : ''}Đã xem đáp án hỗ trợ · 0 điểm</p>
          }
          {i.reference && <p>{i.reference}</p>}
          {i.correct && <p>Đáp án: {i.correct}</p>}
          {i.accepted && <p>Đáp án tham chiếu: {i.accepted.join(' / ')}</p>}
          {i.explanation && <small>{i.explanation}</small>}
        </details>;
      })}
    </section>;
  const usedHint = Boolean(s.hints[item.id]);
  const hintVisible = usedHint && hintOpen;
  const canShowHint = (!speechRequired || videoTest) && s.intent !== 'Test';
  const showCard = (item.type === 'confirm' || item.type === 'rating') && item.back;
  const canSubmitText = !busy && (Boolean(graded) || Boolean(answer.trim()));

  async function toggleHint() {
    if (usedHint) {
      setHintOpen(visible => !visible);
      return;
    }
    const response = await command('hint', { itemId: item.id });
    if (response?.session.hints[item.id]) setHintOpen(true);
  }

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

  const questionAndAnswer =
    <>
      <div className="study-prompt" key={item.id}>
        <h3>{item.prompt}</h3>
        {item.ipa && <p>{item.ipa}</p>}
        {(item.audio || onPlay && item.cue != null) &&
          (activity.mode !== 'translate' || s.intent !== 'Test' && (hintVisible || graded)) &&
            <div className="study-actions">
              {audioSample()}
              <label className="study-rate">Tốc độ <select value={rate} onChange={event => Rate(Number(event.target.value))}>
                  <option value={0.75}>0.75×</option>
                  <option value={1}>1×</option>
                  <option value={1.25}>1.25×</option>
                </select>
              </label>
            </div>
          }
        {showCard &&
          <button className="study-flash" onClick={() => F(!flip)}>
            {flip ? item.back : 'Chạm để lật thẻ'}
            <small>{flip ? item.translation : 'Nhớ nghĩa trước khi lật'}</small>
          </button>
        }
        {item.record && <Recorder key={item.id} Button={Button} />}
      </div>
      {audioBlocked && !graded &&
        <div className="study-actions">
          <p role="status">Hãy nghe mẫu trước khi trả lời.</p>
          <Button disabled={busy} onClick={() => submit('', true)}>
            Bỏ qua
          </Button>
        </div>
      }
      {(!audioBlocked || graded) && item.type === 'text' &&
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
          {typing && !graded &&
            <small id={answerHelpId} className="study-answer-help">
              Có thể bỏ dấu câu cuối.
            </small>
          }
          {!graded && canShowHint &&
            <div id={hintId} className="study-hint" hidden={!hintVisible}>
              <strong>{expected}</strong>
              <small>Câu này sẽ không được cộng điểm.</small>
            </div>
          }
          <div className="study-actions">
            {!graded &&
              <>
                {canShowHint &&
                  <Button
                    className="btn study-button study-hint-toggle"
                    onClick={toggleHint}
                    disabled={busy}
                    aria-label={hintVisible ? 'Ẩn đáp án hỗ trợ' : 'Hiện đáp án hỗ trợ'}
                    aria-expanded={hintVisible}
                    aria-controls={hintId}
                    title={hintVisible ? 'Ẩn đáp án hỗ trợ' : 'Hiện đáp án hỗ trợ'}
                  >
                    <span aria-hidden="true">💡</span>
                  </Button>
                }
                <Button disabled={busy} onClick={() => submit('', true)}>
                  Bỏ qua
                </Button>
              </>
            }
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
      }
    </>;

  return <section className="study-card study-runner">
    <div className="study-between">
      <div>
        {!writtenAnswer && <span className="study-kicker">{title}</span>}
        <h2>
          Câu {s.index + 1}/{s.items.length}
        </h2>
      </div>
      <span className="study-tag">
        {r.answered}/{r.totalItems} đã làm{r.percent !== null ? ' · ' + r.earned + ' điểm' : ''}
      </span>
    </div>
    <div
      className="study-progress"
      role="progressbar"
      aria-label="Câu đã làm"
      aria-valuenow={r.answered}
      aria-valuemax={r.totalItems}
    >
      <i style={{ width: r.answered / r.totalItems * 100 + '%' }} />
    </div>
    <div className="study-index" role="group" aria-label="Chọn câu">
      {s.items.map((question, index) =>
        <button
          key={question.id}
          aria-label={'Câu ' + (index + 1)}
          aria-current={index === s.index ? 'step' : undefined}
          className={(index === s.index ? 'current ' : '') + (s.answers[question.id] ? 'answered' : '')}
          disabled={busy}
          onClick={() => command('move', { index })}
        >
          {index + 1}
        </button>
      )}
    </div>
    {writtenAnswer ? <div className="study-typing-stage">{questionAndAnswer}</div> : questionAndAnswer}
    {(!audioBlocked || graded) && item.type === 'choice' &&
      <>
        <div className="study-choices">
          {item.options.map(o =>
            <button
              key={o}
              aria-pressed={(graded?.value ?? answer) === o}
              className={
                (graded && s.intent !== 'Test' && o === item.correct ? 'good ' : '') +
                (graded && s.intent !== 'Test' && o === graded.value && o !== item.correct
                  ? 'bad '
                  : '') +
                (!graded && answer === o ? 'chosen' : '')
              }
              disabled={!!graded}
              onClick={() => draft(o)}
            >
              {o}
            </button>
          )}
        </div>
        <div className="study-actions">
          {!graded &&
            <Button disabled={busy} onClick={() => submit('', true)}>
              Bỏ qua
            </Button>
          }
          <Button
            primary
            disabled={busy || (!graded && !answer)}
            onClick={() => graded ? next() : submit(answer)}
          >
            {submitLabel}
          </Button>
        </div>
      </>
    }
    {item.type === 'confirm' &&
      <Button
        primary
        disabled={busy || showCard && !flip && !graded}
        onClick={() => graded ? next() : submit('confirmed')}
      >
        {graded ? 'Tiếp tục →' : 'Đã học / đã luyện'}
      </Button>
    }
    {item.type === 'rating' &&
      <>
        <p className="muted">Tự đánh giá mức độ nhớ; không phải điểm thi.</p>
        <div className="study-actions">
          {graded ?
            <Button primary disabled={busy} onClick={next}>
              Tiếp tục →
            </Button>
           :
            [
              ['Again', 'Quên · 10 phút'],
              ['Hard', 'Khó'],
              ['Good', 'Nhớ'],
              ['Easy', 'Dễ']
            ].map(([v, l]) =>
              <Button key={v} disabled={busy || !flip} onClick={() => submit(v)}>
                {l}
              </Button>
            )
          }
        </div>
      </>
    }
    {item.word && s.intent !== 'Test' &&
      <div className="study-actions">
        <Button onClick={() => openDictionary(item.word)}>Tra từ</Button>
        <Button onClick={saveWord} disabled={data.saved.includes(item.word)}>
          {data.saved.includes(item.word) ? '✓ Đã lưu' : '☆ Lưu từ'}
        </Button>
      </div>
    }
    {graded && s.intent !== 'Test' && <AnswerFeedback answer={graded} {...{ item, expected, data }} />}
    {errorView}
    <div className="study-bottom">
      <Button disabled={busy} onClick={pause}>
        ← Tạm dừng
      </Button>
      {videoTest && s.intent === 'Test' &&
        <Button disabled={busy} onClick={() => cancelTest(s)}>
          Hủy bài kiểm tra
        </Button>
      }
      <Button disabled={busy || s.index === 0} onClick={() => command('move', { index: s.index - 1 })}>
        Câu trước
      </Button>
    </div>
  </section>
}

function AnswerFeedback({ answer, item, expected, data }) {
  const tone = answer.correct ? 'good' : answer.correct === false && !answer.skipped ? 'bad' : 'neutral';
  const label = answer.skipped
    ? 'Đã bỏ qua'
    : answer.correct === null
      ? 'Đã ghi nhận'
      : answer.correct
        ? 'Chính xác!'
        : 'Chưa khớp đáp án';
  return <div className={`study-feedback ${tone}`} role="status">
    <b>
      {label}
      {answer.assisted && ' · Có hỗ trợ'}
    </b>
    {answer.assisted && <p>Bạn đã xem đáp án nên câu này được 0 điểm.</p>}
    {expected && <p>Đáp án: {expected}</p>}
    {item.type === 'text' && answer.correct === false && answer.value && expected &&
      <div className="study-diff">
        {answerDiff(answer.value, expected).map((part, index) =>
          <span key={index} className={part.kind}>
            {part.text}
          </span>
        )}
      </div>
    }
    {item.translation && <p>{item.translation}</p>}
    {item.explanation && <small>{item.explanation}</small>}
    {item.type === 'rating' && <p>Lần ôn tiếp: {data.srs?.[item.word]?.due || '—'}</p>}
  </div>;
}
