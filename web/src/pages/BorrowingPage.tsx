import { useEffect, useRef, useState, type SubmitEvent } from 'react';
import { ProjectionNote } from '../components/Badges';
import { ChoiceGroup } from '../components/ChoiceGroup';
import { Field } from '../components/Field';
import { LoanAgingPanel } from '../components/LoanAgingPanel';
import { LoanBalanceChart } from '../components/LoanBalanceChart';
import { LoanSplitChart } from '../components/LoanSplitChart';
import { LoanEffectiveRate } from '../components/LoanEffectiveRate';
import { LoanMethodCompare } from '../components/LoanMethodCompare';
import { LoanPrepaymentPanel } from '../components/LoanPrepaymentPanel';
import { LoanScheduleTable } from '../components/LoanScheduleTable';
import { LoanSummaryTiles } from '../components/LoanSummaryTiles';
import { LoanYearlyTable } from '../components/LoanYearlyTable';
import { PrintButton } from '../components/PrintButton';
import { PrintInputSummary } from '../components/PrintInputSummary';
import {
  ApiError,
  NetworkError,
  api,
  type FieldErrors,
  type LoanInput,
  type LoanSchedule,
} from '../lib/api';
import { moneyReading, normalizeMoney, normalizeNumber, percentToRatio } from '../lib/inputs';
import { loadLoanForm, saveLoanForm } from '../lib/loanFormMemory';
import { loanSummaryRows } from '../lib/printSummary';
import { tr } from '../lib/tr';

const iconProps = {
  width: 14,
  height: 14,
  viewBox: '0 0 24 24',
  fill: 'none',
  stroke: 'currentColor',
  strokeWidth: 2,
  strokeLinecap: 'round',
  strokeLinejoin: 'round',
} as const;
const ICON_PRINCIPAL = (
  <svg {...iconProps}>
    <rect x="3" y="6" width="18" height="12" rx="2.5" />
    <circle cx="12" cy="12" r="2.5" />
  </svg>
);
const ICON_RATE = (
  <svg {...iconProps}>
    <path d="m4 17 6-6 4 4 6-8M15 7h5v5" />
  </svg>
);
const ICON_TERM = (
  <svg {...iconProps}>
    <rect x="3" y="5" width="18" height="16" rx="2.5" />
    <path d="M3 10h18M8 3v4M16 3v4" />
  </svg>
);

const PRIMARY_BUTTON =
  'rounded-xl bg-linear-to-r from-indigo-600 via-violet-700 to-fuchsia-600 px-5 py-2.5 font-semibold text-white shadow-md shadow-violet-500/30 motion-safe:transition motion-safe:duration-150 hover:from-indigo-700 hover:via-violet-700 hover:to-fuchsia-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700';

// The glass card every block of the page sits on (spec 0041): at least 80 % white with a blur, so the text inside keeps AA contrast.
const CARD =
  'relative overflow-hidden rounded-3xl border border-white/70 bg-white/85 p-5 shadow-xl shadow-indigo-900/10 ring-1 ring-slate-900/5 backdrop-blur-xl md:p-6 print:overflow-visible print:rounded-none print:border-0 print:bg-white print:p-0 print:shadow-none print:ring-0 print:backdrop-blur-none';

/** A thin gradient line along the top edge of a card; decorative. The classes are written out in full so Tailwind finds them. */
function CardAccent({ from, via, to }: { from: string; via: string; to: string }) {
  return (
    <span
      aria-hidden="true"
      className={`pointer-events-none absolute inset-x-0 top-0 h-1 bg-linear-to-r ${from} ${via} ${to} print:hidden`}
    />
  );
}

// The reference of the request: 10 000 TRY at 2 % a month over a year, equal instalments.
const REFERENCE = {
  principal: '10000',
  rate: '2',
  period: 'monthly',
  term: '12',
  method: 'annuity',
  interestKind: 'compound',
  startDate: '',
} as const satisfies Record<string, string>;

interface FormState {
  principal: string;
  rate: string;
  period: LoanInput['ratePeriod'];
  term: string;
  method: LoanInput['method'];
  /** Spec 0058: 'compound' is the plan as it always was and is not sent. */
  interestKind: 'compound' | 'simple';
  /** Spec 0054: optional; '' means none. */
  startDate: string;
}

type FieldKey = 'principal' | 'rate' | 'term' | 'startDate';
type Errors = Partial<Record<FieldKey | 'form', string>>;

const SERVER_FIELD: Record<string, FieldKey> = {
  principal: 'principal',
  rate: 'rate',
  term: 'term',
  startDate: 'startDate',
};

