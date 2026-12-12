import type { Item } from './Item';

export type Detail = {
  item: Item;
  reason: string | null;
  decisionReason: string | null;
  outcome: string | null;
  candidates: { id: string; label: string }[];
  canAssign: boolean;
  canInvestigate: boolean;
  canResolve: boolean;
  canDismiss: boolean;
  remediations: { action: string; targetRevision: string }[];
};
