import type { Chapter } from './Chapter';
import type { PathSelection } from './PathSelection';
import type { PathVersion } from './PathVersion';

export type CurriculumDetail = {
  accountId: string;
  version: PathVersion;
  chapters: Chapter[];
  nextItemId: string | null;
  selection: PathSelection | null;
  selectedChapterId: string | null;
  canSelect: boolean;
};
