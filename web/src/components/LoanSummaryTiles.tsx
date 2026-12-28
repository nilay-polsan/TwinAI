import type { LoanSchedule } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

// Colour is identity only: a tile's tone follows its position, never its value (spec 0002). Every stop keeps white text at AA.
const TONES = [
  'from-indigo-700 to-violet-700',
  'from-sky-700 to-cyan-700',
  'from-fuchsia-700 to-pink-700',
] as const;

/** Three gradient tiles: the instalment, the interest and the total, each the server's text through `formatMoney`. */
export function LoanSummaryTiles({ schedule }: { schedule: LoanSchedule }) {
  const first = schedule.rows[0];
  if (!first) {
    return null;
  }
  const t = tr.loan.tiles;
  const tiles = [
    {
      label: schedule.method === 'annuity' ? t.installmentMonthly : t.installmentFirst,
      value: first.installmentTry,
    },
    { label: t.interest, value: schedule.totals.totalInterestTry },
    { label: t.total, value: schedule.totals.totalPaymentTry },
  ];
  return (
    <ul aria-label={t.label} className="grid gap-5 sm:grid-cols-3">
      {tiles.map((tile, i) => (
        <li
          key={tile.label}
          data-tone={i}
          className={`relative overflow-hidden rounded-3xl bg-linear-to-br ${TONES[i] ?? TONES[0]} p-5 text-white shadow-xl ring-1 ring-white/20 print:border print:border-slate-300 print:bg-none print:bg-white print:text-slate-900 print:shadow-none print:ring-0 motion-safe:transition motion-safe:duration-200 motion-safe:hover:-translate-y-1 hover:shadow-2xl`}
        >
          <span
            aria-hidden="true"
            className="pointer-events-none absolute -top-8 -right-8 size-32 rounded-full bg-white/10 blur-sm print:hidden"
          />
          <p className="relative text-sm font-medium text-white print:text-slate-900">
            {tile.label}
          </p>
          <p className="relative mt-1 text-2xl font-extrabold tracking-tight tabular-nums [overflow-wrap:anywhere] xl:text-3xl">
            {formatMoney(tile.value)}
          </p>
        </li>
      ))}
    </ul>
  );
}
