export type Audit = {
  id: string;
  action: string;
  targetType: string;
  targetId: string | null;
  occurredAt: string;
  outcome: string;
};
