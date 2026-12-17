import type { Point } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

// Colour is identity only: a tile's tone follows its position in the list, never its value, so no figure reads as
// better or worse than another (spec 0002). Every gradient stop keeps white text at WCAG AA contrast.
const TONES = [
  'from-indigo-700 to-violet-700',
  'from-sky-700 to-cyan-700',
  'from-fuchsia-700 to-pink-700',
] as const;

/** One gradient tile per result point: the year, the scenario amount and the base amount (original text, `formatMoney`). */
export function ResultTiles({ points }: { points: Point[] }) {
  if (points.length === 0) {
    return null;
  }
  return (
    <ul aria-label={tr.sim.tiles.label} className="grid gap-3 sm:grid-cols-3 lg:grid-cols-1">
      {points.map((p, i) => {
        const tone = TONES[i % TONES.length] ?? TONES[0];
        return (
          <li
            key={p.years}
            data-tone={i % TONES.length}
            className={`relative overflow-hidden rounded-2xl bg-linear-to-br ${tone} p-4 text-white shadow-md`}
          >
            <span
              aria-hidden="true"
              className="pointer-events-none absolute -top-6 -right-6 size-24 rounded-full bg-white/15 blur-sm"
            />
            <span className="relative inline-block rounded-full bg-white/20 px-2.5 py-0.5 text-xs font-bold tracking-wide">
              {tr.sim.year(p.years)}
            </span>
            <p className="relative mt-2 text-xs font-medium text-white/90">
              {tr.sim.chart.scenario}
            </p>
            <p className="relative text-xl font-bold tracking-tight tabular-nums [overflow-wrap:anywhere]">
              {formatMoney(p.scenarioFundSizeTry)}
            </p>
            <p className="relative mt-1 text-xs text-white/90">{tr.sim.chart.base}</p>
            <p className="relative text-sm font-semibold tabular-nums [overflow-wrap:anywhere]">
              {formatMoney(p.baseFundSizeTry)}
            </p>
          </li>
        );
      })}
    </ul>
  );
}
