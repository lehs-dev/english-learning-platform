// Rates-only UI adapted from PR #35; never render raw numerator/denominator.
export type AnalyticsSummaryDto = {
  courseVersionId: string;
  periodStartUtc: string;
  periodEndUtc: string;
  completionRatePercent: number | null;
  errorRatePercent: number | null;
};
