import { useState } from 'react';
import { requestApi, useRemote } from '../../shared/api/useRemote.js';
import { useExclusiveAction } from '../../shared/hooks/useExclusiveAction.js';
import { courseHref } from './courseRoutes.js';

export function enrollInCourse(courseVersionId, expectedAccountId) {
  return requestApi('/enrollments', { courseVersionId, expectedAccountId });
}

const pageSize = 50;

function useLessonProgress(accountId, enrollmentId, lessons, lessonId) {
  const currentLesson =
    lessons?.findIndex(lesson => lesson.id === lessonId) ?? -1;
  const page = 1 + Math.floor(Math.max(0, currentLesson) / pageSize);
  const progress = useRemote(
    enrollmentId
      ? `/progress/${enrollmentId}/lessons?pageSize=${pageSize}&page=${page}`
      : null,
    accountId
  );
  const summary = useRemote(
    enrollmentId ? `/progress/${enrollmentId}/summary` : null,
    accountId
  );
  const items = progress.value?.items ?? [];
  return {
    summary,
    completed: new Set(
      items.filter(item => item.isCompleted).map(item => item.lessonId)
    ),
    lessonProgress: items.find(item => item.lessonId === lessonId),
  };
}

export function useEnrollment(id, account, lessonId, sessionOpen) {
  const enrollment = useRemote(
    account ? `/enrollments/${id}?includePinned=true` : null,
    account?.id
  );
  const currentEnrollment = enrollment.value?.enrollment;
  const enrollmentId =
    currentEnrollment?.status !== 'Withdrawn' ? currentEnrollment?.id : null;
  const coursePath = enrollmentId
    ? `/enrollments/${id}/outline`
    : `/catalog/${id}`;
  const course = useRemote(
    account && !enrollment.value && !enrollment.error ? null : coursePath,
    account?.id
  );

  const progress = useLessonProgress(
    account?.id,
    sessionOpen ? null : enrollmentId,
    course.value?.lessons,
    lessonId
  );
  const { busy, perform } = useExclusiveAction();
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');

  function enroll() {
    return perform(async () => {
      setError('');
      const enrolled = await enrollInCourse(id, account.id);
      if (enrolled.courseVersionId !== id)
        location.hash = courseHref(enrolled.courseVersionId);
      else {
        setNotice('Đã ghi danh. Mở một bài để bắt đầu học.');
        await enrollment.reload();
      }
    }, setError);
  }

  function start(targetLessonId) {
    if (!enrollmentId || !targetLessonId) return;
    return perform(async () => {
      setError('');
      const session = await requestApi(
        '/sessions',
        {
          enrollmentId,
          lessonId: targetLessonId,
          mode: 'Study',
          requestKey: crypto.randomUUID(),
        },
        account.id
      );

      location.hash = courseHref(id, targetLessonId, session.id);
    }, setError);
  }

  return {
    course,
    enrollment,
    enrollmentId,
    progress,
    enroll,
    start,
    busy,
    error,
    notice,
  };
}
