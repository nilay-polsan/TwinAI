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
const BASE = TOP + PLOT_HEIGHT;
const BAR_WIDTH = 72;

// Colour is identity only: the interest share is hatched fuchsia, the principal share a solid sky blue (spec 0079, a pattern as well as a hue).
const INTEREST_STROKE = '#a21caf'; // fuchsia-700
const INTEREST_FILL = '#fae8ff'; // fuchsia-100
const PRINCIPAL_FILL = '#0369a1'; // sky-700

/** The hatch of the interest share: light fuchsia with diagonal lines. In user space, so it does not stretch with the shape. */
function InterestPattern({ id }: { id: string }) {
  return (
    <pattern id={id} patternUnits="userSpaceOnUse" width="6" height="6">
      <rect width="6" height="6" fill={INTEREST_FILL} />
      <path d="M-1 7 L7 -1 M-1 1 L1 -1 M5 7 L7 5" stroke={INTEREST_STROKE} strokeWidth="1.4" />
    </pattern>
  );
}

/**
 * The monthly instalment as two stacked shares: the interest below and the principal on top of it. Every figure is the text the server wrote
 * for a plan row (`interestTry`, `installmentTry`); the top of the stack is the instalment itself, so nothing is added up here. Amounts become
 * numbers only to place points, and the one amount written on the chart is the highest instalment's own text through `formatMoney`.
 */
export function LoanSplitChart({ rows }: { rows: LoanRow[] }) {
  const uid = useId().replace(/:/g, '');
  const mainPattern = `split-hatch-${uid}`;
  const swatchPattern = `split-swatch-${uid}`;
  const first = rows[0];
  const last = rows.at(-1);
  if (!first || !last) {
    return null;
  }

  const num = (text: string) => {
    const n = Number(text);
    return Number.isFinite(n) && n > 0 ? n : 0;
  };
  const installments = rows.map((r) => num(r.installmentTry));
  const interests = rows.map((r) => num(r.interestTry));
  const high = Math.max(...installments);
  const ceiling = high > 0 ? high * 1.08 : 1;
  const highest = rows[installments.indexOf(high)] ?? first;
  const single = rows.length === 1;
  const x = (month: number) =>
    LEFT +
    (last.month === first.month
      ? PLOT_WIDTH / 2
      : ((month - first.month) / (last.month - first.month)) * PLOT_WIDTH);
  const y = (value: number) => BASE - (value / ceiling) * PLOT_HEIGHT;
  const at = (month: number, value: number) => `${x(month).toFixed(1)},${y(value).toFixed(1)}`;

  const interestPoints = [
    `${x(first.month).toFixed(1)},${BASE.toFixed(1)}`,
    ...rows.map((r, i) => at(r.month, interests[i] ?? 0)),
    `${x(last.month).toFixed(1)},${BASE.toFixed(1)}`,
  ].join(' ');
  const principalPoints = [
    ...rows.map((r, i) => at(r.month, installments[i] ?? 0)),
    ...rows.map((r, i) => at(r.month, interests[i] ?? 0)).reverse(),
  ].join(' ');

  const month = (r: LoanRow) =>
    tr.loan.splitChart.month(r.month, formatMoney(r.interestTry), formatMoney(r.principalTry));
  const label = tr.loan.splitChart.label(single ? month(first) : `${month(first)}; ${month(last)}`);

  const interestHeight = ((interests[0] ?? 0) / ceiling) * PLOT_HEIGHT;
  const stackHeight = ((installments[0] ?? 0) / ceiling) * PLOT_HEIGHT;
  const gridY = [0, 1, 2, 3].map((i) => TOP + (PLOT_HEIGHT / 3) * i);

  return (
    <figure className="flex flex-col gap-3 print:break-inside-avoid">
      <figcaption className="text-sm font-semibold text-violet-900">
        {tr.loan.splitChart.title}
      </figcaption>
      <svg
        role="img"
        aria-label={label}
        viewBox={`0 0 ${String(WIDTH)} ${String(HEIGHT)}`}
        className="h-auto w-full"
      >
        <defs>
          <InterestPattern id={mainPattern} />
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
        {single ? (
          <>
            <rect
              data-bar="interest"
              x={x(first.month) - BAR_WIDTH / 2}
              y={BASE - interestHeight}
              width={BAR_WIDTH}
              height={interestHeight}
              fill={`url(#${mainPattern})`}
              stroke={INTEREST_STROKE}
              strokeWidth="1.5"
            />
            <rect
              data-bar="principal"
              x={x(first.month) - BAR_WIDTH / 2}
              y={BASE - stackHeight}
              width={BAR_WIDTH}
              height={stackHeight - interestHeight}
              fill={PRINCIPAL_FILL}
              fillOpacity={0.85}
            />
          </>
        ) : (
          <>
            <polygon
              data-area="interest"
              points={interestPoints}
              fill={`url(#${mainPattern})`}
              stroke={INTEREST_STROKE}
              strokeWidth="1.5"
              strokeLinejoin="round"
            />
            <polygon
              data-area="principal"
              points={principalPoints}
              fill={PRINCIPAL_FILL}
              fillOpacity={0.85}
              stroke={PRINCIPAL_FILL}
              strokeWidth="1.5"
              strokeLinejoin="round"
            />
          </>
        )}
        <text x={LEFT} y={TOP - 10} fontSize="11" fontWeight="600" fill="#334155">
          {tr.loan.splitChart.highest(formatMoney(highest.installmentTry))}
        </text>
        <text x={LEFT} y={HEIGHT - 12} fontSize="11" fill="#334155">
          {tr.loan.chart.month(first.month)}
        </text>
        {!single && (
          <text x={LEFT + PLOT_WIDTH} y={HEIGHT - 12} fontSize="11" fill="#334155" textAnchor="end">
            {tr.loan.chart.month(last.month)}
          </text>
        )}
      </svg>
      <ul className="flex flex-wrap gap-x-5 gap-y-1 text-sm text-slate-800">
        <li className="flex items-center gap-2">
          <svg aria-hidden="true" width="16" height="16" viewBox="0 0 16 16">
            <defs>
              <InterestPattern id={swatchPattern} />
            </defs>
            <rect
              x="1"
              y="1"
              width="14"
              height="14"
              fill={`url(#${swatchPattern})`}
              stroke={INTEREST_STROKE}
              strokeWidth="1.5"
            />
          </svg>
          {tr.loan.splitChart.interest}
        </li>
        <li className="flex items-center gap-2">
          <svg aria-hidden="true" width="16" height="16" viewBox="0 0 16 16">
            <rect x="1" y="1" width="14" height="14" fill={PRINCIPAL_FILL} fillOpacity={0.85} />
          </svg>
          {tr.loan.splitChart.principal}
        </li>
      </ul>
    </figure>
  );
}
