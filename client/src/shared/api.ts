import type { LearnerVocabularyItem } from './types/LearnerVocabularyItem';
import { ApiError } from './ApiError';

export type { Actor } from './types/Actor';
export type { AnswerResult } from './types/AnswerResult';
export type { AssistanceResult } from './types/AssistanceResult';
export type { CatalogItem } from './types/CatalogItem';
export type { CatalogPage } from './types/CatalogPage';
export type { CourseBlock } from './types/CourseBlock';
export type { CourseExercise } from './types/CourseExercise';
export type { CourseLesson } from './types/CourseLesson';
export type { CoursePreview } from './types/CoursePreview';
export type { CourseSection } from './types/CourseSection';
export type { CourseTopic } from './types/CourseTopic';
export type { Course } from './types/Course';
export type { Enrollment } from './types/Enrollment';
export type { LearnerVocabularyItem } from './types/LearnerVocabularyItem';
export type { SessionActivity } from './types/SessionActivity';
export type { SessionMode } from './types/SessionMode';
export type { Session } from './types/Session';
export type { VocabularyCollectionDetail } from './types/VocabularyCollectionDetail';
export type { VocabularyCollectionGroup } from './types/VocabularyCollectionGroup';
export type { VocabularyCollection } from './types/VocabularyCollection';
export type { VocabularyEntry } from './types/VocabularyEntry';
export type { VocabularyResultPage } from './types/VocabularyResultPage';
export { ApiError } from './ApiError';

export async function api<T>(
  path: string,
  body?: object,
  signal?: AbortSignal,
  accountId?: string,
  format: 'json' | 'blob' = 'json'
): Promise<T> {
  const headers: Record<string, string> = {
    Accept:
      format === 'blob'
        ? 'audio/wav, application/problem+json'
        : 'application/json',
  };
  if (accountId) headers['X-EStudy-Account'] = accountId;
  if (body !== undefined) {
    const csrf = await fetch('/api/v1/auth/csrf', {
      credentials: 'same-origin',
      cache: 'no-store',
      signal,
    });
    if (!csrf.ok) throw new ApiError(csrf.status, 'Không lấy được CSRF token.');
    const { token } = (await csrf.json()) as { token: string };
    headers['X-CSRF-TOKEN'] = token;
    headers['Content-Type'] = 'application/json';
  }
  const response = await fetch('/api/v1' + path, {
    method: body === undefined ? 'GET' : 'POST',
    headers,
    credentials: 'same-origin',
    cache: 'no-store',
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  });
  if (!response.ok) {
    const error = (await response.json().catch(() => ({}))) as {
      title?: string;
      message?: string;
      code?: string;
      existingMode?: string;
    };
    throw new ApiError(
      response.status,
      error.title ?? error.message ?? `Yêu cầu thất bại (${response.status}).`,
      error.code ?? null,
      error.existingMode ?? null
    );
  }
  if (response.status === 204) return undefined as T;
  return (
    format === 'blob' ? await response.blob() : await response.json()
  ) as T;
}

export async function addVocabularyEntry(
  entryId: string,
  accountId: string,
  signal?: AbortSignal
) {
  const item = await api<LearnerVocabularyItem>(
    '/vocabulary/' + encodeURIComponent(entryId) + '/add',
    { expectedAccountId: accountId },
    signal
  );
  if (item.entryId !== entryId) throw new Error('Phản hồi không đúng mục từ.');
  return item;
}
