import { tr } from '../lib/tr';

/** BR-7: every screen that shows figures says the data is synthetic. */
export function SampleDataBadge() {
  return (
    <span className="inline-block rounded border border-amber-800 bg-amber-100 px-2 py-0.5 text-xs font-bold tracking-wide text-amber-950">
      {tr.sampleData}
    </span>
  );
}

/** BR-8: results are projections under assumptions, never forecasts. */
export function ProjectionNote() {
  return <span className="text-sm italic text-slate-800">{tr.projectionNote}</span>;
}
