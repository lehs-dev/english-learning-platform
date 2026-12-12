import type { Task } from './Task';

export type Plan = {
  id: string;
  revision: string;
  goalMinutes: number;
  timeZoneId: string;
  state: 'Empty' | 'Partial' | 'Full';
  estimatedSeconds: number;
  tasks: Task[];
  skipped: { scope: string; reason: string }[];
};
