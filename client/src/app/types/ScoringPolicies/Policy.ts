export type Policy = {
  id: string;
  versionNumber: number;
  policyType: string;
  schemaVersion: number;
  config: { passThreshold: number };
  status: 'Draft' | 'Approved' | 'Active' | 'Retired';
  revision: string;
  createdAt: string;
  approvedAt: string | null;
  effectiveAt: string | null;
  retiredAt: string | null;
};
