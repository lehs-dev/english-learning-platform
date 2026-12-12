import type { Target } from './Target';

export type Launch = {
  accountId: string;
  planId: string;
  taskId: string;
  target: Target;
  openSessionId: string | null;
  meaning: string | null;
};
