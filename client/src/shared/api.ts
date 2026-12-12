import type { QuizQuestion, QuizReview } from './ActivityRenderer';

export type Actor = { id: string; permissions: string[]; accountKind?: string };
export type CourseTopic = { slug: string; name: string };
export type CourseExercise = {
  id: string;
  type: string;
  evaluatorVersion: string;
  answer: any;
  feedback: string | null;
  required: boolean;
  maxPoints: number
};
export type CourseBlock = {
  id: string;
  type: string;
  position: number;
  schemaVersion: string;
  payload: any;
  exercise: CourseExercise | null
};
export type CourseLesson = {
  id: string;
  sectionId: string;
  title: string;
  position: number;
  blocks: CourseBlock[];
  passThresholdOverride?: number | null
};
export type CourseSection = {
  id: string;
  title: string;
  objective: string | null;
  position: number;
  isDefault: boolean;
  lessons: CourseLesson[]
};
export type Course = {
  id: string;
  courseId: string;
  title: string;
  level: string;
  status: string;
  revision: string;
  reviewNote: string | null;
  summary: string | null;
  objective: string | null;
  topics: CourseTopic[];
  lessons: CourseLesson[];
  sections: CourseSection[];
  versionNumber?: number;
  basedOnVersionId?: string | null;
  passThresholdOverride?: number | null
};
export type CatalogItem = { id: string; title: string; level: string; publishedAt: string | null };
export type CatalogPage = {
  items: CatalogItem[];
  total: number;
  page: number;
  pageSize: number;
  totalPages: number
};
type LessonContentCounts = { quizCount: number; videoCount: number; audioCount: number };
export type CoursePreview = LessonContentCounts & {
  id: string;
  courseId: string;
  title: string;
  level: string;
  publishedAt: string | null;
  lessonCount: number;
  lessons: ({ id: string; title: string; position: number } & LessonContentCounts)[]
};
export type Enrollment = {
  id: string;
  courseVersionId: string;
  courseId: string;
  title: string;
  level: string;
  status: string;
  enrolledAt: string;
  isCompleted?: boolean | null
};
export type SessionMode = 'Study' | 'Practice' | 'Test';
export type SessionActivity = {
  blockId: string | null;
  exerciseId: string | null;
  position: number;
  type: 'Instruction' | 'Exercise';
  schemaVersion: string;
  evaluatorVersion: string | null;
  payload: {
    hasVideo?: boolean;
    text?: string;
    prompt?: string;
    options?: { id: string; text: string }[];
    questions?: QuizQuestion[]
  };
  required: boolean;
  maxPoints: number;
  acknowledgedAt?: string | null;
  canRequestHint?: boolean;
  canReveal?: boolean;
  hint?: string[] | null;
  revealedAnswer?: string[] | null
};
export type AnswerResult = {
  submissionId: string;
  exerciseId: string;
  attemptNumber: number;
  revision: string;
  occurredAt: string;
  evaluatorVersion: string;
  correct: boolean | null;
  earnedPoints: number | null;
  maxPoints: number;
  feedback: string | null;
  quizReview?: QuizReview[] | null
};
export type AssistanceResult = {
  exerciseId: string;
  kind: 'Hint' | 'Reveal';
  revision: string;
  occurredAt: string;
  content: string[]
};
export type Session = {
  id: string;
  enrollmentId: string;
  courseVersionId: string;
  lessonId: string;
  lessonTitle: string;
  lessonInstruction: string;
  mode: string;
  status: string;
  cursor: number;
  effectivePassThreshold: number;
  thresholdSource: string;
  startedAt: string;
  lastActivityAt: string;
  revision: string;
  pausedAt?: string | null;
  activities?: SessionActivity[];
  latestAttempts?: AnswerResult[];
  quizAttempts?: AnswerResult[] | null;
  isCourseLesson?: boolean;
  snapshotVersion?: number | null;
  activityCount?: number;
  currentActivity?: SessionActivity | null;
  modeSettings?: { idleTimeoutSeconds: number; attemptSelection: string } | null
};
export type VocabularyEntry = {
  id: string;
  displayTerm: string;
  normalizedTerm: string;
  languageCode: string;
  senseKey: string;
  meaning: string;
  partOfSpeech: string | null;
  ipa: string | null;
  example: string | null;
  source: string;
  licenseCode: string;
  attribution: string;
  audioUrl: string | null;
  audioAccent: string | null;
  audioSource: string | null;
  audioLicenseCode: string | null;
  audioAttribution: string | null;
};
export type LearnerVocabularyItem = {
  id: string;
  entryId: string;
  stage: number;
  dueAt: string;
  addedAt: string;
  policyVersion: string;
  isSuspended: boolean;
  revision: string;
};
export type VocabularyResultPage<T> = { accountId: string; items: T[]; hasMore: boolean };
export type VocabularyCollection = { id: string; slug: string; title: string };
export type VocabularyCollectionGroup = {
  id: string;
  title: string;
  level: string;
  topicSlug: string;
  position: number
};
export type VocabularyCollectionDetail = {
  accountId: string;
  collection: VocabularyCollection;
  groups: VocabularyCollectionGroup[];
};
export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
    public code: string | null = null,
    public existingMode: string | null = null
  ) {
    super(message);
  }
}
export async function api<T>(
  path: string,
  body?: object,
  signal?: AbortSignal,
  accountId?: string,
  format: 'json' | 'blob' = 'json'
): Promise<T> {
  const headers: Record<string, string> = {
    Accept: format === 'blob' ? 'audio/wav, application/problem+json' : 'application/json'
  };
  if (accountId) headers['X-EStudy-Account'] = accountId;
  if (body !== undefined) {
    const csrf = await fetch('/api/v1/auth/csrf', {
      credentials: 'same-origin',
      cache: 'no-store',
      signal
    });
    if (!csrf.ok) throw new ApiError(csrf.status, 'Không lấy được CSRF token.');
    const { token } = await csrf.json() as { token: string };
    headers['X-CSRF-TOKEN'] = token;
    headers['Content-Type'] = 'application/json';
  }
  const response = await fetch('/api/v1' + path, {
    method: body === undefined ? 'GET' : 'POST',
    headers,
    credentials: 'same-origin',
    cache: 'no-store',
    body: body === undefined ? undefined : JSON.stringify(body),
    signal
  });
  if (!response.ok) {
    const error = await response.json().catch(() => ({})) as {
      title?: string;
      message?: string;
      code?: string;
      existingMode?: string
    };
    throw new ApiError(
      response.status,
      error.title ?? error.message ?? `Yêu cầu thất bại (${response.status}).`,
      error.code ?? null,
      error.existingMode ?? null
    );
  }
  if (response.status === 204) return undefined as T;
  return (format === 'blob' ? await response.blob() : await response.json()) as T;
}

export async function addVocabularyEntry(entryId: string, accountId: string, signal?: AbortSignal) {
  const item = await api<LearnerVocabularyItem>(
    '/vocabulary/' + encodeURIComponent(entryId) + '/add',
    { expectedAccountId: accountId },
    signal
  );
  if (item.entryId !== entryId) throw new Error('Phản hồi không đúng mục từ.');
  return item;
}
