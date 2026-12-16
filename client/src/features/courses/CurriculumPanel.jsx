import { requestApi, useRemote } from '../../shared/api/useRemote.js';
import { useExclusiveAction } from '../../shared/hooks/useExclusiveAction.js';
import { LoadState } from '../../shared/ui/LoadState.jsx';
import { isRouteId, courseHref } from './courseRoutes.js';
import { enrollInCourse } from './useEnrollment.js';

export function CurriculumPanel({ account, parts, notify, refresh }) {
  const list = useRemote('/curricula', account.id);
  const versionId = isRouteId(parts[1])
    ? parts[1]
    : list.value?.selection?.curriculumVersionId;
  const details = useRemote(
    versionId ? '/curricula/' + versionId : null,
    account.id
  );

  const { busy, perform } = useExclusiveAction();
  const selected = list.value?.selection?.curriculumVersionId === versionId;

  async function select() {
    await requestApi('/curriculum-enrollments', {
      versionId,
      expectedAccountId: account.id,
      expectedSelectionId: list.value?.selection?.id || null,
    });
    await list.reload();
    await details.reload();
    await refresh();
    notify('Đã chọn giáo trình.');
  }

  async function launch(chapter, item) {
    const { target } = await requestApi(
      '/curricula/' +
        versionId +
        '/chapters/' +
        chapter +
        '/items/' +
        item +
        '/launch',
      undefined,
      account.id
    );
    if (target.vocabularyGroupId) {
      location.hash = '/tu-vung/giao-trinh-' + target.vocabularyGroupId;
      return;
    }
    if (!target.enrollmentId) {
      const enrolled = await enrollInCourse(target.courseVersionId, account.id);
      if (enrolled.courseVersionId !== target.courseVersionId) {
        location.hash = courseHref(enrolled.courseVersionId);
        return;
      }
    }
    location.hash = courseHref(target.courseVersionId, target.lessonId);
  }

  return (
    <section className="study-card">
      <h2>Giáo trình EStudy</h2>
      <LoadState remote={list} />
      <LoadState remote={details} />
      <div
        className="study-modes"
        aria-label="Giáo trình"
      >
        {list.value?.items.map(item => (
          <a
            className={'btn' + (item.id === versionId ? ' dark' : '')}
            key={item.id}
            aria-current={item.id === versionId ? 'page' : undefined}
            href={'#/lo-trinh/' + item.id}
          >
            {item.title} · {item.level}
          </a>
        ))}
      </div>
      {list.value?.items.length === 0 && <p>Chưa có giáo trình xuất bản.</p>}
      {details.value && (
        <>
          <h3>{details.value.version.title}</h3>
          {!selected && (
            <button
              className="btn dark"
              disabled={busy || !details.value.canSelect}
              onClick={() => perform(select, notify)}
            >
              {busy ? 'Đang cập nhật…' : 'Chọn giáo trình'}
            </button>
          )}
          {details.value.chapters.map(chapter => (
            <div key={chapter.id}>
              <h4>{chapter.title}</h4>
              <div className="study-grid">
                {chapter.items.map(item => (
                  <button
                    className="study-tile"
                    key={item.id}
                    type="button"
                    disabled={busy || !item.isAvailable || !selected}
                    onClick={() =>
                      perform(() => launch(chapter.id, item.id), notify)
                    }
                  >
                    <span className="study-tile-icon">
                      {item.isCompleted ? '✅' : '📘'}
                    </span>
                    <div>
                      <b>{item.title}</b>
                      <small>
                        {item.hasPassed
                          ? 'Đã đạt'
                          : item.isCompleted
                            ? 'Đã học'
                            : item.isAvailable
                              ? 'Chưa hoàn thành'
                              : 'Tạm ẩn'}
                      </small>
                    </div>
                    <span>›</span>
                  </button>
                ))}
              </div>
            </div>
          ))}
        </>
      )}
    </section>
  );
}
