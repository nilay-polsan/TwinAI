import { tr } from '../lib/tr';

const BUTTON =
  'self-start rounded-xl border border-indigo-300 bg-white px-4 py-2 text-sm font-semibold text-indigo-900 shadow-sm motion-safe:transition motion-safe:duration-150 hover:bg-indigo-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 print:hidden';

/** Spec 0075: opens the browser's print dialog for the page as it is; the print style (`print:` classes, `@page`) decides what reaches the paper. */
export function PrintButton() {
  return (
    <button
      type="button"
      className={BUTTON}
      onClick={() => {
        window.print();
      }}
    >
      {tr.loan.print.button}
    </button>
  );
}
