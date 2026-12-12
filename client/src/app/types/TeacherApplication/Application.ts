import type { Fields } from './Fields';

export type Application = Fields & {
  id: string;
  revision: string;
  previousApplicationId: string | null;
  status: 'Pending' | 'Rejected' | 'Approved';
  submittedAt: string;
  decidedAt: string | null;
  decisionReason: string | null;
};
