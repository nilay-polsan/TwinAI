import type { Point } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

export function ResultsTable({ points }: { points: Point[] }) {
  return (
    <div
      role="region"
      aria-label={tr.sim.scrollRegion}
      tabIndex={0}
      className="overflow-x-auto focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
    >
      {/* Below 768 px the table keeps a readable minimum width and scrolls inside its region instead of
          squeezing the amounts together; from 768 px the cells have no extra padding (as before). */}
      <table className="w-full min-w-md border-collapse text-right">
        <caption className="sr-only">{tr.sim.resultsTitle}</caption>
        <thead>
          <tr className="border-b border-slate-400 text-sm text-slate-900">
            <th scope="col" className="py-2 pr-3 text-left whitespace-nowrap md:pr-0">
              {tr.sim.columns.year}
            </th>
            <th scope="col" className="px-3 whitespace-nowrap md:px-0">
              {tr.sim.columns.base}
            </th>
            <th scope="col" className="px-3 whitespace-nowrap md:px-0">
              {tr.sim.columns.scenario}
            </th>
            <th scope="col" className="px-3 whitespace-nowrap md:px-0">
              {tr.sim.columns.difference}
            </th>
          </tr>
        </thead>
        <tbody>
          {points.map((p) => (
            <tr key={p.years} className="border-b border-slate-200">
              <th scope="row" className="py-2 pr-3 text-left font-medium whitespace-nowrap md:pr-0">
                {tr.sim.year(p.years)}
              </th>
              <td className="px-3 whitespace-nowrap md:px-0">{formatMoney(p.baseFundSizeTry)}</td>
              <td className="px-3 whitespace-nowrap md:px-0">
                {formatMoney(p.scenarioFundSizeTry)}
              </td>
              <td className="px-3 whitespace-nowrap md:px-0">{formatMoney(p.differenceTry)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
