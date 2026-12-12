import { useEffect, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type { SessionMode } from '../shared/api';
import type { Load } from './types/Progress/Load';
import type { ProgressActivity } from './types/Progress/ProgressActivity';
import type { ProgressEnrollment } from './types/Progress/ProgressEnrollment';
import type { ProgressLesson } from './types/Progress/ProgressLesson';
import type { ProgressPage } from './types/Progress/ProgressPage';
import type { StartLesson } from './types/Progress/StartLesson';

export type { ProgressActivity } from './types/Progress/ProgressActivity';
export type { ProgressEnrollment } from './types/Progress/ProgressEnrollment';
export type { ProgressLesson } from './types/Progress/ProgressLesson';
export type { ProgressPage } from './types/Progress/ProgressPage';

const percent = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 });
const lessonModes = [
  ['Study', 'Học'],
  ['Practice', 'Luyện tập'],
  ['Test', 'Kiểm tra'],
] as const satisfies readonly (readonly [SessionMode, string])[];

function useProgress<T>(
  accountId: string,
  path: string,
  page: number,
  refresh: number
): Load<T> {
  const key = JSON.stringify([accountId, path, page, refresh]);
  const [state, setState] = useState<Load<T>>({ key, status: 'loading' });
  useEffect(() => {
    const controller = new AbortController();
    let active = true;
    setState({ key, status: 'loading' });
    void api<ProgressPage<T>>(
      `${path}?page=${page}&pageSize=20`,
      undefined,
      controller.signal
    )
      .then(data => {
        if (!active) return;
        if (data.accountId.toLowerCase() !== accountId.toLowerCase()) {
          setState({
            key,
            status: 'error',
            message: 'Tài khoản đã thay đổi. Hãy tải lại phiên đăng nhập.',
          });
          return;
        }
        setState({ key, status: 'ready', data });
      })
      .catch((error: unknown) => {
        if (!active) return;
        const message =
          error instanceof ApiError && error.status === 401
            ? 'Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại.'
            : error instanceof ApiError &&
                (error.status === 403 || error.status === 404)
              ? 'Không có quyền xem tiến độ này.'
              : 'Không tải được tiến độ. Vui lòng thử lại.';
        setState({ key, status: 'error', message });
      });
    return () => {
      active = false;
      controller.abort();
    };
  }, [key, path, page, accountId]);

  // A previous page/account response must never be rendered before effect cleanup.
  return state.key === key ? state : { key, status: 'loading' };
}

function PageControls({
  page,
  hasMore,
  setPage,
}: {
  page: number;
  hasMore: boolean;
  setPage: (page: number) => void;
}) {
  return (
    <nav
      className="actions"
      aria-label="Phân trang"
    >
      <button
        type="button"
        className="secondary"
        disabled={page <= 1}
        onClick={() => setPage(page - 1)}
      >
        Trang trước
      </button>
      <span>Trang {page}</span>
      <button
        type="button"
        className="secondary"
        disabled={!hasMore}
        onClick={() => setPage(page + 1)}
      >
        Trang sau
      </button>
    </nav>
  );
}

function Status<T>({ load, retry }: { load: Load<T>; retry: () => void }) {
  if (load.status === 'loading') return <p role="status">Đang tải tiến độ…</p>;
  if (load.status === 'error')
    return (
      <div>
        <p
          role="alert"
          className="error"
        >
          {load.message}
        </p>
        <button
          type="button"
          className="secondary"
          onClick={retry}
        >
          Thử lại
        </button>
      </div>
    );
  return null;
}

