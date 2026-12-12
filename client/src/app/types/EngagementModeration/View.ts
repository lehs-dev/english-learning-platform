import type { Grant } from './Grant';

export type View = {
  learnerId: string;
  grants: Grant[];
  currentEventId: string | null;
  excluded: boolean;
  page: number;
  hasMore: boolean;
};
