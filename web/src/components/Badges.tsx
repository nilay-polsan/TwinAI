import { tr } from '../lib/tr';

/** BR-8: results are projections under assumptions, never forecasts. */
export function ProjectionNote({
  className = 'text-slate-600 print:text-slate-700',
}: {
  className?: string;
}) {
  return <span className={`text-sm italic ${className}`}>{tr.projectionNote}</span>;
}
