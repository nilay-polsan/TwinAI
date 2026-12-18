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
    <ul aria-label={tr.sim.tiles.label} className="grid gap-5 sm:grid-cols-3">
      {points.map((p, i) => {
        const tone = TONES[i % TONES.length] ?? TONES[0];
        return (
          <li
            key={p.years}
            data-tone={i % TONES.length}
            className={`relative overflow-hidden rounded-3xl bg-linear-to-br ${tone} p-5 text-white shadow-xl ring-1 ring-white/20 motion-safe:transition motion-safe:duration-200 motion-safe:hover:-translate-y-1 hover:shadow-2xl`}
          >
            <span
              aria-hidden="true"
              className="pointer-events-none absolute -top-8 -right-8 size-32 rounded-full bg-white/10 blur-sm"
            />
            <span className="relative inline-block rounded-full bg-black/20 px-2.5 py-0.5 text-xs font-bold tracking-wide">
              {tr.sim.year(p.years)}
            </span>
            <p className="relative mt-2 text-xs font-medium text-white">{tr.sim.chart.scenario}</p>
            <p className="relative text-2xl font-extrabold tracking-tight tabular-nums [overflow-wrap:anywhere] lg:text-3xl">
              {formatMoney(p.scenarioFundSizeTry)}
            </p>
            <p className="relative mt-1 text-xs text-white">{tr.sim.chart.base}</p>
            <p className="relative text-sm font-semibold tabular-nums [overflow-wrap:anywhere]">
              {formatMoney(p.baseFundSizeTry)}
            </p>
          </li>
        );
      })}
    </ul>
  );
}
