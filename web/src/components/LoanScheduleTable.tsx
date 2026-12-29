import type { LoanRow, LoanSchedule } from '../lib/api';
import { formatDate, formatMoney } from '../lib/format';
import { SCHEDULE_FILE_NAME, scheduleCsv } from '../lib/loanCsv';
import { tr } from '../lib/tr';
import { CsvDownloadButton } from './CsvDownloadButton';
import { ScrollHint } from './ScrollHint';

/** The month-by-month plan: every cell is the server's text through `formatMoney`; a long plan scrolls inside its own box. */
export function LoanScheduleTable({
  rows,
  totals,
  interestKind,
}: {
  rows: LoanRow[];
  totals: LoanSchedule['totals'];
  interestKind?: 'simple';
}) {
  const c = tr.loan.table;
  // Spec 0054: a due date column only when the server sent dates (the user gave a start date).
  const dated = rows.some((row) => row.dueDate !== undefined);
  return (
    <div className="flex flex-col gap-3">
      <CsvDownloadButton
        label={tr.csv.schedule.button}
        fileName={SCHEDULE_FILE_NAME}
        text={scheduleCsv(rows, totals, interestKind)}
      />
      <div
        role="region"
        aria-label={c.scrollRegion}
        tabIndex={0}
        className="max-h-96 overflow-auto rounded-2xl border border-slate-200 bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 print:max-h-none print:overflow-visible"
      >
        <table
          className={`w-full ${dated ? 'min-w-2xl' : 'min-w-lg'} border-collapse text-right tabular-nums`}
        >
          <caption className="sr-only">{c.caption}</caption>
          <thead className="sticky top-0 print:static">
            <tr className="border-b border-slate-200 bg-linear-to-r from-indigo-50 via-violet-50 to-fuchsia-50 text-sm text-slate-800">
              <th scope="col" className="px-4 py-2.5 text-left whitespace-nowrap">
                {c.month}
              </th>
              {dated && (
                <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                  {c.dueDate}
                </th>
              )}
              <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                {c.installment}
              </th>
              <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                {c.interest}
              </th>
              <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                {c.principal}
              </th>
              <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                {c.remaining}
              </th>
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr
                key={row.month}
                className="border-b border-slate-100 last:border-b-0 hover:bg-violet-50/70 print:break-inside-avoid"
              >
                <th scope="row" className="px-4 py-2 text-left font-medium whitespace-nowrap">
                  {row.month}
                </th>
                {dated && (
                  <td className="px-4 py-2 whitespace-nowrap">{formatDate(row.dueDate ?? '')}</td>
                )}
                <td className="px-4 py-2 whitespace-nowrap">{formatMoney(row.installmentTry)}</td>
                <td className="px-4 py-2 whitespace-nowrap">{formatMoney(row.interestTry)}</td>
                <td className="px-4 py-2 whitespace-nowrap">{formatMoney(row.principalTry)}</td>
                <td className="px-4 py-2 whitespace-nowrap">{formatMoney(row.remainingTry)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <ScrollHint />
    </div>
  );
}
