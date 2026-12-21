import { useId } from 'react';
import type { Point } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

const WIDTH = 360;
const HEIGHT = 240;
const LEFT = 20;
const RIGHT = 112;
const TOP = 20;
const BOTTOM = 36;
const PLOT_WIDTH = WIDTH - LEFT - RIGHT;
const PLOT_HEIGHT = HEIGHT - TOP - BOTTOM;
// Two end labels closer than this (in chart units) are pushed apart so they stay readable.
const LABEL_GAP = 18;

// Vivid palette (spec 0036). Colour is identity only; the series stay apart by line style, marker shape and legend too.
const SCENARIO_FROM = '#6d28d9'; // violet-700
const SCENARIO_TO = '#c026d3'; // fuchsia-600
const SCENARIO_COLOR = '#7c3aed'; // violet-600: markers, legend, label
const BASE_COLOR = '#0369a1'; // sky-700

/**
 * Fund size over the years for the base and the dues-increase scenario, drawn from the result points only (no value is
 * made up). Amounts are decimal text; they become numbers here only to place points, and every amount that is written
 * on the screen is the original text through `formatMoney`.
 */
export function ProjectionChart({ points }: { points: Point[] }) {
  const uid = useId().replace(/:/g, '');
  const lineGradient = `line-${uid}`;
  const areaGradient = `area-${uid}`;
  const glowFilter = `glow-${uid}`;
  const last = points.at(-1);
  if (!last) {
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
  // The vertical axis starts at zero (a cut-off axis would make a small gap look big); only negative values push the
  // floor below it. A little room above the top keeps the lines off the frame; an all-zero series still gets a band.
  const lowest = Math.min(0, low);
  const highest = Math.max(0, high);
  const span = highest - lowest || 1;
  const floor = lowest < 0 ? lowest - span * 0.12 : 0;
  const ceiling = highest + span * 0.12;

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
  const baselineY = y(0);
  const areaPoints = `${x(firstYear).toFixed(1)},${baselineY.toFixed(1)} ${line(scenario)} ${x(lastYear).toFixed(1)},${baselineY.toFixed(1)}`;
  const gridY = [0, 1, 2, 3].map((i) => TOP + (PLOT_HEIGHT / 3) * i);

  return (
    <figure className="flex flex-col gap-3">
      <figcaption className="text-sm font-semibold text-violet-900">
        {tr.sim.chart.title}
      </figcaption>
      <svg
        role="img"
        aria-label={tr.sim.chart.label(firstYear, lastYear)}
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
            <stop offset="0%" stopColor={SCENARIO_FROM} />
            <stop offset="100%" stopColor={SCENARIO_TO} />
          </linearGradient>
          <linearGradient
            id={areaGradient}
            gradientUnits="userSpaceOnUse"
            x1="0"
            x2="0"
            y1={TOP}
            y2={TOP + PLOT_HEIGHT}
          >
            <stop offset="0%" stopColor={SCENARIO_COLOR} stopOpacity={0.32} />
            <stop offset="100%" stopColor={SCENARIO_TO} stopOpacity={0.02} />
          </linearGradient>
          {/* The filter area is the whole drawing, not the line's own box: a flat line has no height and would vanish. */}
          <filter
            id={glowFilter}
            filterUnits="userSpaceOnUse"
            x={0}
            y={0}
            width={WIDTH}
            height={HEIGHT}
          >
            <feGaussianBlur stdDeviation={4} />
          </filter>
        </defs>
        {gridY.map((gy) => (
          <line
            key={gy}
            x1={LEFT}
            x2={WIDTH - RIGHT}
            y1={gy}
            y2={gy}
            stroke="#ede9fe"
            strokeWidth={1}
          />
        ))}
        <polygon data-area="scenario" points={areaPoints} fill={`url(#${areaGradient})`} />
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
          data-glow="scenario"
          aria-hidden="true"
          points={line(scenario)}
          fill="none"
          stroke={`url(#${lineGradient})`}
          strokeWidth={7}
          strokeOpacity={0.55}
          strokeLinecap="round"
          strokeLinejoin="round"
          filter={`url(#${glowFilter})`}
        />
        <polyline
          data-series="scenario"
          points={line(scenario)}
          fill="none"
          stroke={`url(#${lineGradient})`}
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
        <circle
          data-halo="scenario"
          aria-hidden="true"
          cx={x(last.years)}
          cy={y(Number(last.scenarioFundSizeTry))}
          r={11}
          fill={SCENARIO_COLOR}
          fillOpacity={0.18}
        />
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
            fontSize={14}
            fill="#334155"
          >
            {tr.sim.year(p.years)}
          </text>
        ))}
        <text
          x={labelX}
          y={scenarioLabelY}
          dominantBaseline="middle"
          fontSize={14}
          fontWeight={600}
          fill="#5b21b6"
          className="tabular-nums"
        >
          {formatMoney(last.scenarioFundSizeTry)}
        </text>
        <text
          x={labelX}
          y={baseLabelY}
          dominantBaseline="middle"
          fontSize={14}
          fill="#075985"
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
