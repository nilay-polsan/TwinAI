import type { LoanAgingBucket } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

const WIDTH = 360;
const LEFT = 8;
const RIGHT = 8;
const ROW = 46;
const BAR_TOP = 22;
const BAR_HEIGHT = 14;
const PLOT_WIDTH = WIDTH - LEFT - RIGHT;

// Colour is identity only: a band's tone follows its position in the age order, never its amount or its age (spec 0002).
const TONES = ['#4338ca', '#6d28d9', '#a21caf', '#0369a1', '#0f766e'] as const; // indigo, violet, fuchsia, sky, teal at the 700 step

/**
 * The overdue amount of each age band as a horizontal bar. Amounts are decimal text; they become numbers here only to set a bar's length,
 * and every amount written is the server's text through `formatMoney`. The same figures are in the table beside it and in the label.
 */
export function LoanAgingChart({ buckets }: { buckets: LoanAgingBucket[] }) {
  const values = buckets.map((b) => Number(b.overdueTry));
  const finite = values.filter((v) => Number.isFinite(v) && v > 0);
  const high = finite.length ? Math.max(...finite) : 0;
  const height = buckets.length * ROW + 4;

  const label = tr.loan.aging.chart.label(
    buckets
      .map((b) => `${tr.loan.aging.bands[b.band]} ${formatMoney(b.overdueTry)} TRY`)
      .join('; '),
  );

  return (
    <figure className="flex flex-col gap-2">
      <figcaption className="text-sm font-medium text-slate-800">
        {tr.loan.aging.chart.title}
      </figcaption>
      <svg
        viewBox={`0 0 ${String(WIDTH)} ${String(height)}`}
        role="img"
        aria-label={label}
        className="h-auto w-full"
      >
        {buckets.map((b, i) => {
          const value = values[i] ?? 0;
          const length =
            high > 0 && Number.isFinite(value) && value > 0 ? (value / high) * PLOT_WIDTH : 0;
          const top = i * ROW;
          return (
            <g key={b.band}>
              <text x={LEFT} y={top + 14} fontSize="12" fontWeight="600" fill="#1e293b">
                {tr.loan.aging.bands[b.band]}
                <tspan fontWeight="400" fill="#334155">
                  {` · ${tr.loan.aging.chart.count(b.installmentCount)}`}
                </tspan>
              </text>
              <text
                x={WIDTH - RIGHT}
                y={top + 14}
                fontSize="12"
                textAnchor="end"
                fill="#1e293b"
                className="tabular-nums"
              >
                {formatMoney(b.overdueTry)}
              </text>
              <rect
                x={LEFT}
                y={top + BAR_TOP}
                width={PLOT_WIDTH}
                height={BAR_HEIGHT}
                rx="7"
                fill="#e2e8f0"
              />
              <rect
                data-band={b.band}
                data-tone={i}
                x={LEFT}
                y={top + BAR_TOP}
                width={length}
                height={BAR_HEIGHT}
                rx="7"
                fill={TONES[i] ?? TONES[0]}
              />
            </g>
          );
        })}
      </svg>
    </figure>
  );
}
