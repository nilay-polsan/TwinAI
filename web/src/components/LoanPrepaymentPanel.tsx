import { Fragment, useId, useRef, useState, type SubmitEvent } from 'react';
import {
  ApiError,
  NetworkError,
  api,
  type FieldErrors,
  type LoanInput,
  type LoanPrepayment,
  type LoanPrepaymentInput,
  type PrepaymentItem,
} from '../lib/api';
import { formatMoney } from '../lib/format';
import { PREPAYMENT_FILE_NAME, prepaymentCsv } from '../lib/loanCsv';
import { moneyReading, normalizeMoney, normalizeNumber } from '../lib/inputs';
import { prepaymentSummaryRows } from '../lib/printSummary';
import { tr } from '../lib/tr';
import { ProjectionNote } from './Badges';
import { ChoiceGroup } from './ChoiceGroup';
import { CsvDownloadButton } from './CsvDownloadButton';
import { Field } from './Field';
import { PrintInputSummary } from './PrintInputSummary';
import { ScrollHint } from './ScrollHint';

const BUTTON =
  'self-start rounded-xl bg-linear-to-r from-indigo-600 via-violet-600 to-fuchsia-600 px-5 py-2.5 font-semibold text-white shadow-md shadow-violet-500/30 motion-safe:transition motion-safe:duration-150 hover:from-indigo-700 hover:via-violet-700 hover:to-fuchsia-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700 disabled:opacity-70';

const SECONDARY =
  'self-start rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-800 hover:bg-slate-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700 disabled:opacity-70';

type Effect = LoanPrepaymentInput['effect'];
/** Spec 0083: most extra payments one plan takes (the server's limit; it judges, this only stops adding rows). */
const MAX_PAYMENTS = 60;

/** A field of the list is keyed "<row>.month" or "<row>.amount" (rows count from 0); the others are the effect and the form. */
type Errors = Partial<Record<string, string>>;

/** The server's field name as the key it belongs to: the flat fields are the first row, "prepayments[1].month" is row 1, what is not a field of one row is the form's. */
function errorKey(field: string): string {
  if (field === 'extraMonth') return '0.month';
  if (field === 'extraTry') return '0.amount';
  if (field === 'effect') return 'effect';
  const item = /^prepayments\[(\d+)\]\.(month|amount)$/.exec(field);
  return item ? `${item[1] ?? ''}.${item[2] ?? ''}` : 'form';
}