/** What the server receives: invariant text; judging it (range, decimals, number or not) is the server's job. */
function toWire(form: FormState): LoanInput {
  return {
    principalTry: normalizeMoney(form.principal),
    rate: percentToRatio(form.rate),
    ratePeriod: form.period,
    termMonths: normalizeNumber(form.term),
    method: form.method,
    // Spec 0057: the screen has only the lending side; the server still accepts "borrower" for other callers.
    side: 'lender',
    ...(form.interestKind === 'simple' ? { interestKind: 'simple' as const } : {}),
    ...(form.startDate.trim() === '' ? {} : { startDate: form.startDate.trim() }),
  };
}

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

interface Shown {
  /** The wire input the figures were computed for: the result is shown only while the form still matches. */
  key: string;
  /** The same input as a request body, so the aging below is asked for this loan and no other. */
  wire: LoanInput;
  schedule: LoanSchedule;
}

const PERIODS = [
  { value: 'monthly', label: tr.loan.periods.monthly },
  { value: 'annual', label: tr.loan.periods.annual },
] as const;
const KINDS = [
  { value: 'compound', label: tr.loan.kinds.compound },
  { value: 'simple', label: tr.loan.kinds.simple },
] as const;
const METHODS = [
  { value: 'annuity', label: tr.loan.methods.annuity },
  { value: 'equalPrincipal', label: tr.loan.methods.equalPrincipal },
  { value: 'bullet', label: tr.loan.methods.bullet },
] as const;

