import type { Target } from './Target';

export type Task = {
  id: string;
  target: Target;
  status: 'Pending' | 'InProgress' | 'Completed' | 'Unavailable';
  reason: string | null;
};
