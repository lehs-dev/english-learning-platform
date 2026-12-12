import type { ResourceKind } from './ResourceKind';

export type CurriculumItem = {
  id: string;
  title: string;
  position: number;
  kind: ResourceKind;
  isAvailable: boolean;
  isCompleted: boolean;
  hasPassed: boolean;
};
