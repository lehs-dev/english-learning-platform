import type { PublicProfile } from './PublicProfile';

export type Profile = PublicProfile & {
  revision: string;
  status: string;
  reviewReason: string | null;
  visible: boolean;
  approved: PublicProfile | null;
};
