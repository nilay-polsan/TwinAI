import type { Point } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

const WIDTH = 480;
const HEIGHT = 260;
const LEFT = 28;
const RIGHT = 116;
const TOP = 20;
const BOTTOM = 36;
const PLOT_WIDTH = WIDTH - LEFT - RIGHT;
const PLOT_HEIGHT = HEIGHT - TOP - BOTTOM;
// Two end labels closer than this (in chart units) are pushed apart so they stay readable.
const LABEL_GAP = 16;

const SCENARIO_COLOR = '#4f46e5'; // indigo-600
const BASE_COLOR = '#475569'; // slate-600

/**
 * Fund size over the years for the base and the dues-increase scenario, drawn from the result points only (no value is
 * made up). Amounts are decimal text; they become numbers here only to place points, and every amount that is written
 * on the screen is the original text through `formatMoney`.
 */
export function ProjectionChart({ points }: { points: Point[] }) {
  if (points.length === 0) {
    return null;
  }

  const years = points.map((p) => p.years);
  const firstYear = Math.min(...years);
  const lastYear = Math.max(...years);
  const base = points.map((p) => Number(p.baseFundSizeTry));
  const scenario = points.map((p) => Number(p.scenarioFundSizeTry));
  const all = [...base, ...scenario].filter(Number.isFinite);
  const low = all.length ? Math.min(...all) : 0;
  const high = all.length ? Math.max(...all) : 0;
  // A flat series still gets a visible band, and the lines never touch the frame.
  const span = high - low || Math.max(Math.abs(high), 1);
  const floor = low - span * 0.12;
  const ceiling = high + span * 0.12;

  const x = (year: number) =>
    LEFT +
    (lastYear === firstYear
      ? PLOT_WIDTH / 2
      : ((year - firstYear) / (lastYear - firstYear)) * PLOT_WIDTH);
  const y = (value: number) => {
    const safe = Number.isFinite(value) ? value : low;
    return TOP + PLOT_HEIGHT - ((safe - floor) / (ceiling - floor)) * PLOT_HEIGHT;
  };

  const line = (values: number[]) =>
    points.map((p, i) => `${x(p.years).toFixed(1)},${y(values[i] ?? low).toFixed(1)}`).join(' ');

  const last = points[points.length - 1]!;
  let scenarioLabelY = y(Number(last.scenarioFundSizeTry));
  let baseLabelY = y(Number(last.baseFundSizeTry));
  if (Math.abs(scenarioLabelY - baseLabelY) < LABEL_GAP) {
    const half = (LABEL_GAP - Math.abs(scenarioLabelY - baseLabelY)) / 2;
    if (scenarioLabelY <= baseLabelY) {
      scenarioLabelY -= half;
      baseLabelY += half;
    } else {
      scenarioLabelY += half;
      baseLabelY -= half;
    }
  }
  const labelX = x(last.years) + 12;
  const gridY = [0, 1, 2, 3].map((i) => TOP + (PLOT_HEIGHT / 3) * i);

  return (
    <figure className="flex flex-col gap-3">
      <figcaption className="text-sm font-medium text-slate-700">{tr.sim.chart.title}</figcaption>
      <svg
        role="img"
        aria-label={tr.sim.chart.label(firstYear, lastYear)}
        viewBox={`0 0 ${String(WIDTH)} ${String(HEIGHT)}`}
        className="h-auto w-full max-w-xl"
      >
        {gridY.map((gy) => (
          <line
            key={gy}
            x1={LEFT}
            x2={WIDTH - RIGHT}
            y1={gy}
            y2={gy}
            stroke="#e2e8f0"
            strokeWidth={1}
          />
        ))}
        <polyline
          data-series="base"
          points={line(base)}
          fill="none"
          stroke={BASE_COLOR}
          strokeWidth={2.5}
          strokeDasharray="6 5"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
        <polyline
          data-series="scenario"
          points={line(scenario)}
          fill="none"
          stroke={SCENARIO_COLOR}
          strokeWidth={3}
          strokeLinecap="round"
          strokeLinejoin="round"
        />
        {points.map((p, i) => (
          <rect
            key={`b${String(p.years)}`}
            data-marker="base"
            x={x(p.years) - 4.5}
            y={y(base[i] ?? low) - 4.5}
            width={9}
            height={9}
            fill="#ffffff"
            stroke={BASE_COLOR}
            strokeWidth={2}
          />
        ))}
        {points.map((p, i) => (
          <circle
            key={`s${String(p.years)}`}
            data-marker="scenario"
            cx={x(p.years)}
            cy={y(scenario[i] ?? low)}
            r={5}
            fill={SCENARIO_COLOR}
            stroke="#ffffff"
            strokeWidth={2}
          />
        ))}
        {points.map((p) => (
          <text
            key={`x${String(p.years)}`}
            x={x(p.years)}
            y={HEIGHT - 12}
            textAnchor="middle"
            fontSize={13}
            fill="#334155"
          >
            {tr.sim.year(p.years)}
          </text>
        ))}
        <text
          x={labelX}
          y={scenarioLabelY}
          dominantBaseline="middle"
          fontSize={13}
          fontWeight={600}
          fill="#3730a3"
          className="tabular-nums"
        >
          {formatMoney(last.scenarioFundSizeTry)}
        </text>
        <text
          x={labelX}
          y={baseLabelY}
          dominantBaseline="middle"
          fontSize={13}
          fill="#334155"
          className="tabular-nums"
        >
          {formatMoney(last.baseFundSizeTry)}
        </text>
      </svg>
      <ul
        aria-label={tr.sim.chart.legend}
        className="flex flex-wrap gap-x-5 gap-y-1 text-sm text-slate-800"
      >
        <li className="flex items-center gap-2">
          <svg aria-hidden="true" width="34" height="12" viewBox="0 0 34 12">
            <line
              x1="1"
              x2="33"
              y1="6"
              y2="6"
              stroke={SCENARIO_COLOR}
              strokeWidth={3}
              strokeLinecap="round"
            />
            <circle
              cx="17"
              cy="6"
              r="4.5"
              fill={SCENARIO_COLOR}
              stroke="#ffffff"
              strokeWidth={1.5}
            />
          </svg>
          <span>{tr.sim.chart.scenario}</span>
        </li>
        <li className="flex items-center gap-2">
          <svg aria-hidden="true" width="34" height="12" viewBox="0 0 34 12">
            <line
              x1="1"
              x2="33"
              y1="6"
              y2="6"
              stroke={BASE_COLOR}
              strokeWidth={2.5}
              strokeDasharray="6 5"
              strokeLinecap="round"
            />
            <rect
              x="12.5"
              y="1.5"
              width="9"
              height="9"
              fill="#ffffff"
              stroke={BASE_COLOR}
              strokeWidth={2}
            />
          </svg>
          <span>{tr.sim.chart.base}</span>
        </li>
      </ul>
    </figure>
  );
}
