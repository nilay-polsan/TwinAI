import type { ReactNode } from 'react';
import type { ComparedScenario } from '../lib/api';
import { formatMoney } from '../lib/format';
import { ratioToPercent } from '../lib/inputs';
import { tr } from '../lib/tr';

/** A server-computed difference for the eye: a real minus sign (formatMoney) and an explicit plus for a positive one. */
function signed(text: string): string {
  const shown = formatMoney(text);
  return shown.startsWith('−') || shown === '0,00' ? shown : `+${shown}`;
}

/**
 * A scenario column's colour is only its identity: it follows the column's position in the list, never a value, so no
 * colour reads as better or worse (spec 0002 R-6/AC-8; specs 0037, 0042). White text sits only on 600+ tones (AA
 * contrast), and nothing light is laid over it: the glow is a 4 px line at the bottom of the header cell, outside the
 * text. The light amber stripe carries dark text. Class names are written out in full so Tailwind can see them.
 */
const palette = [
  {
    head: 'bg-linear-to-br from-indigo-600 via-indigo-700 to-indigo-900 text-white',
    cell: 'bg-indigo-50/70',
    ref: 'bg-indigo-100',
    mark: 'text-indigo-900',
  },
  {
    head: 'bg-linear-to-br from-violet-600 via-violet-700 to-violet-900 text-white',
    cell: 'bg-violet-50/70',
    ref: 'bg-violet-100',
    mark: 'text-violet-900',
  },
  {
    head: 'bg-linear-to-br from-fuchsia-700 via-fuchsia-800 to-fuchsia-900 text-white',
    cell: 'bg-fuchsia-50/70',
    ref: 'bg-fuchsia-100',
    mark: 'text-fuchsia-900',
  },
  {
    head: 'bg-linear-to-br from-cyan-700 via-cyan-800 to-cyan-900 text-white',
    cell: 'bg-cyan-50/70',
    ref: 'bg-cyan-100',
    mark: 'text-cyan-900',
  },
  {
    head: 'bg-linear-to-br from-amber-300 via-amber-300 to-amber-400 text-amber-950',
    cell: 'bg-amber-50/70',
    ref: 'bg-amber-100',
    mark: 'text-amber-950',
  },
  {
    head: 'bg-linear-to-br from-teal-700 via-teal-800 to-teal-900 text-white',
    cell: 'bg-teal-50/70',
    ref: 'bg-teal-100',
    mark: 'text-teal-900',
  },
] as const;

function colourOf(index: number) {
  return palette[index % palette.length] ?? palette[0];
}

const rowHeader =
  'sticky left-0 z-10 w-36 min-w-36 border-r border-violet-100 bg-white py-3 pr-3 pl-4 text-left align-top text-sm leading-snug font-semibold text-slate-700 sm:w-56 sm:min-w-56 sm:pr-4 motion-safe:transition-colors group-hover/row:bg-violet-50 group-hover/row:text-violet-950';

/** The first row of a year: a stronger rule above it sets the years apart. */
const yearStart = 'border-t-2 border-t-violet-200';

/**
 * The scenarios side by side. Every figure is shown as the server returned it (saved values, and the difference to
 * the reference); nothing here is calculated, and no scenario or number is marked better or worse.
 */
export function ComparisonTable({
  scenarios,
  referenceId,
}: {
  scenarios: ComparedScenario[];
  referenceId: string;
}) {
  const years = scenarios[0]?.scenario.points.map((p) => p.years) ?? [];

  function row(label: string, cell: (c: ComparedScenario) => ReactNode, startsYear = false) {
    return (
      <tr key={label} className="group/row">
        <th
          scope="row"
          className={`${rowHeader} border-b border-b-slate-100 ${startsYear ? yearStart : ''}`}
        >
          {label}
        </th>
        {scenarios.map((c, index) => (
          <td
            key={c.scenario.id}
            className={`border-b border-slate-100 px-4 py-3 text-right align-top text-slate-900 tabular-nums motion-safe:transition motion-safe:duration-150 group-hover/row:brightness-95 ${
              c.scenario.id === referenceId ? colourOf(index).ref : colourOf(index).cell
            } ${startsYear ? yearStart : ''}`}
          >
            {cell(c)}
          </td>
        ))}
      </tr>
    );
  }

  return (
    <div
      role="region"
      aria-label={tr.compare.scrollRegion}
      tabIndex={0}
      className="relative overflow-x-auto rounded-3xl border border-white/70 bg-white/90 shadow-xl ring-1 shadow-violet-500/10 ring-violet-200/60 backdrop-blur-xl focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600"
    >
      <table className="min-w-full border-separate border-spacing-0">
        <caption className="sr-only">{tr.compare.tableCaption}</caption>
        <thead>
          <tr className="text-sm">
            <td className="sticky left-0 z-10 w-36 min-w-36 border-r border-r-violet-100 bg-white sm:w-56 sm:min-w-56" />
            {scenarios.map((c, index) => (
              <th
                key={c.scenario.id}
                scope="col"
                className={`max-w-64 min-w-40 px-4 py-4 text-right align-bottom font-semibold tracking-tight [overflow-wrap:anywhere] ${colourOf(index).head} relative shadow-[inset_0_1px_0_0_rgb(255_255_255/0.35)] after:pointer-events-none after:absolute after:inset-x-0 after:bottom-0 after:h-1 after:bg-white/35`}
              >
                {c.scenario.name}
                {c.scenario.id === referenceId && (
                  <span
                    className={`mt-1.5 ml-auto block w-fit rounded-full bg-white px-2.5 py-0.5 text-xs font-semibold shadow-sm ${colourOf(index).mark}`}
                  >
                    {tr.compare.referenceMark}
                  </span>
                )}
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {row(tr.compare.rows.source, (c) => tr.compare.sourceName(c.scenario.source))}
          {row(tr.compare.rows.initialFund, (c) => formatMoney(c.scenario.input.initialFundTry))}
          {row(tr.compare.rows.memberCount, (c) => String(c.scenario.input.memberCount))}
          {row(tr.compare.rows.monthlyDues, (c) => formatMoney(c.scenario.input.monthlyDuesTry))}
          {row(tr.compare.rows.rate, (c) => ratioToPercent(c.scenario.input.duesIncreaseRate))}
          {years.flatMap((year) => {
            const at = (c: ComparedScenario) => c.scenario.points.find((p) => p.years === year);
            return [
              row(
                tr.compare.yearBase(year),
                (c) => formatMoney(at(c)?.baseFundSizeTry ?? ''),
                true,
              ),
              row(tr.compare.yearScenario(year), (c) =>
                formatMoney(at(c)?.scenarioFundSizeTry ?? ''),
              ),
              row(tr.compare.yearOwn(year), (c) => formatMoney(at(c)?.differenceTry ?? '')),
              row(tr.compare.yearToReference(year), (c) => {
                const diff = c.differenceToReference?.find((d) => d.years === year);
                return diff ? (
                  signed(diff.differenceTry)
                ) : (
                  <>
                    <span aria-hidden="true">{tr.compare.noDifference}</span>
                    <span className="sr-only">{tr.compare.noDifferenceNote}</span>
                  </>
                );
              }),
            ];
          })}
        </tbody>
      </table>
    </div>
  );
}
