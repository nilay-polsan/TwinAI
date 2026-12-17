import type { ReactNode } from 'react';
import type { ComparedScenario } from '../lib/api';
import { formatMoney } from '../lib/format';
import { ratioToPercent } from '../lib/inputs';
import { tr } from '../lib/tr';

/** A server-computed difference for the eye: a real minus sign (formatMoney) and an explicit plus for a positive one. */
function signed(text: string): string {
  const shown = formatMoney(text);
  return shown.startsWith('−') || shown === '0,00' ? shown : `+${shown}`;
}

const rowHeader =
  'sticky left-0 z-10 border-r border-slate-200 bg-white py-3 pr-4 pl-4 text-left align-top text-sm font-medium text-slate-700';

/** The first row of a year: a stronger rule above it sets the years apart. */
const yearStart = 'border-t-2 border-t-slate-200';

/**
 * The scenarios side by side. Every figure is shown as the server returned it (saved values, and the difference to
 * the reference); nothing here is calculated, and no scenario or number is marked better or worse.
 */
export function ComparisonTable({
  scenarios,
  referenceId,
}: {
  scenarios: ComparedScenario[];
  referenceId: string;
}) {
  const years = scenarios[0]?.scenario.points.map((p) => p.years) ?? [];

  function row(label: string, cell: (c: ComparedScenario) => ReactNode, startsYear = false) {
    return (
      <tr key={label} className="group">
        <th
          scope="row"
          className={`${rowHeader} border-b border-b-slate-100 ${startsYear ? yearStart : ''}`}
        >
          {label}
        </th>
        {scenarios.map((c) => (
          <td
            key={c.scenario.id}
            className={`border-b border-slate-100 px-4 py-3 text-right align-top text-slate-900 tabular-nums ${
              c.scenario.id === referenceId ? 'bg-indigo-50/70' : ''
            } ${startsYear ? yearStart : ''}`}
          >
            {cell(c)}
          </td>
        ))}
      </tr>
    );
  }

  return (
    <div
      role="region"
      aria-label={tr.compare.scrollRegion}
      tabIndex={0}
      className="relative overflow-x-auto rounded-2xl border border-slate-200 bg-white shadow-sm focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600"
    >
      <table className="min-w-full border-separate border-spacing-0">
        <caption className="sr-only">{tr.compare.tableCaption}</caption>
        <thead>
          <tr className="text-sm">
            <td className="sticky left-0 z-10 border-r border-b-2 border-r-slate-200 border-b-slate-200 bg-slate-50" />
            {scenarios.map((c) => (
              <th
                key={c.scenario.id}
                scope="col"
                className={`max-w-64 min-w-40 border-b-2 border-b-slate-200 px-4 py-3 text-right align-bottom font-semibold tracking-tight [overflow-wrap:anywhere] ${
                  c.scenario.id === referenceId
                    ? 'bg-indigo-50 text-indigo-950'
                    : 'bg-slate-50 text-slate-900'
                }`}
              >
                {c.scenario.name}
                {c.scenario.id === referenceId && (
                  <span className="mt-1 ml-auto block w-fit rounded-full bg-indigo-100 px-2 py-0.5 text-xs font-medium text-indigo-900">
                    {tr.compare.referenceMark}
                  </span>
                )}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {row(tr.compare.rows.source, (c) => tr.compare.sourceName(c.scenario.source))}
          {row(tr.compare.rows.initialFund, (c) => formatMoney(c.scenario.input.initialFundTry))}
          {row(tr.compare.rows.memberCount, (c) => String(c.scenario.input.memberCount))}
          {row(tr.compare.rows.monthlyDues, (c) => formatMoney(c.scenario.input.monthlyDuesTry))}
          {row(tr.compare.rows.rate, (c) => ratioToPercent(c.scenario.input.duesIncreaseRate))}
          {years.flatMap((year) => {
            const at = (c: ComparedScenario) => c.scenario.points.find((p) => p.years === year);
            return [
              row(
                tr.compare.yearBase(year),
                (c) => formatMoney(at(c)?.baseFundSizeTry ?? ''),
                true,
              ),
              row(tr.compare.yearScenario(year), (c) =>
                formatMoney(at(c)?.scenarioFundSizeTry ?? ''),
              ),
              row(tr.compare.yearOwn(year), (c) => formatMoney(at(c)?.differenceTry ?? '')),
              row(tr.compare.yearToReference(year), (c) => {
                const diff = c.differenceToReference?.find((d) => d.years === year);
                return diff ? (
                  signed(diff.differenceTry)
                ) : (
                  <>
                    <span aria-hidden="true">{tr.compare.noDifference}</span>
                    <span className="sr-only">{tr.compare.noDifferenceNote}</span>
                  </>
                );
              }),
            ];
          })}
        </tbody>
      </table>
    </div>
  );
}
