import { FeedbackMark } from '../../shared/ui/FeedbackMark';
import { StudyCard } from './StudyCard';
import { LessonLookup, WordTokens } from './WordSearch';
import { AnswerPanel, type StudyAction } from './AnswerPanel';
import { Reading } from './Reading';
import { LessonMedia, SoundGuide } from './LessonMedia';
import { SkillArt } from '../../shared/ui/SkillArt';
import { useRef, useState, useEffect } from 'react';
import { useCommand, useQuery } from '../../shared/api/useQuery';
import { type Schema, sessionEvents } from '../../shared/api/v2';
import { go } from '../../shared/navigation/useHashRoute';
import { Remote, Status } from '../../shared/ui/Remote';
import { Document } from '../../shared/ui/Document';
import { Device } from './Device';
import { Comments } from '../courses/Classroom';
import { modes } from '../learner/Library';
import { useSummaryData } from '../learner/Notebook';
import { Xp, nextTask, taskLink } from '../learner/Plan';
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
  const mode = (params.get('mode') as Schema['Mode']) || 'Standard';
  const [conflict, setConflict] = useState(false);
  function start(expectedStamp?: string) {
    setConflict(false);
    job.run(
      'startAttempt',
      {
        body: {
          lessonId: id,
          ...(expectedStamp ? { restart: true, expectedStamp } : {}),
          mode,
          studyTaskId: task,
          intent: (params.get('intent') as Schema['Intent']) || 'Study',
          retryOfId: params.get('retry') || undefined,
        },
      },
      r => set(r.attemptId),
      e => {
        if (
          e.code === 'learning.active_attempt' ||
          (expectedStamp && e.code === 'resource.changed')
        ) {
          setConflict(true);
          return true;
        }
        return false;
      }
    );
  }
  useEffect(() => {
    if (!attemptId) start();
  }, []);
  if (!attemptId)
    return (
      <section className="sheet">
        <Status job={job} />
        {conflict && (
          <ResumeChoice
            id={id}
            resume={set}
            restart={start}
          />
        )}
        {job.error && <button onClick={() => start()}>Thử lại</button>}
        <a
          href={
            params.get('class') ? '#/khoa-hoc/' + params.get('class') : '#/'
          }
        >
          ← Quay lại
        </a>
      </section>
    );
  return (
    <Attempt
      attemptId={attemptId}
      classId={params.get('class')}
    />
  );
}
function ResumeChoice({
  id,
  resume,
  restart,
}: {
  id: string;
  resume: (id: string) => void;
  restart: (stamp?: string) => void;
}) {
  const progress = useQuery('listLessonProgress', { query: { lessonId: id } });
  const attemptId = progress.value?.items.find(
    x => x.lessonId === id
  )?.lastAttemptId;
  const current = useQuery(
    'getAttempt',
    attemptId ? { path: { attemptId } } : null
  );
  const a = current.value;
  return (
    <div className="stack">
      <h2>Bạn đang học dở bài này</h2>
      <p>
        Tiếp tục sẽ giữ nội dung của lần học trước. Bắt đầu lại để dùng bản mới
        nhất.
      </p>
      {progress.loading || current.loading ? (
        <p role="status">Đang tìm lượt học…</p>
      ) : a &&
        a.attempt.lessonId === id &&
        ['Active', 'Paused'].includes(a.attempt.state) ? (
        <>
          <p>
            {a.title} · {modes[a.mode]} ·{' '}
            {a.studyTaskId ? 'Theo lịch' : 'Ngoài lịch'} · Phần{' '}
            {a.attempt.cursorNo}
          </p>
          <p>Tiếp tục để giữ phần đã nộp. Bắt đầu lại sẽ kết thúc lượt cũ.</p>
          <div className="bar">
            <button
              className="primary"
              onClick={() => resume(a.attempt.attemptId)}
            >
              Tiếp tục lượt cũ
            </button>
            <button
              onClick={() => {
                if (confirm('Kết thúc lượt học dở và bắt đầu lại từ đầu?'))
                  restart(a.attempt.stamp);
              }}
            >
              Bắt đầu lại
            </button>
          </div>
        </>
      ) : (
        <>
          <p>
            {current.error?.message ||
              progress.error?.message ||
              'Lượt học vừa thay đổi.'}
          </p>
          <button onClick={() => restart()}>Cập nhật lượt học</button>
        </>
      )}
    </div>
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
  const reload = data.reload;
  useEffect(() => {
    if (!classId) return;
    sessionEvents.addEventListener('device-change', reload);
    return () => sessionEvents.removeEventListener('device-change', reload);
  }, [classId, reload]);
  if (data.error)
    return (
      <section className="sheet">
        <a href={classId ? '#/khoa-hoc/' + classId : '#/'}>← Quay lại</a>
        <Remote data={data}>{() => null}</Remote>
      </section>
    );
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
    [term, lookup] = useState<string>();
  const [result, mark] = useState<Record<string, Schema['AttemptReceipt']>>({});
  const job = useCommand(),
    { mode, enrollmentId, intent } = initial;
  const [blocks, replace] = useState(initial.blocks);
  const active = r.state === 'Active',
    test = intent === 'Test',
    finished = r.state === 'Completed';
  const [selectedBlock, selectBlock] = useState<string>();
  const x =
    blocks.find(b => b.blockId === selectedBlock) ??
    blocks.find(b => b.sortNo === r.cursorNo) ??
    blocks[0];
  const back = classId ? '#/khoa-hoc/' + classId : '#/';
  function act(action: StudyAction) {
    job.run(
      'actOnAttempt',
      {
        path: { attemptId: r.attemptId },
        body: { ...action, expectedStamp: r.stamp },
      },
      v => {
        set(v);
        if (action.kind === 'Progress' || action.kind === 'Answer') {
          replace(current =>
            current.map(b =>
              b.blockId === action.blockId
                ? {
                    ...b,
                    done: true,
                    ...('choiceNo' in action
                      ? { choiceNo: action.choiceNo }
                      : {}),
                    ...('answerText' in action
                      ? { answerText: action.answerText }
                      : {}),
                    isCorrect: v.isCorrect,
                    solution: v.solution,
                  }
                : b
            )
          );
        }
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
        if (
          !e.status ||
          e.status === 404 ||
          e.status >= 500 ||
          e.code === 'resource.changed'
        )
          reload();
        return false;
      }
    );
  }
  const position = blocks.indexOf(x);
  const canLookup = (!test || finished) && !enrollmentId;
  const find = canLookup ? lookup : undefined;
  const isRead = mode === 'Read';
  const question = x && ['Quiz', 'Typing', 'Translation'].includes(x.kind);
  const speaking = mode === 'Shadowing' || mode === 'ListenSpeak';
  // Keep a self-study video mounted when its associated questions enter the workspace.
  const movie =
    !enrollmentId && x?.kind === 'Quiz'
      ? blocks
          .slice(0, position)
          .reverse()
          .find(b => b.kind === 'Video')
      : x?.kind === 'Video'
        ? x
        : undefined;
  const theme = movie
    ? ['Video', 'pink']
    : speaking
      ? ['Pronunciation', 'aqua']
      : isRead || x?.kind === 'Translation'
        ? ['Reading', 'mint']
        : x?.kind === 'Typing'
          ? ['Typing', 'sky']
          : x?.kind === 'Card'
            ? ['Vocabulary', 'lilac']
            : ['Grammar', 'peach'];
  const next = blocks[position + 1];
  const nextButton = useRef<HTMLButtonElement>(null);
  const receipt = x && result[x.blockId];
  useEffect(() => {
    if (
      active &&
      x?.done &&
      next &&
      !job.busy &&
      receipt?.stamp === r.stamp &&
      (test || x.isCorrect !== false)
    )
      nextButton.current?.focus({ preventScroll: true });
  }, [active, x, next, job.busy, receipt, r.stamp, test]);
  const task =
    finished &&
    !enrollmentId &&
    nextTask(summary?.day.value?.tasks.filter(t => t.lessonId !== r.lessonId));
  const [origin, leave] = useState(position);
  function move(blockId: string) {
    leave(position);
    // Navigate persists a classroom cursor only. In self-study the server
    // records the last submitted block, never an unsubmitted page change.
    if (finished || (!enrollmentId && active && !job.busy))
      selectBlock(blockId);
    else if (active && !job.busy) act({ kind: 'Navigate', blockId });
  }
  const done = blocks.filter(b => b.done).length;
  const outcome = (b: Schema['BlockView']) =>
    !b.done
      ? ''
      : test && !finished
        ? ' · Đã nộp'
        : b.isCorrect === false
          ? ' · Sai'
          : ' ✓';
  return (
    <>
      <section
        className={'paper study-page ' + theme[1]}
        aria-busy={job.busy}
      >
        <header className="lesson-header">
          <a href={back}>← Quay lại</a>
          <strong>
            {enrollmentId
              ? 'Bài học trên lớp'
              : test
                ? 'Kiểm tra'
                : initial.countsForStudy
                  ? 'Tự học'
                  : 'Luyện tập'}{' '}
            · {modes[mode]} · Bài #{r.lessonId}
          </strong>
          {canLookup && <button onClick={() => lookup('')}>Tra từ</button>}
        </header>
        <div className="bar lesson-title">
          <h1>
            <SkillArt kind={theme[0]} />
            {initial.title}
          </h1>
          {!enrollmentId && (!test || finished) && r.scorePct != null && (
            <strong>Điểm {r.scorePct}%</strong>
          )}
        </div>
        {finished && (
          <div
            className="lesson-summary"
            role="status"
          >
            <div>
              <strong>
                <FeedbackMark /> Đã hoàn thành
              </strong>
              {!!done && <span>{done} phần đã ghi nhận</span>}
            </div>
            {!enrollmentId && <b>+{r.xpAwarded} XP</b>}
            {task && (
              <a
                className="action"
                href={taskLink(task)}
              >
                Tiếp theo · {task.title} →
              </a>
            )}
          </div>
        )}
        {!x && <p>Chưa có nội dung để hiển thị.</p>}
        {r.state === 'Paused' ? (
          <div className="exercise">
            <h2>Đã tạm dừng</h2>
            <p>Chỉ phần đã nộp được giữ lại.</p>
            <button
              className="primary"
              disabled={job.busy}
              onClick={() => act({ kind: 'Resume' })}
            >
              Tiếp tục học
            </button>
          </div>
        ) : isRead ? (
          <Reading
            busy={job.busy}
            markRead={
              active && initial.completionRule !== 'Manual'
                ? blockId => act({ kind: 'Progress', blockId })
                : undefined
            }
            blocks={blocks}
            lookup={find}
          />
        ) : (
          x && (
            <>
              {blocks.length > 1 && (
                <div className="part-index">
                  <div className="bar study-position">
                    <b>
                      Phần {position + 1} / {blocks.length}
                    </b>
                    <progress
                      aria-label="Vị trí trong bài"
                      value={position + 1}
                      max={blocks.length}
                    />
                    {blocks.length > 6 && (
                      <select
                        aria-label="Mục lục bài học"
                        value={x.blockId}
                        disabled={job.busy || (!active && !finished)}
                        onChange={e => move(e.target.value)}
                      >
                        {blocks.map((b, i) => (
                          <option
                            key={b.blockId}
                            value={b.blockId}
                          >
                            Phần {i + 1}
                            {outcome(b)}
                          </option>
                        ))}
                      </select>
                    )}
                  </div>
                  {blocks.length <= 6 && (
                    <div className="bar parts">
                      {blocks.map((b, i) => (
                        <button
                          key={b.blockId}
                          disabled={job.busy || (!active && !finished)}
                          aria-pressed={b === x}
                          onClick={() => move(b.blockId)}
                        >
                          Phần {i + 1}
                          {outcome(b)}
                        </button>
                      ))}
                    </div>
                  )}
                </div>
              )}
              <div className={'lesson-space' + (movie ? ' with-movie' : '')}>
                {movie && (
                  <LessonMedia
                    key={movie.blockId}
                    block={movie}
                    attemptId={r.attemptId}
                    shortcut={x === movie || !x.assetId}
                  />
                )}
                <article
                  key={x.blockId}
                  className="exercise"
                  data-kind={x.kind}
                  data-direction={position < origin ? 'back' : 'forward'}
                >
                  {x.markdown && <Document text={x.markdown} />}
                  {x.kind === 'Video' && <h2>Nghe và xem video</h2>}
                  {canLookup && speaking && x.soundId && (
                    <SoundGuide soundId={x.soundId} />
                  )}
                  {(x.kind === 'Sound' ||
                    (x.kind !== 'Video' && x.assetId)) && (
                    <LessonMedia
                      block={x}
                      attemptId={r.attemptId}
                      speaking={speaking}
                    />
                  )}
                  {x.kind === 'Card' ? (
                    <StudyCard
                      block={x}
                      deep={mode === 'Deep'}
                      allowLookup={canLookup}
                      finished={finished}
                    />
                  ) : question ? (
                    <AnswerPanel
                      block={x}
                      busy={job.busy}
                      test={test}
                      finished={finished}
                      act={act}
                      feedback={receipt}
                      mode={mode}
                      lookup={find}
                    />
                  ) : (
                    <>
                      {x.textEn && (
                        <h2 lang="en">
                          {find ? (
                            <WordTokens
                              text={x.textEn}
                              lookup={find}
                            />
                          ) : (
                            x.textEn
                          )}
                        </h2>
                      )}
                      {x.textVi && <p>{x.textVi}</p>}
                    </>
                  )}
                  {x.kind === 'Video' && next?.kind === 'Quiz' && (
                    <p>
                      Chuyển sang phần tiếp theo để trả lời câu hỏi về video.
                    </p>
                  )}
                  {active &&
                    (x.kind === 'Card' ||
                      (x.required &&
                        ['Sound', 'Document', 'Text'].includes(x.kind))) && (
                      <button
                        className="primary"
                        disabled={job.busy || x.done}
                        onClick={() =>
                          act({ kind: 'Progress', blockId: x.blockId })
                        }
                      >
                        {x.done
                          ? '✓ Đã ghi nhận'
                          : x.kind === 'Card'
                            ? 'Đã xem thẻ'
                            : x.kind === 'Sound'
                              ? 'Đã luyện âm'
                              : 'Đã đọc phần này'}
                      </button>
                    )}
                </article>
              </div>
            </>
          )
        )}
        <Status job={job} />
        {active && (
          <footer className="bar lesson-footer">
            <button
              disabled={job.busy}
              onClick={() => act({ kind: 'Pause' })}
            >
              Tạm dừng
            </button>
            {position > 0 && !isRead && (
              <button
                disabled={job.busy}
                onClick={() => move(blocks[position - 1].blockId)}
              >
                ← Phần trước
              </button>
            )}
            {next && !isRead && (
              <button
                ref={nextButton}
                className={r.canComplete ? '' : 'primary'}
                disabled={job.busy}
                onKeyDown={e => {
                  if (e.key === 'Enter' && e.repeat) e.preventDefault();
                }}
                onClick={() => move(next.blockId)}
              >
                Phần tiếp theo →
              </button>
            )}
            {(!enrollmentId || x === blocks.at(-1)) && (
              <button
                className="primary"
                disabled={!r.canComplete || job.busy}
                onClick={() => act({ kind: 'Complete' })}
              >
                Hoàn thành
              </button>
            )}
          </footer>
        )}
        {term !== undefined && canLookup && (
          <LessonLookup
            term={term}
            close={() => lookup(undefined)}
          />
        )}
        {finished && (
          <div className="bar">
            <a href={back}>Trở về</a>
            {!enrollmentId && import.meta.env.MODE !== 'mock' && (
              <a href="#/knowledge">Kiến thức của tôi →</a>
            )}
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
