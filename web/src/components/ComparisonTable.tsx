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

const rowHeader = 'sticky left-0 z-10 bg-white py-2 pr-4 text-left align-top font-medium';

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

  function row(label: string, cell: (c: ComparedScenario) => ReactNode) {
    return (
      <tr key={label} className="border-b border-slate-200">
        <th scope="row" className={rowHeader}>
          {label}
        </th>
        {scenarios.map((c) => (
          <td key={c.scenario.id} className="px-3 py-2 text-right align-top">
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
      className="relative overflow-x-auto focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
    >
      <table className="min-w-full border-collapse">
        <caption className="sr-only">{tr.compare.tableCaption}</caption>
        <thead>
          <tr className="border-b border-slate-400 text-sm">
            <td className="sticky left-0 z-10 bg-white" />
            {scenarios.map((c) => (
              <th
                key={c.scenario.id}
                scope="col"
                className="max-w-64 min-w-40 px-3 py-2 text-right align-bottom font-semibold [overflow-wrap:anywhere]"
              >
                {c.scenario.name}
                {c.scenario.id === referenceId && (
                  <span className="block text-xs font-normal">{tr.compare.referenceMark}</span>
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
              row(tr.compare.yearBase(year), (c) => formatMoney(at(c)?.baseFundSizeTry ?? '')),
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
