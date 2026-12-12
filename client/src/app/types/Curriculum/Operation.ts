import type { CurriculumItem } from './CurriculumItem';
import type { StartMode } from './StartMode';

export type Operation =
  | { kind: 'selection' }
  | {
      kind: 'enrollment';
      chapterId: string;
      item: CurriculumItem;
      mode: StartMode;
      courseVersionId: string;
    };
