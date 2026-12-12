import type { ActivityResult } from '../../../shared/types/ActivityRenderer/ActivityResult';

export type Simulation = ActivityResult & {
  exerciseId: string;
  simulated: boolean;
};
