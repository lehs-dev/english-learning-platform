import type { ResourceKind } from './ResourceKind';

export type LaunchTarget = {
  kind: ResourceKind;
  courseVersionId: string | null;
  lessonId: string | null;
  vocabularyCollectionSlug: string | null;
  vocabularyGroupId: string | null;
  enrollmentId: string | null;
};
