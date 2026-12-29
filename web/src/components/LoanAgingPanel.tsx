import { useId, useRef, useState, type SubmitEvent } from 'react';
import {
  ApiError,
  NetworkError,
  api,
  type FieldErrors,
  type LoanAging,
  type LoanAgingInput,
  type LoanInput,
} from '../lib/api';
import { formatMoney } from '../lib/format';
import { moneyReading, normalizeMoney, normalizeNumber, percentToRatio } from '../lib/inputs';
import { AGING_FILE_NAME, agingCsv } from '../lib/loanCsv';
import { agingSummaryRows } from '../lib/printSummary';
import { tr } from '../lib/tr';
import { ProjectionNote } from './Badges';
import { ChoiceGroup } from './ChoiceGroup';
import { CsvDownloadButton } from './CsvDownloadButton';
import { Field } from './Field';
import { LoanAgingChart } from './LoanAgingChart';
import { PrintInputSummary } from './PrintInputSummary';
import { ScrollHint } from './ScrollHint';

const BUTTON =
  'self-start rounded-xl bg-linear-to-r from-indigo-600 via-violet-600 to-fuchsia-600 px-5 py-2.5 font-semibold text-white shadow-md shadow-violet-500/30 motion-safe:transition motion-safe:duration-150 hover:from-indigo-700 hover:via-violet-700 hover:to-fuchsia-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700 disabled:opacity-70';

type FieldKey = 'month' | 'paid' | 'date' | 'lateRate';
type Errors = Partial<Record<FieldKey | 'form', string>>;

const SERVER_FIELD: Record<string, FieldKey> = {
  asOfMonth: 'month',
  asOfDate: 'date',
  paidTry: 'paid',
  lateRate: 'lateRate',
  lateRatePeriod: 'lateRate',
};

const LATE_PERIODS = [
  { value: 'monthly', label: tr.loan.periods.monthly },
  { value: 'annual', label: tr.loan.periods.annual },
] as const;

function mapErrors(fieldErrors: FieldErrors): Errors {
  const errors: Errors = {};
  for (const [field, messages] of Object.entries(fieldErrors)) {
    const key = SERVER_FIELD[field] ?? 'form';
    errors[key] = [errors[key], ...messages].filter(Boolean).join(' ');
  }
  return errors;
}

function errorMessage(error: unknown): Errors {
  if (error instanceof ApiError && error.status === 400 && Object.keys(error.fieldErrors).length) {
    return mapErrors(error.fieldErrors);
  }
  return { form: error instanceof NetworkError ? tr.networkError : tr.unexpectedError };
}

/** The month "today" ends, offered as the sixth month or, for a shorter loan, its last month (a starting point, not a figure). */
function defaultMonth(termMonths: string): string {
  const term = Number.parseInt(termMonths, 10);
  return Number.isInteger(term) && term >= 0 && term < 6 ? String(term) : '6';
}

interface Shown {
  /** The wire input the figures were computed for: the aging is shown only while the fields still match it. */
  key: string;
  aging: LoanAging;
}

/**
 * Spec 0046: how old the unpaid instalments of the loan on screen are. The loan is the one the plan above was computed for; the screen
 * adds the month and the amount paid, sends them with it and shows the server's bands. It computes nothing.
 */
