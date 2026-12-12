import type { ProgressPage } from './ProgressPage';

export type Load<T> =
  | { key: string; status: 'loading' }
  | { key: string; status: 'error'; message: string }
  | { key: string; status: 'ready'; data: ProgressPage<T> };