function EnrollmentDetail({
  accountId,
  enrollment,
  onStartLesson,
}: {
  accountId: string;
  enrollment: ProgressEnrollment;
  onStartLesson?: StartLesson;
}) {
  const [lessonPage, setLessonPage] = useState(1);
  const [activityPage, setActivityPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const path = '/progress/' + encodeURIComponent(enrollment.enrollmentId);
  const lessons = useProgress<ProgressLesson>(
    accountId,
    path + '/lessons',
    lessonPage,
    refresh
  );
  const activity = useProgress<ProgressActivity>(
    accountId,
    path + '/activity',
    activityPage,
    refresh
  );
  const retry = () => setRefresh(value => value + 1);
  return (
    <article className="panel">
      <h3>
        {enrollment.courseTitle} · Phiên bản {enrollment.versionNumber}
      </h3>
      <h4>Tiến độ bài học</h4>
      <Status
        load={lessons}
        retry={retry}
      />
      {lessons.status === 'ready' && (
        <>
          {lessons.data.items.length === 0 ? (
            <p>Không có bài học trên trang này.</p>
          ) : (
            <ul>
              {lessons.data.items.map(lesson => (
                <li key={lesson.lessonId}>
                  {lesson.lessonTitle} ·{' '}
                  {lesson.isCompleted ? 'Đã hoàn thành' : 'Chưa hoàn thành'}
                  {lesson.isCompleted &&
                    (lesson.bestScore === null
                      ? ' · Không tính điểm'
                      : ` · ${lesson.hasPassed ? 'Đã từng đạt' : 'Chưa đạt'} · Điểm tốt nhất: ${percent.format(lesson.bestScore)}%`)}
                  {onStartLesson && (
                    <div
                      className="actions"
                      role="group"
                      aria-label={`Chế độ học: ${lesson.lessonTitle}`}
                    >
                      {lessonModes.map(([mode, label]) => (
                        <button
                          key={mode}
                          type="button"
                          className="secondary"
                          onClick={() =>
                            onStartLesson(
                              enrollment.enrollmentId,
                              lesson.lessonId,
                              mode
                            )
                          }
                        >
                          {label}
                        </button>
                      ))}
                    </div>
                  )}
                </li>
              ))}
            </ul>
          )}
          <PageControls
            page={lessonPage}
            hasMore={lessons.data.hasMore}
            setPage={setLessonPage}
          />
        </>
      )}
      <h4>Lịch sử hoàn thành</h4>
      <Status
        load={activity}
        retry={retry}
      />
      {activity.status === 'ready' && (
        <>
          {activity.data.items.length === 0 ? (
            <p>Chưa có hoạt động hoàn thành trên trang này.</p>
          ) : (
            <ul>
              {activity.data.items.map(result => (
                <li key={result.sessionId}>
                  {result.lessonTitle} · {result.mode} ·{' '}
                  {new Date(result.completedAt).toLocaleString('vi-VN')}
                  {' · '}
                  {result.earnedPoints}/{result.maxPoints}
                  {' · '}
                  {result.scorePercent === null
                    ? 'Không tính điểm'
                    : result.scorePercent + '%'}
                  {' · '}
                  {result.passed === null
                    ? 'Không xếp đạt'
                    : result.passed
                      ? 'Đạt'
                      : 'Không đạt'}
                  {' · Ngưỡng: '}
                  {result.effectivePassThreshold}%
                </li>
              ))}
            </ul>
          )}
          <PageControls
            page={activityPage}
            hasMore={activity.data.hasMore}
            setPage={setActivityPage}
          />
        </>
      )}
    </article>
  );
}

function AccountProgress({
  accountId,
  onStartLesson,
}: {
  accountId: string;
  onStartLesson?: StartLesson;
}) {
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [selected, setSelected] = useState<string | null>(null);
  const load = useProgress<ProgressEnrollment>(
    accountId,
    '/progress',
    page,
    refresh
  );
  const enrollment =
    load.status === 'ready'
      ? load.data.items.find(item => item.enrollmentId === selected)
      : undefined;
  const retry = () => {
    setSelected(null);
    setPage(1);
    setRefresh(value => value + 1);
  };
  return (
    <section aria-label="Tiến độ học tập">
      <h2>Tiến độ học tập</h2>
      <button
        type="button"
        className="secondary"
        onClick={retry}
      >
        Tải lại tiến độ
      </button>
      <Status
        load={load}
        retry={retry}
      />
      {load.status === 'ready' && (
        <>
          {load.data.items.length === 0 ? (
            <p>Không có khóa học trên trang này.</p>
          ) : (
            <div>
              {load.data.items.map(item => (
                <article
                  className="panel"
                  key={item.enrollmentId}
                >
                  <h3>
                    {item.courseTitle} · Phiên bản {item.versionNumber}
                  </h3>
                  <p>
                    Hoàn thành {item.completedLessons}/{item.totalLessons} bài (
                    {percent.format(item.completionPercent)}%) · Đã từng đạt{' '}
                    {item.passedLessons} bài
                  </p>
                  <progress
                    aria-label={'Tiến độ ' + item.courseTitle}
                    max={100}
                    value={item.completionPercent}
                  />
                  <div className="actions">
                    <button
                      type="button"
                      aria-expanded={selected === item.enrollmentId}
                      onClick={() =>
                        setSelected(
                          selected === item.enrollmentId
                            ? null
                            : item.enrollmentId
                        )
                      }
                    >
                      {selected === item.enrollmentId
                        ? 'Đóng chi tiết'
                        : 'Xem chi tiết'}
                    </button>
                  </div>
                </article>
              ))}
            </div>
          )}
          <PageControls
            page={page}
            hasMore={load.data.hasMore}
            setPage={value => {
              setSelected(null);
              setPage(value);
            }}
          />
        </>
      )}
      {enrollment && (
        <EnrollmentDetail
          key={enrollment.enrollmentId}
          accountId={accountId}
          enrollment={enrollment}
          onStartLesson={onStartLesson}
        />
      )}
    </section>
  );
}

// Remount private state for the authenticated account, including A -> B -> A.
export function ProgressPageView({
  accountId,
  onStartLesson,
}: {
  accountId: string | null;
  onStartLesson?: StartLesson;
}) {
  return accountId ? (
    <AccountProgress
      key={accountId}
      accountId={accountId}
      onStartLesson={onStartLesson}
    />
  ) : null;
}
