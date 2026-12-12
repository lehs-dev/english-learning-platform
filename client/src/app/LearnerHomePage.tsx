import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import { DailyPlanPanel } from './DailyPlanPanel';
import { LearningLink } from './LearningLink';
import type { NavigateLearning } from './LearningLink';
import type { LearningProfile } from './LearningProfilePage';
import type { LearnerHome } from './types/LearnerHome/LearnerHome';

export const learnerHomePath = '/learn/home';

const modules = [
  { href: '/', label: 'Khóa học' },
  { href: '/learn/grammar', label: 'Ngữ pháp' },
  { href: '/learn/vocabulary/collections', label: 'Bộ từ vựng' },
  { href: '/learn/dictionary', label: 'Từ điển' },
] as const;

export function LearnerHomePage({
  accountId,
  profile,
  refreshKey,
  route,
  onStartLesson,
  onEnrollCourse,
  onNavigate,
  onUnauthorized,
}: {
  accountId: string;
  profile: LearningProfile;
  refreshKey: number;
  route: string;
  onStartLesson: (enrollmentId: string, lessonId: string) => void;
  onEnrollCourse: (versionId: string, signal: AbortSignal) => Promise<unknown>;
  onNavigate: NavigateLearning;
  onUnauthorized: () => void;
}) {
  const [summary, setSummary] = useState<LearnerHome | null>(null);
  const [error, setError] = useState(false);
  const [reload, setReload] = useState(0);
  const [checkingIn, setCheckingIn] = useState(false);
  const [checkInError, setCheckInError] = useState(false);
  const checkInRequest = useRef<AbortController | null>(null);
  const heading = useRef<HTMLHeadingElement>(null);
  const unauthorized = useRef(onUnauthorized);
  unauthorized.current = onUnauthorized;

  useEffect(() => {
    heading.current?.focus();
  }, []);
  useEffect(() => {
    const request = new AbortController();
    setSummary(null);
    setError(false);
    setCheckingIn(false);
    setCheckInError(false);
    void api<LearnerHome>('/learner-home', undefined, request.signal)
      .then(value => {
        if (request.signal.aborted) return;
        if (value.accountId !== accountId) {
          unauthorized.current();
          return;
        }
        setSummary(value);
      })
      .catch(failure => {
        if (request.signal.aborted) return;
        if (failure instanceof ApiError && failure.status === 401)
          unauthorized.current();
        else setError(true);
      });
    return () => {
      request.abort();
      checkInRequest.current?.abort();
      checkInRequest.current = null;
    };
  }, [accountId, refreshKey, reload]);

  async function checkIn() {
    if (
      !summary?.studyDay.date ||
      summary.studyDay.checkedInAt ||
      checkInRequest.current
    )
      return;
    const request = new AbortController();
    checkInRequest.current = request;
    setCheckingIn(true);
    setCheckInError(false);
    try {
      const value = await api<{
        accountId: string;
        studyDay: LearnerHome['studyDay'];
      }>(
        '/study-day/check-in',
        { expectedAccountId: accountId, expectedDate: summary.studyDay.date },
        request.signal
      );
      if (request.signal.aborted) return;
      if (value.accountId !== accountId) {
        unauthorized.current();
        return;
      }
      setSummary(previous =>
        previous &&
        previous.accountId === accountId &&
        previous.studyDay.date === value.studyDay.date
          ? { ...previous, studyDay: value.studyDay }
          : previous
      );
    } catch (failure) {
      if (request.signal.aborted) return;
      if (
        failure instanceof ApiError &&
        (failure.status === 401 || failure.status === 403)
      )
        unauthorized.current();
      else if (failure instanceof ApiError && failure.status === 409)
        setReload(value => value + 1);
      else setCheckInError(true);
    } finally {
      if (checkInRequest.current === request) {
        checkInRequest.current = null;
        setCheckingIn(false);
      }
    }
  }

  return (
    <section
      className="learner-home"
      aria-labelledby="learner-home-title"
    >
      <div className="hero">
        <h1
          id="learner-home-title"
          ref={heading}
          tabIndex={-1}
        >
          Trang chủ học tập
        </h1>
        <p>Trình độ {profile.level}</p>
      </div>
      <h2>Hôm nay học gì?</h2>
      <nav
        className="home-modules"
        aria-label="Mô-đun học tập"
      >
        {modules.map(module => (
          <LearningLink
            key={module.href}
            href={module.href}
            onNavigate={onNavigate}
          >
            {module.label}
          </LearningLink>
        ))}
      </nav>
      {error && (
        <div className="panel">
          <p role="alert">Không tải được dữ liệu học tập.</p>
          <button
            type="button"
            className="secondary"
            onClick={() => setReload(value => value + 1)}
          >
            Thử lại
          </button>
        </div>
      )}
      {!error && !summary && <p role="status">Đang tải dữ liệu học tập…</p>}
      {summary && (
        <>
          <DailyPlanPanel
            key={accountId + ':' + route}
            accountId={accountId}
            route={route}
            refreshKey={refreshKey}
            onNavigate={onNavigate}
            onStartLesson={onStartLesson}
            onEnrollCourse={onEnrollCourse}
            onUnauthorized={onUnauthorized}
            onChanged={() => setReload(n => n + 1)}
          />
          <div className="home-work">
            <article className="panel">
              <h2>Mục tiêu hôm nay</h2>
              <p aria-label="Thời gian học hôm nay">
                {Math.floor(summary.studyDay.activeSeconds / 60)} phút{' '}
                {summary.studyDay.activeSeconds % 60} giây /{' '}
                {summary.studyDay.goalMinutes} phút
              </p>
              <progress
                aria-label="Tiến độ mục tiêu hôm nay"
                value={Math.min(
                  summary.studyDay.activeSeconds,
                  summary.studyDay.goalMinutes * 60
                )}
                max={summary.studyDay.goalMinutes * 60}
              />
              {summary.studyDay.goalReached && <p>Đã đạt mục tiêu hôm nay.</p>}
              <p>Chuỗi học tập · {summary.studyDay.streakDays} ngày</p>
              {summary.studyDay.date && (
                <div>
                  <button
                    type="button"
                    disabled={checkingIn || !!summary.studyDay.checkedInAt}
                    onClick={() => void checkIn()}
                  >
                    {summary.studyDay.checkedInAt
                      ? 'Đã điểm danh hôm nay'
                      : checkingIn
                        ? 'Đang điểm danh…'
                        : 'Điểm danh hôm nay'}
                  </button>
                  <p>
                    Điểm danh không cộng XP, thời gian học hoặc chuỗi học tập.
                  </p>
                  {checkInError && (
                    <p role="alert">Không thể điểm danh. Vui lòng thử lại.</p>
                  )}
                </div>
              )}
            </article>
            <article className="panel">
              <h2>Tiếp tục học</h2>
              {summary.openSession ? (
                <>
                  <p>{summary.openSession.lessonTitle}</p>
                  <LearningLink
                    href={
                      '/learn/session/' +
                      encodeURIComponent(summary.openSession.sessionId)
                    }
                    onNavigate={onNavigate}
                  >
                    Mở phiên học
                  </LearningLink>
                </>
              ) : (
                <p>Chưa có phiên học đang mở.</p>
              )}
            </article>
            <article className="panel">
              <h2>Ôn từ</h2>
              <p>{summary.dueVocabularyCount} từ đến hạn</p>
              <LearningLink
                href="/learn/vocabulary"
                onNavigate={onNavigate}
              >
                Mở kho từ và ôn tập
              </LearningLink>
            </article>
            <article className="panel">
              <h2>Lộ trình học tập</h2>
              {summary.pathSelection ? (
                <LearningLink
                  href={
                    '/learn/paths/' +
                    encodeURIComponent(
                      summary.pathSelection.curriculumVersionId
                    )
                  }
                  onNavigate={onNavigate}
                >
                  Mở lộ trình đang học
                </LearningLink>
              ) : (
                <LearningLink
                  href="/learn/paths"
                  onNavigate={onNavigate}
                >
                  Chọn lộ trình
                </LearningLink>
              )}
            </article>
          </div>
          <section
            className="panel"
            aria-labelledby="home-progress-title"
          >
            <h2 id="home-progress-title">Tiến độ gần đây</h2>
            <p>{summary.totalXp.toLocaleString('vi-VN')} XP đã ghi nhận</p>
            {summary.recentEnrollments.length === 0 ? (
              <p>Chưa ghi danh khóa học.</p>
            ) : (
              <ul>
                {summary.recentEnrollments.map(enrollment => (
                  <li key={enrollment.enrollmentId}>
                    <strong>
                      {enrollment.courseTitle} · Phiên bản{' '}
                      {enrollment.versionNumber}
                    </strong>
                    <p>
                      {enrollment.completedLessons}/{enrollment.totalLessons}{' '}
                      bài hoàn thành · Đã từng đạt {enrollment.passedLessons}{' '}
                      bài
                    </p>
                  </li>
                ))}
              </ul>
            )}
            <LearningLink
              href="/learn/progress"
              onNavigate={onNavigate}
            >
              Xem tiến độ học tập
            </LearningLink>
          </section>
        </>
      )}
    </section>
  );
}
