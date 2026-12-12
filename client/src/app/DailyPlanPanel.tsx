import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import { LearningLink } from './LearningLink';
import type { NavigateLearning } from './LearningLink';
import type { Launch } from './types/DailyPlanPanel/Launch';
import type { Rating } from './types/DailyPlanPanel/Rating';
import type { View } from './types/DailyPlanPanel/View';

const uuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const statusLabels = {
  Pending: 'Chưa học',
  InProgress: 'Đang học',
  Completed: 'Hoàn thành',
  Unavailable: 'Không khả dụng',
};
const kinds = {
  Resume: 'Tiếp tục phiên',
  Assignment: 'Bài được giao',
  DueReview: 'Ôn từ đến hạn',
  CurriculumLesson: 'Lộ trình',
  EnrollmentLesson: 'Bài đã ghi danh',
  NewVocabulary: 'Từ mới',
};
const reasonLabels: Record<string, string> = {
  missing_estimate: 'Thiếu ước tính hợp lệ',
  budget: 'Vượt ngân sách thời gian',
  resource_unavailable: 'Học liệu không còn khả dụng',
  not_selected: 'Không thuộc kế hoạch mới',
};

export function DailyPlanPanel({
  accountId,
  route,
  refreshKey,
  onNavigate,
  onStartLesson,
  onEnrollCourse,
  onUnauthorized,
  onChanged,
}: {
  accountId: string;
  route: string;
  refreshKey: number;
  onNavigate: NavigateLearning;
  onStartLesson: (enrollmentId: string, lessonId: string) => void;
  onEnrollCourse: (versionId: string, signal: AbortSignal) => Promise<unknown>;
  onUnauthorized: () => void;
  onChanged: () => void;
}) {
  const [view, setView] = useState<View | null>(null);
  const [launch, setLaunch] = useState<Launch | null>(null);
  const [revealed, setRevealed] = useState(false);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [reload, setReload] = useState(0);
  const command = useRef<{ fingerprint: string; id: string } | null>(null);
  const ratingKey = useRef<{ rating: Rating; id: string } | null>(null);
  const lifetime = useRef<AbortController | null>(null);
  const lock = useRef(false);
  const unauthorized = useRef(onUnauthorized);
  unauthorized.current = onUnauthorized;
  const params = new URLSearchParams(route.split('?')[1] ?? '');
  const planId = params.get('plan');
  const taskId = params.get('task');
  function fail(error: unknown) {
    if (
      error instanceof ApiError &&
      (error.status === 401 || error.status === 403)
    ) {
      unauthorized.current();
      return;
    }
    setError(
      error instanceof ApiError && error.status === 404
        ? 'Hoạt động không còn khả dụng.'
        : error instanceof ApiError && error.status === 409
          ? 'Kế hoạch đã thay đổi. Hãy tải lại.'
          : 'Không thể tải hoặc cập nhật kế hoạch.'
    );
  }
  useEffect(() => {
    const controller = new AbortController();
    lifetime.current = controller;
    setView(null);
    setLaunch(null);
    setRevealed(false);
    setError('');
    setBusy(false);
    lock.current = false;
    async function load() {
      try {
        const value = await api<View>(
          '/daily-plan',
          undefined,
          controller.signal
        );
        if (controller.signal.aborted) return;
        if (value.accountId !== accountId) {
          unauthorized.current();
          return;
        }
        setView(value);
        if (planId || taskId) {
          if (
            !planId ||
            !taskId ||
            !uuid.test(planId) ||
            !uuid.test(taskId) ||
            value.plan?.id !== planId
          ) {
            setError('Hoạt động không còn khả dụng.');
            return;
          }
          const target = await api<Launch>(
            '/daily-plan/' + planId + '/tasks/' + taskId,
            undefined,
            controller.signal
          );
          if (controller.signal.aborted) return;
          if (
            target.accountId !== accountId ||
            target.planId !== planId ||
            target.taskId !== taskId
          ) {
            unauthorized.current();
            return;
          }
          setLaunch(target);
        }
      } catch (error) {
        if (!controller.signal.aborted) fail(error);
      }
    }
    void load();
    return () => controller.abort();
  }, [accountId, route, refreshKey, reload]);

  async function perform(action: (signal: AbortSignal) => Promise<void>) {
    const signal = lifetime.current?.signal;
    if (lock.current || !signal || signal.aborted) return;
    lock.current = true;
    setBusy(true);
    setError('');
    try {
      await action(signal);
    } catch (error) {
      if (!signal.aborted) fail(error);
    } finally {
      if (!signal.aborted) {
        lock.current = false;
        setBusy(false);
      }
    }
  }
  function change(regenerate: boolean) {
    if (!view) return;
    const body = {
      expectedAccountId: accountId,
      expectedDate: view.date,
      expectedRevision: regenerate ? view.plan?.revision : null,
    };
    const fingerprint = JSON.stringify(body);
    if (command.current?.fingerprint !== fingerprint)
      command.current = { fingerprint, id: crypto.randomUUID() };
    const requestId = command.current.id;
    void perform(async signal => {
      const result = await api<View>(
        '/daily-plan/' + (regenerate ? 'regenerate' : 'materialize'),
        { ...body, requestId },
        signal
      );
      if (signal.aborted) return;
      if (result.accountId !== accountId) {
        unauthorized.current();
        return;
      }
      command.current = null;
      setView(result);
      setLaunch(null);
      if (taskId) onNavigate('/learn/home');
    });
  }
  function openLesson() {
    if (!launch) return;
    void perform(async signal => {
      let current = await api<Launch>(
        '/daily-plan/' + launch.planId + '/tasks/' + launch.taskId,
        undefined,
        signal
      );
      if (
        signal.aborted ||
        current.accountId !== accountId ||
        current.taskId !== launch.taskId
      )
        return;
      if (current.openSessionId) {
        onNavigate('/learn/session/' + current.openSessionId);
        return;
      }
      if (!current.target.lessonId || !current.target.courseVersionId)
        throw new Error('Invalid lesson');
      if (!current.target.enrollmentId) {
        await onEnrollCourse(current.target.courseVersionId, signal);
        if (signal.aborted) return;
        current = await api<Launch>(
          '/daily-plan/' + launch.planId + '/tasks/' + launch.taskId,
          undefined,
          signal
        );
      }
      if (
        signal.aborted ||
        current.accountId !== accountId ||
        !current.target.enrollmentId ||
        !current.target.lessonId
      )
        return;
      onStartLesson(current.target.enrollmentId, current.target.lessonId);
    });
  }
  function review(rating: Rating) {
    if (
      !launch?.target.cycleRevision ||
      (ratingKey.current && ratingKey.current.rating !== rating)
    )
      return;
    if (!ratingKey.current)
      ratingKey.current = { rating, id: crypto.randomUUID() };
    const key = ratingKey.current.id;
    void perform(async signal => {
      await api(
        '/vocabulary/' + launch.target.targetId + '/review',
        {
          rating,
          requestKey: key,
          expectedRevision: launch.target.cycleRevision,
        },
        signal
      );
      if (signal.aborted) return;
      ratingKey.current = null;
      onNavigate('/learn/home');
      onChanged();
    });
  }
  function add() {
    if (!launch) return;
    void perform(async signal => {
      await api(
        '/vocabulary/' + launch.target.targetId + '/add',
        { expectedAccountId: accountId },
        signal
      );
      if (!signal.aborted) {
        onNavigate('/learn/home');
        onChanged();
      }
    });
  }
  const plan = view?.plan;
  return (
    <section
      className="panel"
      aria-label="Kế hoạch hôm nay"
    >
      <h2>Kế hoạch hôm nay</h2>
      <p>Thời lượng dự kiến không phải thời gian học đã ghi nhận.</p>
      {error && <p role="alert">{error}</p>}
      <button
        type="button"
        disabled={busy}
        onClick={() => {
          command.current = null;
          setReload(n => n + 1);
        }}
      >
        Tải lại kế hoạch
      </button>
      {!view && !error && <p role="status">Đang tải kế hoạch…</p>}
      {view && !plan && (
        <>
          <p>Chưa tạo kế hoạch cho ngày {view.date}.</p>
          <button
            disabled={busy}
            onClick={() => change(false)}
          >
            Tạo kế hoạch
          </button>
        </>
      )}
      {plan && (
        <>
          <p>
            {view?.date} · {plan.timeZoneId} ·{' '}
            {Math.floor(plan.estimatedSeconds / 60)} phút{' '}
            {plan.estimatedSeconds % 60} giây dự kiến / {plan.goalMinutes} phút
          </p>
          <button
            disabled={busy}
            onClick={() => change(true)}
          >
            Cập nhật kế hoạch
          </button>
          {plan.state !== 'Full' && (
            <>
              <p>
                {plan.state === 'Empty'
                  ? 'Chưa có hoạt động phù hợp.'
                  : 'Kế hoạch chưa lấp đầy thời lượng mục tiêu.'}
              </p>
              <LearningLink
                href="/"
                onNavigate={onNavigate}
              >
                Khám phá học liệu
              </LearningLink>
            </>
          )}
          {plan.skipped.length > 0 && (
            <p>
              {plan.skipped.filter(s => s.reason === 'missing_estimate').length}{' '}
              hoạt động thiếu ước tính;{' '}
              {plan.skipped.filter(s => s.reason === 'budget').length} hoạt động
              vượt ngân sách.
            </p>
          )}
          <ol>
            {plan.tasks.map(task => (
              <li key={task.id}>
                <strong className="breakable">{task.target.title}</strong> ·{' '}
                {kinds[task.target.kind]} · {task.target.seconds} giây ·{' '}
                <span>{statusLabels[task.status]}</span>
                {task.reason && (
                  <p>{reasonLabels[task.reason] ?? task.reason}</p>
                )}
                {(task.status === 'Pending' ||
                  task.status === 'InProgress') && (
                  <p>
                    <LearningLink
                      href={'/learn/home?plan=' + plan.id + '&task=' + task.id}
                      onNavigate={onNavigate}
                    >
                      Mở hoạt động {task.target.title}
                    </LearningLink>
                  </p>
                )}
              </li>
            ))}
          </ol>
        </>
      )}
      {taskId && (
        <LearningLink
          href="/learn/home"
          onNavigate={onNavigate}
        >
          Về kế hoạch
        </LearningLink>
      )}
      {launch && (
        <article aria-label="Hoạt động kế hoạch">
          <h3>{launch.target.title}</h3>
          {launch.target.kind === 'DueReview' ? (
            <>
              {!revealed ? (
                <button
                  disabled={busy}
                  onClick={() => setRevealed(true)}
                >
                  Hiện nghĩa
                </button>
              ) : (
                <>
                  <p>{launch.meaning}</p>
                  <div className="actions">
                    {(['Again', 'Hard', 'Good', 'Easy'] as Rating[]).map(
                      rating => (
                        <button
                          key={rating}
                          disabled={
                            busy ||
                            (!!ratingKey.current &&
                              ratingKey.current.rating !== rating)
                          }
                          onClick={() => review(rating)}
                        >
                          {rating}
                        </button>
                      )
                    )}
                  </div>
                </>
              )}
            </>
          ) : launch.target.kind === 'NewVocabulary' ? (
            <>
              <p>{launch.meaning}</p>
              <button
                disabled={busy}
                onClick={add}
              >
                Thêm vào kho từ
              </button>
            </>
          ) : (
            <button
              disabled={busy}
              onClick={openLesson}
            >
              {launch.openSessionId
                ? 'Mở phiên học'
                : launch.target.enrollmentId
                  ? 'Bắt đầu bài học'
                  : 'Đăng ký khóa học và bắt đầu'}
            </button>
          )}
        </article>
      )}
    </section>
  );
}
