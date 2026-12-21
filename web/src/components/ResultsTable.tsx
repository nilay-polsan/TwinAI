import type { Point } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

export function ResultsTable({ points }: { points: Point[] }) {
  return (
    <div
      role="region"
      aria-label={tr.sim.scrollRegion}
      tabIndex={0}
      className="overflow-x-auto rounded-2xl border border-slate-200 bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600"
    >
      {/* The table keeps a readable minimum width and scrolls inside its region instead of squeezing the amounts together. */}
      <table className="w-full min-w-md border-collapse text-right tabular-nums">
        <caption className="sr-only">{tr.sim.resultsTitle}</caption>
        <thead>
          <tr className="border-b border-slate-200 bg-linear-to-r from-indigo-50 via-violet-50 to-fuchsia-50 text-sm text-slate-800">
            <th scope="col" className="px-4 py-2.5 text-left whitespace-nowrap">
              {tr.sim.columns.year}
            </th>
            <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
              {tr.sim.columns.base}
            </th>
            <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
              {tr.sim.columns.scenario}
            </th>
            <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
              {tr.sim.columns.difference}
            </th>
          </tr>
        </thead>
        <tbody>
          {points.map((p) => (
            <tr
              key={p.years}
              className="border-b border-slate-100 last:border-b-0 hover:bg-violet-50/70"
            >
              <th scope="row" className="px-4 py-2.5 text-left font-medium whitespace-nowrap">
                {tr.sim.year(p.years)}
              </th>
              <td className="px-4 py-2.5 whitespace-nowrap">{formatMoney(p.baseFundSizeTry)}</td>
              <td className="px-4 py-2.5 whitespace-nowrap">
                {formatMoney(p.scenarioFundSizeTry)}
              </td>
              <td className="px-4 py-2.5 whitespace-nowrap">{formatMoney(p.differenceTry)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
