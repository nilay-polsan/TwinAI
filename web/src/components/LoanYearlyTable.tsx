import type { LoanYear } from '../lib/api';
import { formatMoney } from '../lib/format';
import { YEARLY_FILE_NAME, yearlyCsv } from '../lib/loanCsv';
import { tr } from '../lib/tr';
import { CsvDownloadButton } from './CsvDownloadButton';
import { ScrollHint } from './ScrollHint';

/** The plan year by year (spec 0053): every cell is the server's text through `formatMoney`; the table scrolls inside its own box. */
export function LoanYearlyTable({
  years,
  effectiveAnnualRate,
  interestKind,
}: {
  years: LoanYear[];
  effectiveAnnualRate?: string;
  interestKind?: 'simple';
}) {
  const c = tr.loan.yearly;
  return (
    <div className="flex flex-col gap-3">
      <h3 className="text-lg font-semibold tracking-tight">{c.title}</h3>
      <div
        role="region"
        aria-label={c.scrollRegion}
        tabIndex={0}
        className="overflow-auto rounded-2xl border border-slate-200 bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 print:max-h-none print:overflow-visible"
      >
        <table className="w-full min-w-lg border-collapse text-right tabular-nums">
          <caption className="sr-only">{c.caption}</caption>
          <thead>
            <tr className="border-b border-slate-200 bg-linear-to-r from-indigo-50 via-violet-50 to-fuchsia-50 text-sm text-slate-800">
              <th scope="col" className="px-3 py-2.5 text-left xl:px-4">
                {c.year}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.months}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.interest}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.principal}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.payment}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.ending}
              </th>
            </tr>
          </thead>
          <tbody>
            {years.map((year) => (
              <tr
                key={year.year}
                className="border-b border-slate-100 last:border-b-0 hover:bg-violet-50/70 print:break-inside-avoid"
              >
                <th scope="row" className="px-3 py-2 text-left font-medium xl:px-4">
                  {year.year}
                </th>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">{year.months}</td>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">
                  {formatMoney(year.interestTry)}
                </td>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">
                  {formatMoney(year.principalTry)}
                </td>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">
                  {formatMoney(year.paymentTry)}
                </td>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">
                  {formatMoney(year.endingBalanceTry)}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <ScrollHint />
      <CsvDownloadButton
        label={tr.csv.yearly.button}
        fileName={YEARLY_FILE_NAME}
        text={yearlyCsv(years, effectiveAnnualRate, interestKind)}
      />
    </div>
  );
}
