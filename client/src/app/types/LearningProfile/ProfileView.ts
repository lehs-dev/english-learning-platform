import type { LearningProfile } from './LearningProfile';

export type ProfileView = {
  accountId: string;
  profile: LearningProfile | null;
};
