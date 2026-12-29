import type { LoanAgingInput, LoanInput, LoanPrepaymentInput } from './api';
import { formatDate, formatExact, formatRatioAsTypedPercent } from './format';
import { tr } from './tr';

/** One line of the print-only input summary (spec 0080): a label and the value as it is written on paper. */
export type SummaryRow = readonly [label: string, value: string];

const PERIOD = { monthly: tr.loan.periods.monthly, annual: tr.loan.periods.annual } as const;

/**
 * What the loan on screen was computed for, as the server received it (spec 0080, CB-1). Nothing is computed: amounts are the typed
 * decimals grouped without rounding, a ratio is a percentage by moving its decimal point in the text, every typed decimal kept (at least two, spec 0081), a date is rearranged as text.
 */
export function loanSummaryRows(loan: LoanInput): SummaryRow[] {
  const f = tr.loan.fields;
  return [
    [f.principal, formatExact(loan.principalTry)],
    [tr.loan.printSummary.rate, formatRatioAsTypedPercent(loan.rate)],
    [f.period, loan.ratePeriod === 'annual' ? tr.loan.printSummary.annualNominal : PERIOD.monthly],
    [f.term, loan.termMonths],
    [f.method, tr.loan.methods[loan.method]],
    [f.interestKind, tr.loan.kinds[loan.interestKind === 'simple' ? 'simple' : 'compound']],
    ...(loan.startDate === undefined
      ? []
      : [[tr.loan.printSummary.startDate, formatDate(loan.startDate)] as const]),
  ];
}

/** What the aging on screen was asked (spec 0080, CB-2): the month or, with a start date, the day "today"; what was paid; the late rate when one was sent. */
export function agingSummaryRows(input: LoanAgingInput): SummaryRow[] {
  const f = tr.loan.aging.fields;
  return [
    input.asOfDate === undefined
      ? [f.month, input.asOfMonth ?? '']
      : [f.asOfDate, formatDate(input.asOfDate)],
    [f.paid, formatExact(input.paidTry)],
    ...(input.lateRate === undefined
      ? []
      : [
          [tr.loan.printSummary.lateRate, formatRatioAsTypedPercent(input.lateRate)] as const,
          [f.latePeriod, PERIOD[input.lateRatePeriod ?? 'monthly']] as const,
        ]),
  ];
}

/**
 * What the extra payment on screen was asked (spec 0080, CB-3): the month, the amount and the effect. Spec 0083: with several, a month and an amount for each,
 * in order, the second and later ones numbered like on screen, and the effect once.
 */
export function prepaymentSummaryRows(input: LoanPrepaymentInput): SummaryRow[] {
  const t = tr.loan.prepay;
  const payments = input.prepayments ?? [{ month: input.extraMonth, amount: input.extraTry }];
  return [
    ...payments.flatMap((p, i): SummaryRow[] => [
      [i === 0 ? t.fields.month : t.nth.month(i + 1), p.month],
      [i === 0 ? t.fields.amount : t.nth.amount(i + 1), formatExact(p.amount)],
    ]),
    [t.effect.legend, input.effect === 'shortenTerm' ? t.effect.shorten : t.effect.lower],
  ];
}
