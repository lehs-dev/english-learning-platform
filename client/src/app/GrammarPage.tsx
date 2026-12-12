import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type {
  CatalogPage,
  CoursePreview,
  Enrollment,
  SessionMode,
} from '../shared/api';
import { LearningLink } from './LearningLink';
import type { NavigateLearning } from './LearningLink';
import type { ProgressLesson, ProgressPage } from './ProgressPage';
import type { EnrollmentLookup } from './types/Grammar/EnrollmentLookup';
import type { Enroll } from './types/Grammar/Enroll';
import type { StartLesson } from './types/Grammar/StartLesson';
import { GrammarAccountChanged } from './GrammarAccountChanged';

export const grammarPath = '/learn/grammar';
const grammarCatalogQuery = 'topic=grammar';
const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
const modes: ReadonlyArray<readonly [SessionMode, string]> = [
  ['Study', 'Học'],
  ['Practice', 'Luyện tập'],
  ['Test', 'Kiểm tra'],
];

export function isGrammarPath(path: string) {
  return (
    path === grammarPath ||
    path.startsWith(grammarPath + '/') ||
    path.startsWith(grammarPath + '?')
  );
}

export function grammarVersionPath(versionId: string) {
  return grammarPath + '/' + encodeURIComponent(versionId);
}

function listPath(level: string, page = 1) {
  const query = new URLSearchParams();
  if (level) query.set('level', level);
  if (page > 1) query.set('page', String(page));
  return query.size ? grammarPath + '?' + query : grammarPath;
}

function useHeading(title: string) {
  const heading = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    heading.current?.focus();
  }, []);
  useEffect(() => {
    const previous = document.title;
    document.title = title + ' | EStudy';
    return () => {
      document.title = previous;
    };
  }, [title]);
  return heading;
}

function LoadError({ message, retry }: { message: string; retry: () => void }) {
  return (
    <div className="error">
      <p role="alert">{message}</p>
      <button
        type="button"
        className="secondary"
        onClick={retry}
      >
        Thử lại
      </button>
    </div>
  );
}

function GrammarCatalog({
  url,
  onNavigate,
}: {
  url: URL;
  onNavigate: NavigateLearning;
}) {
  const level = url.searchParams.get('level') ?? '';
  const page = url.searchParams.get('page') ?? '1';
  const heading = useHeading('Ngữ pháp');
  const [catalog, setCatalog] = useState<CatalogPage | null>(null);
  const [error, setError] = useState('');
  const [reload, setReload] = useState(0);

  useEffect(() => {
    const request = new AbortController();
    const query = new URLSearchParams({ topic: 'grammar', page });
    if (level) query.set('level', level);
    setError('');
    setCatalog(null);
    void api<CatalogPage>('/catalog?' + query, undefined, request.signal)
      .then(result => {
        if (!request.signal.aborted) setCatalog(result);
      })
      .catch(() => {
        if (!request.signal.aborted)
          setError('Không tải được danh sách bài ngữ pháp.');
      });
    return () => request.abort();
  }, [level, page, reload]);

  return (
    <section
      className="grammar"
      aria-labelledby="grammar-title"
    >
      <h2
        id="grammar-title"
        tabIndex={-1}
        ref={heading}
      >
        Ngữ pháp
      </h2>
      <label className="grammar-level">
        Trình độ
        <select
          value={level.toUpperCase()}
          onChange={event => onNavigate(listPath(event.target.value))}
        >
          <option value="">Tất cả trình độ</option>
          {levels.map(value => (
            <option key={value}>{value}</option>
          ))}
        </select>
      </label>
      {error && (
        <LoadError
          message={error}
          retry={() => setReload(value => value + 1)}
        />
      )}
      {!catalog && !error && <p role="status">Đang tải bài ngữ pháp…</p>}
      {catalog && catalog.items.length === 0 && (
        <p className="empty">Không có bài ngữ pháp ở trình độ này.</p>
      )}
      {catalog && catalog.items.length > 0 && (
        <div className="grid">
          {catalog.items.map(course => (
            <article
              key={course.id}
              className="panel grammar-card"
            >
              <span className="tag">{course.level}</span>
              <h3>
                <LearningLink
                  href={grammarVersionPath(course.id) + url.search}
                  onNavigate={onNavigate}
                >
                  {course.title}
                </LearningLink>
              </h3>
            </article>
          ))}
        </div>
      )}
      {catalog && (catalog.totalPages > 1 || catalog.page > 1) && (
        <nav
          className="actions"
          aria-label="Phân trang ngữ pháp"
        >
          <button
            type="button"
            className="secondary"
            disabled={catalog.page <= 1}
            onClick={() => onNavigate(listPath(level, catalog.page - 1))}
          >
            Trang trước
          </button>
          <span>Trang {catalog.page}</span>
          <button
            type="button"
            className="secondary"
            disabled={catalog.page >= catalog.totalPages}
            onClick={() => onNavigate(listPath(level, catalog.page + 1))}
          >
            Trang sau
          </button>
        </nav>
      )}
    </section>
  );
}