export function LoanAgingPanel({ loan }: { loan: LoanInput }) {
  const titleId = useId();
  const [month, setMonth] = useState(() => defaultMonth(loan.termMonths));
  const [asOfDate, setAsOfDate] = useState('');
  const [paid, setPaid] = useState('0');
  // Spec 0052: empty means no late rate is sent and no late interest is asked for.
  const [lateRate, setLateRate] = useState('');
  const [latePeriod, setLatePeriod] = useState<'monthly' | 'annual'>('monthly');
  const [errors, setErrors] = useState<Errors>({});
  const [calculating, setCalculating] = useState(false);
  const [shown, setShown] = useState<Shown | null>(null);
  // Bumped by every edit and calculation: an answer that finds it changed arrives late and is not used.
  const epoch = useRef(0);

  // Spec 0054: with a start date the day "today" replaces the month (the server counts real days); without one nothing changes.
  const dated = loan.startDate !== undefined;
  const wire = (): LoanAgingInput => ({
    ...loan,
    ...(dated ? { asOfDate: asOfDate.trim() } : { asOfMonth: normalizeNumber(month) }),
    paidTry: normalizeMoney(paid),
    ...(lateRate.trim() === ''
      ? {}
      : { lateRate: percentToRatio(lateRate), lateRatePeriod: latePeriod }),
  });
  const key = JSON.stringify(wire());
  const result = shown?.key === key ? shown.aging : null;
  const t = tr.loan.aging;
  // The late-interest figures exist only when a late rate was sent (spec 0052); the screen shows what the server returned.
  const lateTotal = result?.totals.totalLateInterestTry;
  const lateDue = result?.totals.totalDueWithLateInterestTry;
  const hasLateInterest = lateTotal !== undefined && lateDue !== undefined;
  const tiles: [string, string][] = result
    ? [
        [t.totals.overdue, result.totals.totalOverdueTry],
        [t.totals.notYetDue, result.totals.notYetDueTry],
        [t.totals.remaining, result.totals.remainingPrincipalTry],
        ...(hasLateInterest
          ? ([
              [t.totals.lateInterest, lateTotal],
              [t.totals.dueWithLateInterest, lateDue],
            ] as [string, string][])
          : []),
      ]
    : [];

  function edit(set: (value: string) => void, value: string) {
    epoch.current += 1;
    setCalculating(false);
    set(value);
  }

  function calculate(event: SubmitEvent) {
    event.preventDefault();
    epoch.current += 1;
    const startedAt = epoch.current;
    setCalculating(true);
    setErrors({});
    api.loanAging(wire()).then(
      (aging) => {
        if (epoch.current !== startedAt) return;
        setShown({ key, aging });
        setCalculating(false);
      },
      (error: unknown) => {
        if (epoch.current !== startedAt) return;
        setShown(null);
        setErrors(errorMessage(error));
        setCalculating(false);
      },
    );
  }

  return (
    <section
      aria-labelledby={titleId}
      className={`flex flex-col gap-4${result ? '' : ' print:hidden'}`}
    >
      <div className="flex flex-wrap items-center gap-3">
        <h2 id={titleId} className="text-xl font-semibold tracking-tight">
          {t.title}
        </h2>
        <ProjectionNote />
      </div>
      <p className="text-slate-800">{dated ? t.introDated : t.intro}</p>
      <p className="text-sm text-slate-700">{dated ? t.ruleDated : t.rule}</p>
      {result && <PrintInputSummary rows={agingSummaryRows(wire())} />}

      <form onSubmit={calculate} className="grid gap-4 print:hidden sm:grid-cols-2" noValidate>
        {dated ? (
          <Field
            label={t.fields.asOfDate}
            value={asOfDate}
            onChange={(v) => {
              edit(setAsOfDate, v);
            }}
            error={errors.date}
            hint={t.hints.asOfDate}
            type="date"
            accent="sky"
          />
        ) : (
          <Field
            label={t.fields.month}
            value={month}
            onChange={(v) => {
              edit(setMonth, v);
            }}
            error={errors.month}
            hint={t.hints.month}
            inputMode="numeric"
            accent="sky"
          />
        )}
        <Field
          label={t.fields.paid}
          value={paid}
          onChange={(v) => {
            edit(setPaid, v);
          }}
          error={errors.paid}
          hint={`${t.hints.paid} ${t.hints.paidRounding} ${tr.money.note}`}
          reading={moneyReading(paid)}
          inputMode="decimal"
          accent="teal"
        />
        <Field
          label={t.fields.lateRate}
          value={lateRate}
          onChange={(v) => {
            edit(setLateRate, v);
          }}
          error={errors.lateRate}
          hint={dated ? t.hints.lateRateDated : t.hints.lateRate}
          inputMode="decimal"
          accent="fuchsia"
        />
        <ChoiceGroup
          legend={t.fields.latePeriod}
          value={latePeriod}
          options={LATE_PERIODS}
          onChange={(v) => {
            edit((value) => {
              setLatePeriod(value === 'annual' ? 'annual' : 'monthly');
            }, v);
          }}
        />
        <div className="flex flex-col gap-2 sm:col-span-2">
          {errors.form && (
            <p
              role="alert"
              className="rounded-xl border border-rose-300 bg-rose-50 px-3 py-2 font-medium text-rose-900"
            >
              {errors.form}
            </p>
          )}
          <button type="submit" disabled={calculating} className={BUTTON}>
            {calculating ? t.calculating : t.calculate}
          </button>
        </div>
      </form>

      {calculating && (
        <p role="status" aria-live="polite">
          {t.calculating}
        </p>
      )}

      {result && (
        <div className="flex flex-col gap-5">
          <CsvDownloadButton
            label={tr.csv.aging.button}
            fileName={AGING_FILE_NAME}
            text={agingCsv(result, loan.interestKind)}
          />
          <ul aria-label={t.totals.label} className="grid gap-4 sm:grid-cols-3">
            {tiles.map(([label, value], i) => (
              <li
                key={label}
                data-tone={i}
                className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm"
              >
                <p className="text-sm font-medium text-slate-800">{label}</p>
                <p className="mt-1 text-xl font-bold tracking-tight text-slate-900 tabular-nums [overflow-wrap:anywhere]">
                  {formatMoney(value)}
                </p>
              </li>
            ))}
          </ul>
          <div className="grid gap-5 xl:grid-cols-2">
            <LoanAgingChart buckets={result.buckets} />
            <div
              role="region"
              aria-label={t.table.scrollRegion}
              tabIndex={0}
              className="overflow-auto rounded-2xl border border-slate-200 bg-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 print:max-h-none print:overflow-visible"
            >
              <table className="w-full border-collapse text-right tabular-nums">
                <caption className="sr-only">{t.table.caption}</caption>
                <thead>
                  <tr className="border-b border-slate-200 bg-linear-to-r from-indigo-50 via-violet-50 to-fuchsia-50 text-sm text-slate-800">
                    <th scope="col" className="px-4 py-2.5 text-left whitespace-nowrap">
                      {t.table.band}
                    </th>
                    <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                      {t.table.count}
                    </th>
                    <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                      {t.table.amount}
                    </th>
                    {hasLateInterest && (
                      <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                        {t.table.lateInterest}
                      </th>
                    )}
                  </tr>
                </thead>
                <tbody>
                  {result.buckets.map((b) => (
                    <tr
                      key={b.band}
                      className="border-b border-slate-100 last:border-b-0 hover:bg-violet-50/70 print:break-inside-avoid"
                    >
                      <th scope="row" className="px-4 py-2 text-left font-medium whitespace-nowrap">
                        {t.bands[b.band]}
                      </th>
                      <td className="px-4 py-2 whitespace-nowrap">{b.installmentCount}</td>
                      <td className="px-4 py-2 whitespace-nowrap">{formatMoney(b.overdueTry)}</td>
                      {hasLateInterest && (
                        <td className="px-4 py-2 whitespace-nowrap">
                          {formatMoney(b.lateInterestTry ?? '0')}
                        </td>
                      )}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <ScrollHint />
          </div>
        </div>
      )}
    </section>
  );
}
