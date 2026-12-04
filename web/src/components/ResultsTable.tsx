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
      <table className="w-full border-collapse text-right">
        <caption className="sr-only">{tr.sim.resultsTitle}</caption>
        <thead>
          <tr className="border-b border-slate-400 text-sm text-slate-900">
            <th scope="col" className="py-2 text-left">
              {tr.sim.columns.year}
            </th>
            <th scope="col">{tr.sim.columns.base}</th>
            <th scope="col">{tr.sim.columns.scenario}</th>
            <th scope="col">{tr.sim.columns.difference}</th>
          </tr>
        </thead>
        <tbody>
          {points.map((p) => (
            <tr key={p.years} className="border-b border-slate-200">
              <th scope="row" className="py-2 text-left font-medium">
                {tr.sim.year(p.years)}
              </th>
              <td>{formatMoney(p.baseFundSizeTry)}</td>
              <td>{formatMoney(p.scenarioFundSizeTry)}</td>
              <td>{formatMoney(p.differenceTry)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
