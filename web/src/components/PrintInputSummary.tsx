import type { SummaryRow } from '../lib/printSummary';
import { tr } from '../lib/tr';

/**
 * Spec 0080: the inputs a result was computed for, on paper only. The form is hidden in print (spec 0075), so without this the printout
 * would not say which loan it is for. On screen it is not shown (`hidden`); text stays at slate-700 or darker.
 */
export function PrintInputSummary({ rows }: { rows: readonly SummaryRow[] }) {
  const title = tr.loan.printSummary.title;
  return (
    <div
      role="group"
      aria-label={title}
      className="hidden text-sm text-slate-800 print:block print:break-inside-avoid"
    >
      <p className="font-semibold text-slate-900">{title}</p>
      <dl className="mt-1 grid grid-cols-[max-content_1fr] gap-x-4 gap-y-0.5">
        {rows.map(([label, value]) => (
          <div key={label} className="contents">
            <dt className="text-slate-800">{label}</dt>
            <dd className="font-medium text-slate-900 tabular-nums">{value}</dd>
          </div>
        ))}
      </dl>
    </div>
  );
}
