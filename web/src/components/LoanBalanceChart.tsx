import { useId } from 'react';
import type { LoanRow } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

const WIDTH = 360;
const HEIGHT = 240;
const LEFT = 20;
const RIGHT = 20;
const TOP = 28;
const BOTTOM = 36;
const PLOT_WIDTH = WIDTH - LEFT - RIGHT;
const PLOT_HEIGHT = HEIGHT - TOP - BOTTOM;

const LINE_FROM = '#6d28d9'; // violet-700
const LINE_TO = '#c026d3'; // fuchsia-600
const AREA_COLOR = '#7c3aed'; // violet-600

/**
 * The remaining debt month by month, drawn from the schedule rows only. Amounts are decimal text; they become numbers here
 * only to place points, and the one amount written on the chart is the original text of the highest row through `formatMoney`.
 */
export function LoanBalanceChart({ rows }: { rows: LoanRow[] }) {
  const uid = useId().replace(/:/g, '');
  const lineGradient = `bal-line-${uid}`;
  const areaGradient = `bal-area-${uid}`;
  const first = rows[0];
  const last = rows.at(-1);
  if (!first || !last) {
    return null;
  }

  const values = rows.map((r) => Number(r.remainingTry));
  const finite = values.filter(Number.isFinite);
  const high = finite.length ? Math.max(...finite) : 0;
  const ceiling = high > 0 ? high * 1.08 : 1;
  const highest = rows[values.indexOf(high)] ?? first;
  const x = (month: number) =>
    LEFT +
    (last.month === first.month
      ? PLOT_WIDTH / 2
      : ((month - first.month) / (last.month - first.month)) * PLOT_WIDTH);
  const y = (value: number) =>
    TOP + PLOT_HEIGHT - ((Number.isFinite(value) ? value : 0) / ceiling) * PLOT_HEIGHT;

  const line = rows
    .map((r, i) => `${x(r.month).toFixed(1)},${y(values[i] ?? 0).toFixed(1)}`)
    .join(' ');
  const baseline = (TOP + PLOT_HEIGHT).toFixed(1);
  const area = `${x(first.month).toFixed(1)},${baseline} ${line} ${x(last.month).toFixed(1)},${baseline}`;
  const gridY = [0, 1, 2, 3].map((i) => TOP + (PLOT_HEIGHT / 3) * i);

  return (
    <figure className="flex flex-col gap-3 print:break-inside-avoid">
      <figcaption className="text-sm font-semibold text-violet-900">
        {tr.loan.chart.title}
      </figcaption>
      <svg
        role="img"
        aria-label={tr.loan.chart.label(first.month, last.month)}
        viewBox={`0 0 ${String(WIDTH)} ${String(HEIGHT)}`}
        className="h-auto w-full"
      >
        <defs>
          <linearGradient
            id={lineGradient}
            gradientUnits="userSpaceOnUse"
            x1={LEFT}
            x2={LEFT + PLOT_WIDTH}
            y1="0"
            y2="0"
          >
            <stop offset="0%" stopColor={LINE_FROM} />
            <stop offset="100%" stopColor={LINE_TO} />
          </linearGradient>
          <linearGradient
            id={areaGradient}
            gradientUnits="userSpaceOnUse"
            x1="0"
            x2="0"
            y1={TOP}
            y2={TOP + PLOT_HEIGHT}
          >
            <stop offset="0%" stopColor={AREA_COLOR} stopOpacity={0.32} />
            <stop offset="100%" stopColor={LINE_TO} stopOpacity={0.02} />
          </linearGradient>
        </defs>
        {gridY.map((gy) => (
          <line
            key={gy}
            aria-hidden="true"
            x1={LEFT}
            x2={LEFT + PLOT_WIDTH}
            y1={gy}
            y2={gy}
            stroke="#cbd5e1"
            strokeDasharray="3 4"
          />
        ))}
        <polygon data-area="balance" points={area} fill={`url(#${areaGradient})`} />
        <polyline
          data-series="balance"
          points={line}
          fill="none"
          stroke={`url(#${lineGradient})`}
          strokeWidth="3"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
        <text x={LEFT} y={TOP - 10} fontSize="11" fontWeight="600" fill="#334155">
          {formatMoney(highest.remainingTry)}
        </text>
        <text x={LEFT} y={HEIGHT - 12} fontSize="11" fill="#334155">
          {tr.loan.chart.month(first.month)}
        </text>
        <text x={LEFT + PLOT_WIDTH} y={HEIGHT - 12} fontSize="11" fill="#334155" textAnchor="end">
          {tr.loan.chart.month(last.month)}
        </text>
      </svg>
    </figure>
  );
}
