import { tr } from '../lib/tr';

/**
 * Spec 0064: one line under a horizontally scrollable table that tells narrow-screen users it scrolls.
 * It follows the scroll region directly and is hidden from the md breakpoint up (plain Tailwind classes, no inline style: the CSP has no style-src).
 */
export function ScrollHint() {
  return <p className="text-xs text-slate-700 md:hidden">{tr.loan.scrollHint}</p>;
}
