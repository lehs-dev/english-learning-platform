import type { PublicProfile } from './PublicProfile';

export type Suggestions = Pick<
  PublicProfile,
  'introduction' | 'experience' | 'qualifications'
>;
