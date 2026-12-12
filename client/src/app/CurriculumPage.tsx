import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type { Enrollment } from '../shared/api';
import { LearningLink } from './LearningLink';
import type { NavigateLearning } from './LearningLink';
import { vocabularyCollectionsPath } from './VocabularyCollectionPage';
import type { CurriculumDetail } from './types/Curriculum/CurriculumDetail';
import type { CurriculumItem } from './types/Curriculum/CurriculumItem';
import type { CurriculumList } from './types/Curriculum/CurriculumList';
import type { LaunchTarget } from './types/Curriculum/LaunchTarget';
import type { LoadState } from './types/Curriculum/LoadState';
import type { Operation } from './types/Curriculum/Operation';
import type { PathSelection } from './types/Curriculum/PathSelection';
import type { StartMode } from './types/Curriculum/StartMode';
import { resourceLabels } from './types/Curriculum/ResourceKind';

export const curriculumPath = '/learn/paths';
const levels = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];
const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function isCurriculumPath(path: string) {
  return (
    path === curriculumPath ||
    path.startsWith(curriculumPath + '/') ||
    path.startsWith(curriculumPath + '?')
  );
}

export function isCurriculumDetailLocation(
  location: unknown
): location is string {
  if (
    typeof location !== 'string' ||
    !location.startsWith(curriculumPath + '/')
  )
    return false;
  return guid.test(location.slice(curriculumPath.length + 1).split('?')[0]);
}

function browserPath(path: string, options: Record<string, string>) {
  const query = new URLSearchParams(
    Object.entries(options).filter(([, value]) => value)
  );
  return query.size ? path + '?' + query : path;
}

function versionPath(versionId: string, chapterId = '', level = '', page = '') {
  return browserPath(curriculumPath + '/' + encodeURIComponent(versionId), {
    chapter: chapterId,
    level,
    page,
  });
}

function curriculumError(error: unknown, fallback: string) {
  if (error instanceof ApiError) {
    if (error.status === 403) return 'Bạn không có quyền mở lộ trình này.';
    if (error.status === 404) {
      switch (error.code) {
        case 'curriculum.chapter_not_found':
          return 'Chương này không thuộc phiên bản lộ trình.';
        case 'curriculum.item_not_found':
          return 'Hoạt động này không còn khả dụng trong lộ trình đang chọn.';
        default:
          return 'Không tìm thấy phiên bản lộ trình hoặc học liệu.';
      }
    }
    if (error.status === 429)
      return 'Bạn đã gửi nhiều yêu cầu. Hãy thử lại sau.';
  }
  return fallback;
}

