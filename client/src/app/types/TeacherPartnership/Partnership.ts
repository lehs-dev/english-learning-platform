import type { Teacher } from './Teacher';

export type Partnership = {
  accountId: string;
  teacher: Teacher | null;
  grant: { grantId: string; expiresAt: string } | null;
  notices: { id: string; kind: string; occurredAt: string }[];
};