function mapErrors(fieldErrors: FieldErrors): Errors {
  const errors: Errors = {};
  for (const [field, messages] of Object.entries(fieldErrors)) {
    const key = errorKey(field);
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

/** The month the extra payment is offered at: the sixth, or for a short loan the month before its last (a starting point, not a figure). */
function defaultMonth(termMonths: string): string {
  const term = Number.parseInt(termMonths, 10);
  return Number.isInteger(term) && term >= 2 && term <= 6 ? String(term - 1) : '6';
}

interface PaymentRow {
  /** Stable identity of the row while others are added or removed (the fields keep their text). */
  id: number;
  month: string;
  amount: string;
}

interface Shown {
  /** The wire input the figures were computed for: the plan is shown only while the fields still match it. */
  key: string;
  plan: LoanPrepayment;
}

/**
 * Spec 0051: what an extra payment does to the loan on screen. The loan is the one the plan above was computed for; the screen adds the month, the amount
 * and the effect, sends them with it and shows the server's new plan. It computes nothing.
 */
export function LoanPrepaymentPanel({ loan }: { loan: LoanInput }) {
  const titleId = useId();
  const noteId = useId();
  const t = tr.loan.prepay;
  const bullet = loan.method === 'bullet';
  const nextId = useRef(1);
  const [rows, setRows] = useState<PaymentRow[]>(() => [
    { id: 0, month: defaultMonth(loan.termMonths), amount: '' },
  ]);
  const [chosen, setChosen] = useState<Effect>('shortenTerm');
  const [errors, setErrors] = useState<Errors>({});
  const [calculating, setCalculating] = useState(false);
  const [shown, setShown] = useState<Shown | null>(null);
  // Bumped by every edit and calculation: an answer that finds it changed arrives late and is not used.
  const epoch = useRef(0);

  // A bullet loan has no instalment to keep, so it can only lower what is left.
  const effect: Effect = bullet ? 'lowerInstallment' : chosen;
  // One extra payment goes as the single month and amount, as it always did; several go as a list (the server takes never both).
  const payments: PrepaymentItem[] = rows.map((r) => ({
    month: normalizeNumber(r.month),
    amount: normalizeMoney(r.amount),
  }));
  const [first, ...more] = payments;
  const wire = (): LoanPrepaymentInput =>
    more.length === 0 && first
      ? { ...loan, extraMonth: first.month, extraTry: first.amount, effect }
      : { ...loan, prepayments: payments, effect };
  const key = JSON.stringify(wire());
  const result = shown?.key === key ? shown.plan : null;

  function change(next: PaymentRow[]) {
    epoch.current += 1;
    setCalculating(false);
    setRows(next);
  }

  function edit(id: number, field: 'month' | 'amount', value: string) {
    change(rows.map((r) => (r.id === id ? { ...r, [field]: value } : r)));
  }

  // The errors name rows by their place, which a new or removed row moves: they are cleared rather than shown on the wrong row.
  function addRow() {
    setErrors({});
    change([...rows, { id: nextId.current++, month: '', amount: '' }]);
  }

  function removeRow(id: number) {
    setErrors({});
    change(rows.filter((r) => r.id !== id));
  }

  function calculate(event: SubmitEvent) {
    event.preventDefault();
    epoch.current += 1;
    const startedAt = epoch.current;
    setCalculating(true);
    setErrors({});
    api.loanPrepayment(wire()).then(
      (plan) => {
        if (epoch.current !== startedAt) return;
        setShown({ key, plan });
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

  const options: { value: Effect; label: string }[] = bullet
    ? [{ value: 'lowerInstallment', label: t.effect.lower }]
    : [
        { value: 'shortenTerm', label: t.effect.shorten },
        { value: 'lowerInstallment', label: t.effect.lower },
      ];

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
      <p className="text-slate-800">{t.intro}</p>
      <p className="text-sm text-slate-700">{t.rule}</p>
      {result && <PrintInputSummary rows={prepaymentSummaryRows(wire())} />}

      <form onSubmit={calculate} className="grid gap-4 print:hidden sm:grid-cols-2" noValidate>
        {rows.map((row, i) => (
          <Fragment key={row.id}>
            <Field
              label={i === 0 ? t.fields.month : t.nth.month(i + 1)}
              value={row.month}
              onChange={(v) => {
                edit(row.id, 'month', v);
              }}
              error={errors[`${String(i)}.month`]}
              hint={i === 0 ? t.hints.month : t.hints.monthNext}
              inputMode="numeric"
              accent="sky"
            />
            <Field
              label={i === 0 ? t.fields.amount : t.nth.amount(i + 1)}
              value={row.amount}
              onChange={(v) => {
                edit(row.id, 'amount', v);
              }}
              error={errors[`${String(i)}.amount`]}
              hint={`${t.hints.amount} ${tr.money.note}`}
              reading={moneyReading(row.amount)}
              inputMode="decimal"
              accent="teal"
            />
            {rows.length > 1 && (
              <button
                type="button"
                onClick={() => {
                  removeRow(row.id);
                }}
                className={`${SECONDARY} sm:col-span-2`}
              >
                {t.remove(i + 1)}
              </button>
            )}
          </Fragment>
        ))}
        <div className="flex flex-col gap-2 sm:col-span-2">
          <p className="text-sm text-slate-700">{t.listHint}</p>
          <button
            type="button"
            onClick={addRow}
            disabled={rows.length >= MAX_PAYMENTS}
            className={SECONDARY}
          >
            {t.add}
          </button>
        </div>
        <div className="flex flex-col gap-2 sm:col-span-2">
          <ChoiceGroup
            legend={t.effect.legend}
            value={effect}
            options={options}
            onChange={(v) => {
              epoch.current += 1;
              setCalculating(false);
              setChosen(v);
            }}
            describedBy={noteId}
          />
          <p id={noteId} className="text-sm text-slate-700">
            {bullet ? t.effect.bullet : t.effect.note}
          </p>
          {errors.effect && (
            <p role="alert" className="text-sm font-medium text-rose-800">
              {errors.effect}
            </p>
          )}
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
          <ul aria-label={t.totals.label} className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
            {[
              [t.totals.monthsSaved, String(result.monthsSaved)],
              [t.totals.interestDifference, formatMoney(result.totals.interestDifferenceTry)],
              [t.totals.newInterest, formatMoney(result.totals.totalInterestTry)],
              [t.totals.newPayment, formatMoney(result.totals.totalPaymentTry)],
            ].map(([label, value], i) => (
              <li
                key={label}
                data-tone={i}
                className="rounded-2xl border border-slate-200 bg-white p-4 shadow-sm"
              >
                <p className="text-sm font-medium text-slate-800">{label}</p>
                <p className="mt-1 text-xl font-bold tracking-tight text-slate-900 tabular-nums [overflow-wrap:anywhere]">
                  {value}
                </p>
              </li>
            ))}
          </ul>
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
                    {t.table.month}
                  </th>
                  <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                    {t.table.installment}
                  </th>
                  <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                    {t.table.interest}
                  </th>
                  <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                    {t.table.principal}
                  </th>
                  <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                    {t.table.extra}
                  </th>
                  <th scope="col" className="px-4 py-2.5 whitespace-nowrap">
                    {t.table.remaining}
                  </th>
                </tr>
              </thead>
              <tbody>
                {result.rows.map((row) => (
                  <tr
                    key={row.month}
                    className="border-b border-slate-100 last:border-b-0 hover:bg-violet-50/70 print:break-inside-avoid"
                  >
                    <th scope="row" className="px-4 py-2 text-left font-medium whitespace-nowrap">
                      {row.month}
                    </th>
                    <td className="px-4 py-2 whitespace-nowrap">
                      {formatMoney(row.installmentTry)}
                    </td>
                    <td className="px-4 py-2 whitespace-nowrap">{formatMoney(row.interestTry)}</td>
                    <td className="px-4 py-2 whitespace-nowrap">{formatMoney(row.principalTry)}</td>
                    <td className="px-4 py-2 whitespace-nowrap">
                      {row.extraPaymentTry === '0' ? '' : formatMoney(row.extraPaymentTry)}
                    </td>
                    <td className="px-4 py-2 whitespace-nowrap">{formatMoney(row.remainingTry)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <ScrollHint />
          <CsvDownloadButton
            label={tr.csv.prepayment.button}
            fileName={PREPAYMENT_FILE_NAME}
            text={prepaymentCsv(result, first?.month ?? '', first?.amount ?? '', more)}
          />
        </div>
      )}
    </section>
  );
}