async function loadLessonProgress(
  accountId: string,
  enrollmentId: string,
  signal: AbortSignal
) {
  const lessons = new Map<string, ProgressLesson>();
  let page = 1;
  let hasMore: boolean;
  do {
    const result = await api<ProgressPage<ProgressLesson>>(
      '/progress/' +
        encodeURIComponent(enrollmentId) +
        '/lessons?pageSize=50&page=' +
        page,
      undefined,
      signal
    );
    if (result.accountId !== accountId) throw new GrammarAccountChanged();
    for (const lesson of result.items) lessons.set(lesson.lessonId, lesson);
    hasMore = result.hasMore;
    page++;
  } while (hasMore);
  return lessons;
}

function progressLabel(lesson: ProgressLesson) {
  if (lesson.hasPassed) return 'Đã đạt';
  if (lesson.isCompleted) return 'Đã hoàn thành';
  if (lesson.openSessionId) return 'Đang học';
  return 'Chưa học';
}

function GrammarDetail({
  versionId,
  back,
  accountId,
  signedIn,
  busy,
  onNavigate,
  onEnroll,
  onOnboard,
  onStartLesson,
  onUnauthorized,
}: {
  versionId: string;
  back: string;
  accountId?: string;
  signedIn: boolean;
  busy: boolean;
  onNavigate: NavigateLearning;
  onEnroll: Enroll;
  onOnboard: () => void;
  onStartLesson: StartLesson;
  onUnauthorized: () => void;
}) {
  const [course, setCourse] = useState<CoursePreview | null>(null);
  const [enrollment, setEnrollment] = useState<Enrollment | null | undefined>();
  const [progress, setProgress] = useState<Map<string, ProgressLesson> | null>(
    null
  );
  const [courseError, setCourseError] = useState('');
  const [progressError, setProgressError] = useState('');
  const [reload, setReload] = useState(0);
  const title = course?.title ?? 'Ngữ pháp';
  const heading = useHeading(title);
  const unauthorized = useRef(onUnauthorized);
  unauthorized.current = onUnauthorized;
  const refresh = () => setReload(value => value + 1);

  useEffect(() => {
    const request = new AbortController();
    const { signal } = request;
    const id = encodeURIComponent(versionId);
    setCourseError('');
    setProgressError('');
    setCourse(null);
    setProgress(null);
    setEnrollment(undefined);

    async function load() {
      try {
        const material = await api<CoursePreview>(
          '/catalog/' + id + '?' + grammarCatalogQuery,
          undefined,
          signal
        );
        if (signal.aborted) return;
        if (material.id.toLowerCase() !== versionId.toLowerCase())
          throw new Error('Unexpected course version.');
        setCourse(material);
      } catch (failure) {
        if (signal.aborted) return;
        setCourseError(
          failure instanceof ApiError && failure.status === 404
            ? 'Không tìm thấy bài ngữ pháp đang xuất bản.'
            : 'Không tải được bài ngữ pháp.'
        );
        return;
      }
      if (!accountId) return;
      try {
        const owned = await api<EnrollmentLookup>(
          '/enrollments/' + id,
          undefined,
          signal
        );
        if (signal.aborted) return;
        if (owned.accountId !== accountId) throw new GrammarAccountChanged();
        if (
          owned.enrollment &&
          owned.enrollment.courseVersionId.toLowerCase() !==
            versionId.toLowerCase()
        ) {
          throw new Error('Unexpected enrollment version.');
        }
        setEnrollment(owned.enrollment);
        if (!owned.enrollment) return;
        const lessons = await loadLessonProgress(
          accountId,
          owned.enrollment.id,
          signal
        );
        if (!signal.aborted) setProgress(lessons);
      } catch (failure) {
        if (signal.aborted) return;
        if (
          failure instanceof GrammarAccountChanged ||
          (failure instanceof ApiError && failure.status === 401)
        ) {
          unauthorized.current();
        } else setProgressError('Không tải được tiến độ ngữ pháp.');
      }
    }
    void load();
    return () => request.abort();
  }, [accountId, versionId, reload]);

  return (
    <section
      className="grammar"
      aria-labelledby="grammar-title"
    >
      <LearningLink
        href={back}
        onNavigate={onNavigate}
      >
        Danh sách ngữ pháp
      </LearningLink>
      <h2
        id="grammar-title"
        tabIndex={-1}
        ref={heading}
      >
        {title}
      </h2>
      {courseError && (
        <LoadError
          message={courseError}
          retry={refresh}
        />
      )}
      {!course && !courseError && <p role="status">Đang tải bài ngữ pháp…</p>}
      {course && (
        <>
          <div className="actions">
            <span className="tag">{course.level}</span>
            {enrollment === null && (
              <button
                type="button"
                disabled={busy}
                onClick={() => onEnroll(course.id, refresh)}
              >
                Đăng ký học
              </button>
            )}
            {signedIn && !accountId && (
              <button
                type="button"
                onClick={onOnboard}
              >
                Hoàn thành hồ sơ để đăng ký học
              </button>
            )}
          </div>
          {!signedIn && <p>Đăng nhập để đăng ký học.</p>}
          {progressError && (
            <LoadError
              message={progressError}
              retry={refresh}
            />
          )}
          {accountId && enrollment !== null && !progress && !progressError && (
            <p role="status">Đang tải tiến độ ngữ pháp…</p>
          )}
          {course.lessons.length === 0 && (
            <p className="empty">Chưa có bài học trong chủ đề này.</p>
          )}
          {course.lessons.map(lesson => {
            const facts = progress?.get(lesson.id);
            const status = facts
              ? progressLabel(facts)
              : enrollment === null
                ? 'Chưa học'
                : null;
            return (
              <article
                className="panel grammar-lesson"
                key={lesson.id}
              >
                <h3>{lesson.title}</h3>
                {status && <span className="tag">{status}</span>}
                {enrollment && (
                  <div
                    className="actions"
                    role="group"
                    aria-label={'Chế độ học: ' + lesson.title}
                  >
                    {modes.map(([mode, label]) => (
                      <button
                        key={mode}
                        type="button"
                        className="secondary"
                        disabled={busy}
                        onClick={() =>
                          onStartLesson(enrollment.id, lesson.id, mode)
                        }
                      >
                        {label}
                      </button>
                    ))}
                  </div>
                )}
              </article>
            );
          })}
        </>
      )}
    </section>
  );
}

export function GrammarPage({
  route,
  onNavigate,
  ...detail
}: {
  route: string;
  accountId?: string;
  signedIn: boolean;
  busy: boolean;
  onNavigate: NavigateLearning;
  onEnroll: Enroll;
  onOnboard: () => void;
  onStartLesson: StartLesson;
  onUnauthorized: () => void;
}) {
  const url = new URL(route, window.location.origin);
  if (url.pathname === grammarPath)
    return (
      <GrammarCatalog
        url={url}
        onNavigate={onNavigate}
      />
    );
  const versionId = url.pathname.slice(grammarPath.length + 1);
  return (
    <GrammarDetail
      {...detail}
      versionId={versionId}
      back={grammarPath + url.search}
      onNavigate={onNavigate}
    />
  );
}
