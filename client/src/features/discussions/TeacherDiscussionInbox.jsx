import { useState } from 'react';
import { useRemote } from '../../shared/api/useRemote.js';
import { dateTimeFormatter } from '../../shared/formatting/dateTime.js';
import { CourseDiscussion } from './CourseDiscussion.jsx';
import { DiscussionLoadState } from './DiscussionLoadState.jsx';
import { DiscussionPagination } from './DiscussionPagination.jsx';

export function TeacherDiscussionInbox({ accountId, versionId, lessonId }) {
  const [page, setPage] = useState(1);
  const remote = useRemote(
    !versionId ? `/teacher/demo/discussions?page=${page}` : null,
    accountId
  );
  if (versionId && lessonId)
    return (
      <>
        <a
          className="btn"
          href="#/teacher/discussion"
        >
          ← Bình luận cần trả lời
        </a>
        <CourseDiscussion
          key={versionId + lessonId}
          {...{ versionId, lessonId, accountId }}
        />
      </>
    );
  return (
    <section className="study-card">
      <h2>Bình luận cần trả lời</h2>
      <DiscussionLoadState remote={remote} />
      {remote.value?.items.length === 0 && (
        <p>Chưa có bình luận cần phản hồi.</p>
      )}
      {remote.value?.items.map(row => (
        <article
          className="academic-comment"
          key={row.id}
        >
          <a
            href={`#/teacher/discussion/${row.courseVersionId}/${row.lessonId}`}
          >
            {row.courseTitle} · {row.lessonTitle}
          </a>
          <p className="academic-comment-text">{row.text}</p>
          <small>{dateTimeFormatter.format(new Date(row.createdAt))}</small>
        </article>
      ))}
      {(page > 1 || remote.value?.hasMore) && (
        <DiscussionPagination
          {...{
            page,
            setPage,
            hasMore: remote.value?.hasMore,
            busy: remote.loading,
          }}
        />
      )}
    </section>
  );
}
