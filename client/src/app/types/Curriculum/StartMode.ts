import type { SessionMode } from '../../../shared/types/SessionMode';

export type StartMode = Extract<SessionMode, 'Study' | 'Practice'>;
