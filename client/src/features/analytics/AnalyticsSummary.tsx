// Rates-only UI adapted from PR #35; never render raw numerator/denominator.
export type AnalyticsSummaryDto = {
  courseVersionId: string;
  periodStartUtc: string;
  periodEndUtc: string;
  completionRatePercent: number | null;
  errorRatePercent: number | null;
};
const format = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 });
const date = new Intl.DateTimeFormat('vi-VN', { timeZone: 'UTC', dateStyle: 'medium' });
export function AnalyticsSummary({ result }: { result: AnalyticsSummaryDto }) {
  return <section aria-label="Thống kê phiên bản">
    <h2>Thống kê phiên bản</h2>
    <p>
      {date.format(new Date(result.periodStartUtc))} – trước {date.format(new Date(result.periodEndUtc))} (UTC)</p>
    {result.completionRatePercent === null || result.errorRatePercent === null ?
      <p role="status">Chưa có dữ liệu tổng hợp có thể hiển thị cho kỳ này.</p>
     :
      <dl>
        <dt>Tỷ lệ hoàn thành phiên học</dt>
        <dd>{format.format(result.completionRatePercent)}%</dd>
        <dt>Tỷ lệ kết quả sai</dt>
        <dd>{format.format(result.errorRatePercent)}%</dd>
      </dl>
    }
  </section>;
}
