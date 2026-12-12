import type { PathSelection } from './PathSelection';
import type { PathVersion } from './PathVersion';

export type CurriculumList = {
  accountId: string;
  items: PathVersion[];
  selection: PathSelection | null;
  hasMore: boolean;
};
