export type PublicProfile = {
  id: string;
  displayName: string;
  introduction: string;
  specialties: string;
  experience: string;
  levels: string[];
  qualifications?: string | null;
  hasAvatar?: boolean;
};
