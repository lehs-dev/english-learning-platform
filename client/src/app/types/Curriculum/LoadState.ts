import type { CurriculumDetail } from './CurriculumDetail';
import type { CurriculumList } from './CurriculumList';

export type LoadState =
  | { kind: 'list'; value: CurriculumList }
  | { kind: 'detail'; value: CurriculumDetail };
