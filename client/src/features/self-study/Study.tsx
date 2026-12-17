import { useState, useEffect } from 'react';
import { useCommand, useQuery } from '../../shared/api/useQuery';
import { urlFor, type Schema } from '../../shared/api/v2';
import { go } from '../../shared/navigation/useHashRoute';
import { Remote, Status, fields } from '../../shared/ui/Remote';
import { Document } from '../../shared/ui/Document';
import { Recorder } from '../../shared/media/Recorder';
import { Device } from './Device';
import { Comments } from '../courses/Classroom';
import { modes } from '../learner/Library';
import { useSummaryData } from '../learner/Notebook';
import { Xp } from '../learner/Plan';
type Props = { id: string; resume: boolean; params: URLSearchParams };
export function Study(props: Props) {
  return (
    <Device>
      <Lesson {...props} />
    </Device>
  );
}
function Lesson({ id, resume, params }: Props) {
  const [attemptId, set] = useState(resume ? id : '');
  const job = useCommand(),
    task = params.get('task') || undefined;
  const lessons = useQuery(
    'listLessons',
    task && !params.has('mode') ? { query: { limit: 100 } } : null
  );
  const mode =
    (params.get('mode') as Schema['Mode']) ||
    lessons.value?.items.find(l => l.lessonId === id)?.defaultMode ||
    'Standard';
  function start() {
    job.run(
      'startAttempt',
      {
        body: {
          lessonId: id,
          mode,
          studyTaskId: task,
          intent: (params.get('intent') as Schema['Intent']) || 'Study',
          retryOfId: params.get('retry') || undefined,
        },
      },
      r => set(r.attemptId)
    );
  }
  useEffect(() => {
    if (!attemptId && !lessons.loading) start();
  }, [lessons.loading]);
  if (!attemptId)
    return (
      <section className="sheet">
        <Status job={job} />
        {job.error && <button onClick={start}>Thử lại</button>}
      </section>
    );
  return (
    <Attempt
      attemptId={attemptId}
      classId={params.get('class')}
    />
  );
}
function Attempt({
  attemptId,
  classId,
}: {
  attemptId: string;
  classId: string | null;
}) {
  const data = useQuery('getAttempt', { path: { attemptId } });
  return (
    <Remote data={data}>
      {initial => (
        <Runner
          initial={initial}
          reload={data.reload}
          classId={classId}
          key={initial.attempt.stamp}
        />
      )}
    </Remote>
  );
}
type Action<T> = T extends unknown ? Omit<T, 'expectedStamp'> : never;
function Runner({
  initial,
  reload,
  classId,
}: {
  initial: Schema['AttemptView'];
  reload: () => void;
  classId: string | null;
}) {
  const summary = useSummaryData();
  const [r, set] = useState(initial.attempt),
    [parallel, toggle] = useState(false);
  const [result, mark] = useState<Record<string, Schema['AttemptReceipt']>>({});
  const job = useCommand(),
    { blocks, mode, enrollmentId, intent } = initial;
  const active = r.state === 'Active',
    test = intent === 'Test',
    finished = r.state === 'Completed';
  const [reviewBlock, selectBlock] = useState<string>();
  const x =
    blocks.find(b => finished && b.blockId === reviewBlock) ??
    blocks.find(b => b.sortNo === r.cursorNo) ??
    blocks[0];
  const back = classId ? '#/khoa-hoc/' + classId : '#/';
  function act(action: Action<Schema['ActionInput']>) {
    job.run(
      'actOnAttempt',
      {
        path: { attemptId: r.attemptId },
        body: { ...action, expectedStamp: r.stamp },
      },
      v => {
        set(v);
        if (
          'blockId' in action &&
          ['Answer', 'Progress', 'Reveal', 'Hint'].includes(action.kind)
        )
          mark(old => ({ ...old, [action.blockId]: v }));
        if (v.state === 'Completed') {
          summary?.xp.reload();
          summary?.day.reload();
          if (test) reload();
        }
        if (v.state === 'Abandoned') go('/');
      },
      e => {
        if (!e.status || e.status >= 500 || e.code === 'resource.changed')
          reload();
        return false;
      }
    );
  }
  const media = (b: Schema['BlockView']) =>
    b.assetId
      ? urlFor('getAttemptAsset', {
          attemptId: r.attemptId,
          assetId: b.assetId,
        })
      : undefined;
  const feedback = x && result[x.blockId];
  const canShow = !test || finished;
  const correct = feedback?.isCorrect ?? x?.isCorrect;
  return (
    <>
      <section className="sheet">
        <div className="bar">
          <a href={back}>← Quay lại</a>
          <small>
            {enrollmentId
              ? 'Bài học trên lớp'
              : initial.countsForStudy
                ? 'Tự học'
                : 'Luyện tập'}{' '}
            · {modes[mode]}
          </small>
        </div>
        <h1>{initial.title}</h1>
        {finished && (
          <p role="status">
            ✓ Đã hoàn thành{' '}
            {enrollmentId
              ? ''
              : r.xpAwarded > 0
                ? '· +' + r.xpAwarded + ' XP'
                : ''}
          </p>
        )}
        {r.state === 'Paused' && (
          <button onClick={() => act({ kind: 'Resume' })}>Tiếp tục học</button>
        )}
        {mode === 'Read' ? (
          <>
            <button onClick={() => toggle(!parallel)}>
              {parallel ? 'Xem từng câu' : 'Xem hai cột'}
            </button>
            {blocks.map(b => (
              <article key={b.blockId}>
                {b.markdown ? (
                  <Document text={b.markdown} />
                ) : parallel ? (
                  <div className="split">
                    <p>{b.textEn}</p>
                    <p>{b.textVi}</p>
                  </div>
                ) : (
                  <details>
                    <summary>{b.textEn}</summary>
                    <p>{b.textVi}</p>
                  </details>
                )}
              </article>
            ))}
          </>
        ) : (
          x && (
            <>
              <div className="bar parts">
                {blocks.map((b, i) => (
                  <button
                    key={b.blockId}
                    disabled={job.busy || (!active && !finished)}
                    aria-pressed={b === x}
                    onClick={() =>
                      finished
                        ? selectBlock(b.blockId)
                        : act({ kind: 'Navigate', blockId: b.blockId })
                    }
                  >
                    Phần {i + 1}
                    {b.done || result[b.blockId]?.isCorrect != null ? ' ✓' : ''}
                  </button>
                ))}
              </div>
              <article
                key={x.blockId}
                className="exercise"
              >
                {x.markdown && <Document text={x.markdown} />}
                {x.assetId &&
                  (x.kind === 'Video' ? (
                    <video
                      controls
                      src={media(x)}
                    />
                  ) : (
                    <audio
                      controls
                      src={media(x)}
                    />
                  ))}
                {x.textEn &&
                  (canShow ||
                    !['Translation', 'Typing'].includes(x.kind) ||
                    mode === 'EnVi') && <h2>{x.textEn}</h2>}
                {x.textVi &&
                  (canShow || x.kind !== 'Translation' || mode !== 'EnVi') &&
                  (x.kind === 'Card' ? (
                    <details>
                      <summary>Xem nghĩa</summary>
                      {x.textVi}
                    </details>
                  ) : (
                    <h2>{x.textVi}</h2>
                  ))}
                {['ListenSpeak', 'Shadowing'].includes(mode) && <Recorder />}
                {active &&
                  ['Quiz', 'Typing', 'Translation'].includes(x.kind) && (
                    <form
                      autoComplete="off"
                      onSubmit={e => {
                        const get = fields(e);
                        if (x.choices.length)
                          act({
                            kind: 'Answer',
                            blockId: x.blockId,
                            choiceNo: Number(get('choice')),
                          });
                        else if (get('answer'))
                          act({
                            kind: 'Answer',
                            blockId: x.blockId,
                            answerText: get('answer'),
                          });
                      }}
                    >
                      {x.choices.length ? (
                        x.choices.map(c => (
                          <label
                            key={c.choiceNo}
                            className="option"
                          >
                            <input
                              type="radio"
                              value={c.choiceNo}
                              name="choice"
                              required
                            />
                            {c.label}
                          </label>
                        ))
                      ) : (
                        <label>
                          Câu trả lời
                          <input
                            name="answer"
                            autoComplete="off"
                            required
                            placeholder="Nhập câu trả lời…"
                          />
                        </label>
                      )}
                      <div className="bar">
                        <button
                          className="primary"
                          disabled={job.busy}
                        >
                          Nộp câu
                        </button>
                        {!test && (
                          <>
                            <button
                              type="button"
                              disabled={job.busy}
                              onClick={() =>
                                act({ kind: 'Hint', blockId: x.blockId })
                              }
                            >
                              Gợi ý
                            </button>
                            <button
                              type="button"
                              disabled={job.busy}
                              onClick={() =>
                                act({ kind: 'Reveal', blockId: x.blockId })
                              }
                            >
                              Xem lời giải
                            </button>
                          </>
                        )}
                      </div>
                    </form>
                  )}
                {active && x.kind === 'Card' && (
                  <button
                    disabled={job.busy}
                    onClick={() =>
                      act({ kind: 'Progress', blockId: x.blockId })
                    }
                  >
                    Đã xem thẻ
                  </button>
                )}
                {finished &&
                  x.choices.map(c => (
                    <p key={c.choiceNo}>
                      {x.choiceNo === c.choiceNo ? '✓ ' : ''}
                      {c.label}
                    </p>
                  ))}
                {x.answerText && <p>Đã nộp · {x.answerText}</p>}
                {canShow ? (
                  <div aria-live="polite">
                    <b>
                      {correct == null
                        ? ''
                        : correct
                          ? 'Chính xác!'
                          : 'Chưa đúng.'}
                    </b>{' '}
                    {feedback?.feedback} {feedback?.solution ?? x.solution}{' '}
                    {x.explanation}
                  </div>
                ) : (
                  feedback && <p role="status">Đã nộp câu</p>
                )}
              </article>
            </>
          )
        )}
        <Status job={job} />
        {active && (
          <div className="bar">
            <button
              disabled={job.busy}
              onClick={() => act({ kind: 'Pause' })}
            >
              Tạm dừng
            </button>
            {(!enrollmentId || x === blocks.at(-1)) && (
              <button
                className="primary"
                disabled={!r.canComplete || job.busy}
                onClick={() => act({ kind: 'Complete' })}
              >
                Hoàn thành
              </button>
            )}
          </div>
        )}
        {finished && (
          <div className="bar">
            <a href={back}>Trở về</a>
            {r.scorePct != null && r.scorePct < 100 && !enrollmentId && (
              <a
                href={
                  '#/study/' +
                  r.lessonId +
                  '?intent=Practice&mode=' +
                  mode +
                  '&retry=' +
                  r.attemptId
                }
              >
                Luyện câu sai
              </a>
            )}
          </div>
        )}
      </section>
      {finished && !enrollmentId && <Xp />}
      {enrollmentId && classId && (
        <Comments
          classId={classId}
          lessonId={r.lessonId}
        />
      )}
    </>
  );
}
