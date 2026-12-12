import type { Enrollment } from '../../../shared/types/Enrollment';

export type EnrollmentLookup = {
  accountId: string;
  enrollment: Enrollment | null;
};