export function CurriculumPage({
  route,
  accountId,
  busy,
  onNavigate,
  onEnrollCourse,
  onStartLesson,
  onUnauthorized,
}: {
  route: string;
  accountId: string;
  busy: boolean;
  onNavigate: NavigateLearning;
  onEnrollCourse: (
    courseVersionId: string,
    signal: AbortSignal
  ) => Promise<Enrollment>;
  onStartLesson: (
    enrollmentId: string,
    lessonId: string,
    mode: StartMode
  ) => void;
  onUnauthorized: () => void;
}) {
  const url = new URL(route, window.location.origin);
  const isList = url.pathname === curriculumPath;
  const requestedVersion = isList
    ? ''
    : url.pathname.slice(curriculumPath.length + 1);
  const requestedChapter = url.searchParams.get('chapter');
  const level = url.searchParams.get('level') ?? '';
  const page = url.searchParams.get('page') ?? '1';
  const fromListPage = page === '1' ? '' : page;
  const listPath = browserPath(curriculumPath, { level, page: fromListPage });
  const [loaded, setLoaded] = useState<LoadState | null>(null);
  const [readError, setReadError] = useState('');
  const [actionError, setActionError] = useState('');
  const [notice, setNotice] = useState('');
  const [reload, setReload] = useState(0);
  const [pending, setPending] = useState<Operation | null>(null);
  const [working, setWorking] = useState(false);
  const activeAction = useRef<AbortController | null>(null);
  const heading = useRef<HTMLHeadingElement>(null);
  const confirmation = useRef<HTMLButtonElement>(null);
  const unauthorized = useRef(onUnauthorized);
  unauthorized.current = onUnauthorized;
  const detail = loaded?.kind === 'detail' ? loaded.value : null;
  const title = detail?.version.title ?? 'Lộ trình học tập';
  const currentVersion =
    detail?.selection?.curriculumVersionId === detail?.version.id && !!detail;

  useEffect(() => {
    heading.current?.focus();
    return () => activeAction.current?.abort();
  }, []);
  useEffect(() => {
    const previous = document.title;
    document.title = title + ' | EStudy';
    return () => {
      document.title = previous;
    };
  }, [title]);
  useEffect(() => {
    if (pending) confirmation.current?.focus();
  }, [pending]);
  useEffect(() => {
    if (loaded?.kind === 'detail' && url.hash.startsWith('#curriculum-item-')) {
      document.getElementById(url.hash.slice(1))?.focus();
    }
  }, [loaded, url.hash]);
  useEffect(() => {
    const controller = new AbortController();
    setLoaded(null);
    setReadError('');
    async function load() {
      try {
        if (isList) {
          const data = await api<CurriculumList>(
            browserPath('/curricula', { level, page }),
            undefined,
            controller.signal
          );
          if (controller.signal.aborted) return;
          if (data.accountId !== accountId) {
            unauthorized.current();
            return;
          }
          setLoaded({ kind: 'list', value: data });
        } else {
          if (
            !guid.test(requestedVersion) ||
            (requestedChapter !== null && !guid.test(requestedChapter))
          ) {
            setReadError('Liên kết lộ trình hoặc chương không hợp lệ.');
            return;
          }
          const endpoint = browserPath('/curricula/' + requestedVersion, {
            chapter: requestedChapter ?? '',
          });
          const data = await api<CurriculumDetail>(
            endpoint,
            undefined,
            controller.signal
          );
          if (controller.signal.aborted) return;
          if (data.accountId !== accountId) {
            unauthorized.current();
            return;
          }
          if (
            data.version.id.toLowerCase() !== requestedVersion.toLowerCase() ||
            (data.selectedChapterId?.toLowerCase() ?? null) !==
              (requestedChapter?.toLowerCase() ?? null)
          ) {
            throw new Error('Unexpected curriculum response.');
          }
          setLoaded({ kind: 'detail', value: data });
        }
      } catch (failure) {
        if (controller.signal.aborted) return;
        if (failure instanceof ApiError && failure.status === 401)
          unauthorized.current();
        else
          setReadError(
            curriculumError(
              failure,
              'Không tải được lộ trình. Vui lòng thử lại.'
            )
          );
      }
    }
    void load();
    return () => controller.abort();
  }, [
    accountId,
    isList,
    level,
    page,
    reload,
    requestedChapter,
    requestedVersion,
  ]);

  function perform(
    operation: (signal: AbortSignal) => Promise<void>,
    fallback: string
  ) {
    if (activeAction.current || busy) return;
    const request = new AbortController();
    activeAction.current = request;
    setWorking(true);
    setActionError('');
    setNotice('');
    void operation(request.signal)
      .catch(failure => {
        if (request.signal.aborted) return;
        if (failure instanceof ApiError) {
          if (
            failure.status === 401 ||
            failure.code === 'curriculum.account_changed' ||
            failure.code === 'learning.account_changed'
          ) {
            unauthorized.current();
            return;
          }
          if (failure.code === 'curriculum.selection_changed') {
            setPending(null);
            setReload(value => value + 1);
            setActionError(
              'Lộ trình đang chọn đã thay đổi. Hãy xem lại trước khi xác nhận.'
            );
            return;
          }
        }
        setActionError(curriculumError(failure, fallback));
      })
      .finally(() => {
        if (!request.signal.aborted) {
          activeAction.current = null;
          setWorking(false);
        }
      });
  }

  function selectVersion() {
    if (!detail) return;
    perform(async signal => {
      const result = await api<{ accountId: string; selection: PathSelection }>(
        '/curriculum-enrollments',
        {
          versionId: detail.version.id,
          expectedAccountId: accountId,
          expectedSelectionId: detail.selection?.id ?? null,
        },
        signal
      );
      if (signal.aborted) return;
      if (result.accountId !== accountId) {
        unauthorized.current();
        return;
      }
      if (result.selection.curriculumVersionId !== detail.version.id)
        throw new Error('Unexpected curriculum selection.');
      setPending(null);
      setNotice('Đã chọn lộ trình học tập.');
      setReload(value => value + 1);
    }, 'Không lưu được lựa chọn lộ trình.');
  }

  async function resolveItem(
    chapterId: string,
    item: CurriculumItem,
    signal: AbortSignal
  ) {
    if (!detail) return;
    const result = await api<{ accountId: string; target: LaunchTarget }>(
      '/curricula/' +
        detail.version.id +
        '/chapters/' +
        chapterId +
        '/items/' +
        item.id +
        '/launch',
      undefined,
      signal
    );
    if (signal.aborted) return;
    if (result.accountId !== accountId) {
      unauthorized.current();
      return;
    }
    if (result.target.kind !== item.kind)
      throw new Error('Unexpected resource type.');
    return result.target;
  }

  function openItem(chapterId: string, item: CurriculumItem, mode: StartMode) {
    perform(async signal => {
      const target = await resolveItem(chapterId, item, signal);
      if (!target || signal.aborted) return;
      if (target.kind === 'VocabularyGroup') {
        if (!target.vocabularyCollectionSlug || !target.vocabularyGroupId)
          throw new Error('Missing vocabulary group.');
        onNavigate(
          vocabularyCollectionsPath +
            '/' +
            encodeURIComponent(target.vocabularyCollectionSlug) +
            '/groups/' +
            encodeURIComponent(target.vocabularyGroupId)
        );
        return;
      }
      if (!target.courseVersionId || !target.lessonId)
        throw new Error('Missing lesson resource.');
      if (target.enrollmentId)
        onStartLesson(target.enrollmentId, target.lessonId, mode);
      else
        setPending({
          kind: 'enrollment',
          chapterId,
          item,
          mode,
          courseVersionId: target.courseVersionId,
        });
    }, 'Không mở được hoạt động trong lộ trình.');
  }

  function enrollCourse(operation: Extract<Operation, { kind: 'enrollment' }>) {
    perform(async signal => {
      const target = await resolveItem(
        operation.chapterId,
        operation.item,
        signal
      );
      if (!target || signal.aborted) return;
      if (
        target.courseVersionId !== operation.courseVersionId ||
        !target.lessonId
      )
        throw new Error('Unexpected lesson resource.');
      if (!target.enrollmentId)
        await onEnrollCourse(operation.courseVersionId, signal);
      if (signal.aborted) return;
      const enrolled = await resolveItem(
        operation.chapterId,
        operation.item,
        signal
      );
      if (!enrolled || signal.aborted) return;
      if (
        !enrolled.enrollmentId ||
        enrolled.courseVersionId !== operation.courseVersionId ||
        enrolled.lessonId !== target.lessonId
      ) {
        throw new Error('Missing pinned enrollment.');
      }
      setPending(null);
      onStartLesson(enrolled.enrollmentId, enrolled.lessonId, operation.mode);
    }, 'Không đăng ký hoặc mở được bài học.');
  }

  const chapter =
    detail?.chapters.find(ch => ch.id === detail.selectedChapterId) ??
    detail?.chapters[0];
  const nextChapter = detail?.chapters.find(ch =>
    ch.items.some(item => item.id === detail.nextItemId)
  );
  const nextItem = nextChapter?.items.find(
    item => item.id === detail?.nextItemId
  );
  const actionsDisabled = busy || working || pending !== null;
  return (
    <section
      className="curriculum"
      aria-labelledby="curriculum-title"
    >
      {!isList && (
        <LearningLink
          href={listPath}
          onNavigate={onNavigate}
        >
          Danh sách lộ trình
        </LearningLink>
      )}
      <h2
        id="curriculum-title"
        tabIndex={-1}
        ref={heading}
      >
        {title}
      </h2>
      {isList && (
        <label className="curriculum-level">
          Trình độ
          <select
            value={level.toUpperCase()}
            onChange={event =>
              onNavigate(
                browserPath(curriculumPath, { level: event.target.value })
              )
            }
          >
            <option value="">Tất cả trình độ</option>
            {levels.map(value => (
              <option key={value}>{value}</option>
            ))}
          </select>
        </label>
      )}
      {readError && (
        <div className="error">
          <p role="alert">{readError}</p>
          <button
            type="button"
            className="secondary"
            onClick={() => setReload(value => value + 1)}
          >
            Thử lại
          </button>
        </div>
      )}
      {!loaded && !readError && <p role="status">Đang tải lộ trình…</p>}
      {actionError && (
        <p
          role="alert"
          className="error"
        >
          {actionError}
        </p>
      )}
      {notice && (
        <p
          role="status"
          className="notice"
        >
          {notice}
        </p>
      )}
      {loaded?.kind === 'list' && (
        <>
          {loaded.value.selection && (
            <div className="panel">
              <LearningLink
                href={versionPath(
                  loaded.value.selection.curriculumVersionId,
                  '',
                  level,
                  fromListPage
                )}
                onNavigate={onNavigate}
              >
                Lộ trình đang học
              </LearningLink>
            </div>
          )}
          {loaded.value.items.length === 0 && (
            <p className="empty">Không có lộ trình phù hợp.</p>
          )}
          <div className="grid">
            {loaded.value.items.map(version => (
              <article
                className="panel curriculum-card"
                key={version.id}
              >
                <span className="tag">{version.level}</span>
                <h3>
                  <LearningLink
                    href={versionPath(version.id, '', level, fromListPage)}
                    onNavigate={onNavigate}
                  >
                    {version.title}
                  </LearningLink>
                </h3>
                <p>
                  Phiên bản {version.number}
                  {loaded.value.selection?.curriculumVersionId ===
                    version.id && <> · Đã chọn</>}
                </p>
              </article>
            ))}
          </div>
          {(Number(page) > 1 || loaded.value.hasMore) && (
            <nav
              className="actions"
              aria-label="Phân trang lộ trình"
            >
              <button
                type="button"
                className="secondary"
                disabled={Number(page) <= 1}
                onClick={() =>
                  onNavigate(
                    browserPath(curriculumPath, {
                      level,
                      page: String(Number(page) - 1),
                    })
                  )
                }
              >
                Trang trước
              </button>
              <span>Trang {page}</span>
              <button
                type="button"
                className="secondary"
                disabled={!loaded.value.hasMore}
                onClick={() =>
                  onNavigate(
                    browserPath(curriculumPath, {
                      level,
                      page: String(Number(page) + 1),
                    })
                  )
                }
              >
                Trang sau
              </button>
            </nav>
          )}
        </>
      )}
      {detail && (
        <>
          <div className="panel curriculum-overview">
            <div className="actions">
              <span className="tag">{detail.version.level}</span>
              <span>Phiên bản {detail.version.number}</span>
              {currentVersion && <strong>Đã chọn</strong>}
              {!currentVersion && detail.canSelect && (
                <button
                  type="button"
                  disabled={actionsDisabled}
                  onClick={() => setPending({ kind: 'selection' })}
                >
                  {detail.selection ? 'Đổi lộ trình' : 'Chọn lộ trình'}
                </button>
              )}
              {!currentVersion && !detail.canSelect && (
                <span>Lịch sử lộ trình</span>
              )}
            </div>
            {currentVersion && nextItem && nextChapter && (
              <p>
                Bài tiếp theo ·{' '}
                <LearningLink
                  href={
                    versionPath(
                      detail.version.id,
                      nextChapter.id,
                      level,
                      fromListPage
                    ) +
                    '#curriculum-item-' +
                    nextItem.id
                  }
                  onNavigate={onNavigate}
                >
                  {nextItem.title}
                </LearningLink>
              </p>
            )}
            {currentVersion && !nextItem && (
              <p>Hiện không có hoạt động tiếp theo.</p>
            )}
          </div>
          {pending && (
            <div
              className="panel"
              role="group"
              aria-label="Xác nhận thao tác lộ trình"
            >
              <p>
                {pending.kind === 'selection'
                  ? detail.selection
                    ? 'Chuyển sang lộ trình này và giữ lịch sử học của bạn?'
                    : 'Chọn phiên bản này làm lộ trình đang học?'
                  : 'Bạn cần đăng ký khóa học chứa bài này để bắt đầu.'}
              </p>
              <div className="actions">
                <button
                  ref={confirmation}
                  type="button"
                  disabled={working || busy}
                  onClick={() =>
                    pending.kind === 'selection'
                      ? selectVersion()
                      : enrollCourse(pending)
                  }
                >
                  {pending.kind === 'selection'
                    ? detail.selection
                      ? 'Xác nhận đổi lộ trình'
                      : 'Xác nhận chọn lộ trình'
                    : 'Đăng ký và mở bài học'}
                </button>
                <button
                  type="button"
                  className="secondary"
                  disabled={working}
                  onClick={() => setPending(null)}
                >
                  Hủy
                </button>
              </div>
            </div>
          )}
          {chapter ? (
            <div className="curriculum-layout">
              <nav
                className="panel curriculum-outline"
                aria-label="Các chương trong lộ trình"
              >
                <h3>Mục lục</h3>
                <ol>
                  {detail.chapters.map(item => (
                    <li key={item.id}>
                      <LearningLink
                        href={versionPath(
                          detail.version.id,
                          item.id,
                          level,
                          fromListPage
                        )}
                        current={chapter.id === item.id}
                        onNavigate={onNavigate}
                      >
                        {item.title}
                      </LearningLink>
                    </li>
                  ))}
                </ol>
              </nav>
              <section aria-labelledby="curriculum-chapter-title">
                <h3 id="curriculum-chapter-title">{chapter.title}</h3>
                {chapter.items.length === 0 && (
                  <p className="empty">Chương này chưa có hoạt động.</p>
                )}
                {chapter.items.map(item => (
                  <article
                    className="panel curriculum-item"
                    tabIndex={-1}
                    id={'curriculum-item-' + item.id}
                    key={item.id}
                  >
                    <span className="muted">{resourceLabels[item.kind]}</span>
                    <h4>{item.title}</h4>
                    <div className="actions">
                      <span className="tag">
                        {item.hasPassed
                          ? 'Đã đạt'
                          : item.isCompleted
                            ? 'Đã hoàn thành'
                            : item.isAvailable
                              ? 'Có thể học'
                              : 'Không khả dụng'}
                      </span>
                      {!item.isAvailable &&
                        (item.isCompleted || item.hasPassed) && (
                          <span className="tag">Không khả dụng</span>
                        )}
                      {currentVersion && detail.nextItemId === item.id && (
                        <span className="tag curriculum-next">
                          Bài tiếp theo
                        </span>
                      )}
                    </div>
                    {currentVersion && item.isAvailable && (
                      <div
                        className="actions curriculum-launch"
                        role="group"
                        aria-label={'Mở hoạt động ' + item.title}
                      >
                        {item.kind === 'VocabularyGroup' ? (
                          <button
                            type="button"
                            className="secondary"
                            disabled={actionsDisabled}
                            onClick={() => openItem(chapter.id, item, 'Study')}
                          >
                            Mở nhóm từ vựng
                          </button>
                        ) : (
                          <>
                            <button
                              type="button"
                              className="secondary"
                              disabled={actionsDisabled}
                              onClick={() =>
                                openItem(chapter.id, item, 'Study')
                              }
                            >
                              Học
                            </button>
                            <button
                              type="button"
                              className="secondary"
                              disabled={actionsDisabled}
                              onClick={() =>
                                openItem(chapter.id, item, 'Practice')
                              }
                            >
                              Luyện tập
                            </button>
                          </>
                        )}
                      </div>
                    )}
                  </article>
                ))}
              </section>
            </div>
          ) : (
            <p className="empty">Lộ trình này chưa có chương.</p>
          )}
        </>
      )}
    </section>
  );
}
