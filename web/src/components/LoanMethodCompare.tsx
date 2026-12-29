import { useId, useRef, useState } from 'react';
import { ApiError, NetworkError, api, type LoanInput, type LoanSchedule } from '../lib/api';
import { formatMoney } from '../lib/format';
import { COMPARE_FILE_NAME, compareCsv } from '../lib/loanCsv';
import { tr } from '../lib/tr';
import { ProjectionNote } from './Badges';
import { CsvDownloadButton } from './CsvDownloadButton';
import { ScrollHint } from './ScrollHint';

const BUTTON =
  'self-start rounded-xl bg-linear-to-r from-indigo-600 via-violet-700 to-fuchsia-600 px-5 py-2.5 font-semibold text-white shadow-md shadow-violet-500/30 motion-safe:transition motion-safe:duration-150 hover:from-indigo-700 hover:via-violet-700 hover:to-fuchsia-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700 disabled:opacity-70 print:hidden';

// The fixed order of the rows: identity only, never a ranking (spec 0002).
const METHODS = ['annuity', 'equalPrincipal', 'bullet'] as const;

type Outcome = { key: string; schedules: LoanSchedule[] } | { key: string; message: string };

/** The server's own Turkish message(s) of a refusal, each once (the three answers share one input, so they refuse alike). */
function failureMessage(error: unknown): string {
  if (error instanceof ApiError && error.status === 400) {
    const messages = [...new Set(Object.values(error.fieldErrors).flat())];
    if (messages.length) return messages.join(' ');
  }
  return error instanceof NetworkError ? tr.networkError : tr.unexpectedError;
}

/**
 * Spec 0049: the same loan under the three repayment methods, side by side. It asks the plan endpoint once per method and shows the
 * server's own figures (first and last instalment, total interest and payment); it adds, subtracts and ranks nothing.
 * The method of the plan above is no input here, so `loan.method` is left out of what the comparison belongs to.
 */
export function LoanMethodCompare({ loan }: { loan: LoanInput }) {
  const titleId = useId();
  const [outcome, setOutcome] = useState<Outcome | null>(null);
  // The form (key) a request is in flight for: editing the form frees the button, the older answer is dropped.
  const [pendingKey, setPendingKey] = useState<string | null>(null);
  // Bumped by every press: an answer of an older press is not used.
  const run = useRef(0);

  const key = JSON.stringify({ ...loan, method: null });
  // The result is shown only while the form still holds the loan it was computed for, so an edit removes it (and a late answer never shows).
  const current = outcome?.key === key ? outcome : null;
  const calculating = pendingKey === key;
  const t = tr.loan.compare;

  function compare() {
    run.current += 1;
    const started = run.current;
    setPendingKey(key);
    setOutcome(null);
    Promise.all(METHODS.map((method) => api.loanSchedule({ ...loan, method }))).then(
      (schedules) => {
        if (run.current !== started) return;
        setOutcome({ key, schedules });
        setPendingKey(null);
      },
      (error: unknown) => {
        if (run.current !== started) return;
        setOutcome({ key, message: failureMessage(error) });
        setPendingKey(null);
      },
    );
  }

  return (
    <section
      aria-labelledby={titleId}
      className={`flex flex-col gap-3${current && 'schedules' in current ? '' : ' print:hidden'}`}
    >
      <div className="flex flex-wrap items-center gap-3">
        <h2 id={titleId} className="text-xl font-semibold tracking-tight">
          {t.title}
        </h2>
        <ProjectionNote />
      </div>
      <p className="text-sm text-slate-700">{t.intro}</p>
      <button type="button" onClick={compare} disabled={calculating} className={BUTTON}>
        {calculating ? t.calculating : t.action}
      </button>
      <div aria-live="polite" className="flex flex-col gap-3">
        {current && 'message' in current && (
          <p
            role="alert"
            className="rounded-xl border border-rose-300 bg-rose-50 px-3 py-2 font-medium text-rose-900"
          >
            {current.message}
          </p>
        )}
        {current && 'schedules' in current && (
          <>
            <p className="text-sm font-medium text-slate-800">
              {t.kindLabel(tr.loan.kinds[loan.interestKind === 'simple' ? 'simple' : 'compound'])}
            </p>
            {loan.interestKind === 'simple' && (
              <p className="text-sm text-slate-700">{t.simpleNote}</p>
            )}
            <CompareTable
              schedules={current.schedules}
              interestKind={loan.interestKind === 'simple' ? 'simple' : undefined}
            />
          </>
        )}
      </div>
    </section>
  );
}

function CompareTable({
  schedules,
  interestKind,
}: {
  schedules: LoanSchedule[];
  interestKind?: 'simple';
}) {
  const c = tr.loan.compare.table;
  return (
    <>
      <div
        role="region"
        aria-label={c.scrollRegion}
        tabIndex={0}
        className="overflow-auto rounded-2xl border border-slate-200 bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 print:max-h-none print:overflow-visible"
      >
        <table className="w-full min-w-xl border-collapse text-right tabular-nums">
          <caption className="sr-only">{c.caption}</caption>
          <thead>
            <tr className="border-b border-slate-200 bg-linear-to-r from-indigo-50 via-violet-50 to-fuchsia-50 text-sm text-slate-800">
              <th scope="col" className="px-3 py-2.5 text-left xl:px-4">
                {c.method}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.first}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.last}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.interest}
              </th>
              <th scope="col" className="px-3 py-2.5 xl:px-4">
                {c.total}
              </th>
            </tr>
          </thead>
          <tbody>
            {schedules.map((schedule) => (
              <tr
                key={schedule.method}
                className="border-b border-slate-100 last:border-b-0 hover:bg-violet-50/70 print:break-inside-avoid"
              >
                <th scope="row" className="px-3 py-2 text-left font-medium xl:px-4">
                  {tr.loan.methods[schedule.method]}
                </th>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">
                  {formatMoney(schedule.rows[0]?.installmentTry ?? '')}
                </td>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">
                  {formatMoney(schedule.rows.at(-1)?.installmentTry ?? '')}
                </td>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">
                  {formatMoney(schedule.totals.totalInterestTry)}
                </td>
                <td className="px-3 py-2 whitespace-nowrap xl:px-4">
                  {formatMoney(schedule.totals.totalPaymentTry)}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <ScrollHint />
      <CsvDownloadButton
        label={tr.csv.compare.button}
        fileName={COMPARE_FILE_NAME}
        text={compareCsv(schedules, interestKind)}
      />
    </>
  );
}