export function BorrowingPage() {
  // Spec 0063: what was typed earlier in this tab comes back; the answer never does.
  const [form, setForm] = useState<FormState>(() => loadLoanForm() ?? REFERENCE);
  const [errors, setErrors] = useState<Errors>({});
  const [calculating, setCalculating] = useState(false);
  const [shown, setShown] = useState<Shown | null>(null);
  // Bumped by every edit and calculation: an answer that finds it changed arrives late and is not used.
  const epoch = useRef(0);

  useEffect(() => {
    saveLoanForm(form);
  }, [form]);

  const key = JSON.stringify(toWire(form));
  const result = shown?.key === key ? shown.schedule : null;

  function change<K extends keyof FormState>(field: K, value: FormState[K]) {
    epoch.current += 1;
    setCalculating(false);
    setForm((current) => ({ ...current, [field]: value }));
  }

  function calculate(event: SubmitEvent) {
    event.preventDefault();
    epoch.current += 1;
    const startedAt = epoch.current;
    setCalculating(true);
    setErrors({});
    api.loanSchedule(toWire(form)).then(
      (schedule) => {
        if (epoch.current !== startedAt) return;
        setShown({ key, wire: toWire(form), schedule });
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
    <div className="relative isolate mx-auto flex max-w-6xl flex-col gap-6">
      <header className="relative overflow-hidden rounded-3xl bg-linear-to-br from-fuchsia-700 via-violet-700 to-indigo-700 p-6 text-white shadow-xl shadow-violet-600/25 md:p-8 print:rounded-none print:bg-none print:bg-white print:p-0 print:text-slate-900 print:shadow-none">
        <div className="relative flex flex-col gap-2">
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="text-3xl font-bold tracking-tight md:text-4xl">{tr.loan.title}</h1>
          </div>
          <p className="max-w-2xl text-white print:text-slate-800">{tr.loan.intro}</p>
          <ProjectionNote className="text-white print:text-slate-700" />
        </div>
      </header>

      <form
        onSubmit={calculate}
        className={`${CARD} grid gap-5 lg:grid-cols-3 print:hidden`}
        noValidate
      >
        <CardAccent from="from-fuchsia-500" via="via-violet-500" to="to-indigo-500" />
        <Field
          label={tr.loan.fields.principal}
          value={form.principal}
          onChange={(v) => {
            change('principal', v);
          }}
          error={errors.principal}
          hint={`${tr.loan.hints.principal} ${tr.money.note}`}
          reading={moneyReading(form.principal)}
          inputMode="decimal"
          icon={ICON_PRINCIPAL}
          accent="indigo"
        />
        <Field
          label={tr.loan.fields.rate}
          value={form.rate}
          onChange={(v) => {
            change('rate', v);
          }}
          error={errors.rate}
          hint={tr.loan.hints.rate}
          inputMode="decimal"
          icon={ICON_RATE}
          accent="fuchsia"
        />
        <Field
          label={tr.loan.fields.term}
          value={form.term}
          onChange={(v) => {
            change('term', v);
          }}
          error={errors.term}
          hint={tr.loan.hints.term}
          inputMode="numeric"
          icon={ICON_TERM}
          accent="teal"
        />
        <div className="flex flex-col gap-2">
          <ChoiceGroup
            legend={tr.loan.fields.period}
            value={form.period}
            options={PERIODS}
            describedBy={form.period === 'annual' ? 'loan-annual-note' : undefined}
            onChange={(v) => {
              change('period', v);
            }}
          />
          {form.period === 'annual' && (
            <p id="loan-annual-note" className="text-xs text-slate-700">
              {tr.loan.annualNote}
            </p>
          )}
        </div>
        <div className="lg:col-span-2">
          <ChoiceGroup
            legend={tr.loan.fields.method}
            value={form.method}
            options={METHODS}
            describedBy="loan-method-help"
            onChange={(v) => {
              change('method', v);
            }}
          />
          <p id="loan-method-help" className="mt-1.5 text-xs text-slate-700">
            {tr.loan.methodHelp[form.method]}
          </p>
        </div>
        <div className="flex flex-col gap-2 lg:col-span-2">
          <ChoiceGroup
            legend={tr.loan.fields.interestKind}
            value={form.interestKind}
            options={KINDS}
            describedBy="loan-kind-help"
            onChange={(v) => {
              change('interestKind', v);
            }}
          />
          <p id="loan-kind-help" className="text-xs text-slate-700">
            {tr.loan.kindHelp[form.interestKind]}
          </p>
        </div>
        <Field
          label={tr.loan.fields.startDate}
          value={form.startDate}
          onChange={(v) => {
            change('startDate', v);
          }}
          error={errors.startDate}
          hint={tr.loan.hints.startDate}
          type="date"
          accent="sky"
        />
        <div className="flex flex-col gap-2 lg:col-span-3">
          {errors.form && (
            <p
              role="alert"
              className="rounded-xl border border-rose-300 bg-rose-50 px-3 py-2 font-medium text-rose-900"
            >
              {errors.form}
            </p>
          )}
          <button
            type="submit"
            disabled={calculating}
            className={`self-start ${PRIMARY_BUTTON} disabled:opacity-70`}
          >
            {calculating ? tr.loan.calculating : tr.loan.calculate}
          </button>
        </div>
      </form>

      <div className={CARD}>
        <CardAccent from="from-indigo-500" via="via-sky-500" to="to-teal-500" />
        <LoanMethodCompare loan={toWire(form)} />
      </div>

      <section aria-labelledby="loan-results-title" className="grid gap-5 lg:grid-cols-12">
        <div className={`${CARD} flex flex-col gap-3 lg:col-span-12`}>
          <CardAccent from="from-violet-500" via="via-fuchsia-500" to="to-pink-500" />
          <div className="flex flex-wrap items-center gap-3">
            <h2 id="loan-results-title" className="text-xl font-semibold tracking-tight">
              {tr.loan.resultsTitle}
            </h2>
            <ProjectionNote />
            {result && (
              <span className="ml-auto">
                <PrintButton />
              </span>
            )}
          </div>
          {calculating && (
            <p role="status" aria-live="polite">
              {tr.loan.calculating}
            </p>
          )}
          {!result && !calculating && <p>{tr.loan.empty}</p>}
          {result && shown && <PrintInputSummary rows={loanSummaryRows(shown.wire)} />}
        </div>
        {result && (
          <>
            <div className="lg:col-span-12">
              <LoanSummaryTiles schedule={result} />
            </div>
            <div className="lg:col-span-12">
              {result.effectiveAnnualRate === undefined ? (
                <p className="text-sm text-slate-700">{tr.loan.simpleNotApplied.effective}</p>
              ) : (
                <LoanEffectiveRate rate={result.effectiveAnnualRate} />
              )}
            </div>
            <div className={`${CARD} self-start lg:col-span-12 xl:col-span-5`}>
              <CardAccent from="from-fuchsia-500" via="via-violet-500" to="to-sky-500" />
              <div className="flex flex-col gap-8">
                <LoanBalanceChart rows={result.rows} />
                <LoanSplitChart rows={result.rows} />
              </div>
            </div>
            <div className={`${CARD} lg:col-span-12 xl:col-span-7`}>
              <CardAccent from="from-sky-500" via="via-indigo-500" to="to-violet-500" />
              <LoanScheduleTable
                rows={result.rows}
                totals={result.totals}
                interestKind={result.interestKind}
              />
            </div>
            {result.yearly.length > 1 && (
              <div className={`${CARD} lg:col-span-12`}>
                <CardAccent from="from-violet-500" via="via-fuchsia-500" to="to-sky-500" />
                <LoanYearlyTable
                  years={result.yearly}
                  effectiveAnnualRate={result.effectiveAnnualRate}
                  interestKind={result.interestKind}
                />
              </div>
            )}
            {shown && (
              <div className={`${CARD} lg:col-span-12`}>
                <CardAccent from="from-sky-500" via="via-teal-500" to="to-indigo-500" />
                <LoanAgingPanel key={shown.key} loan={shown.wire} />
              </div>
            )}
            {shown && (
              <div className={`${CARD} lg:col-span-12`}>
                <CardAccent from="from-teal-500" via="via-sky-500" to="to-indigo-500" />
                {shown.wire.interestKind === 'simple' ? (
                  <p className="text-sm text-slate-700">{tr.loan.simpleNotApplied.prepay}</p>
                ) : (
                  <LoanPrepaymentPanel key={shown.key} loan={shown.wire} />
                )}
              </div>
            )}
          </>
        )}
      </section>
    </div>
  );
}
