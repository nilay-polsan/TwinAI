import type { LoanAging, LoanSchedule, LoanYear } from './api';
import { toCsv } from './csv';
import { formatDate, roundMoneyText as money, roundRatioAsPercentText } from './format';
import { tr } from './tr';

export const SCHEDULE_FILE_NAME = 'odeme-plani.csv';
export const AGING_FILE_NAME = 'yaslandirma.csv';
export const YEARLY_FILE_NAME = 'yillik-ozet.csv';

/** BR-8: a file that leaves the screen carries the same assumption note as the screen (the sample-data line was dropped by spec 0059). */
function notes(): string[][] {
  return [[tr.projectionNote], []];
}

/** Spec 0058: a simple-interest file says so on a line of its own; a compound one (the plan as it always was) is unchanged. */
function kindLines(interestKind: 'simple' | undefined, label: string): string[][] {
  return interestKind === 'simple' ? [[label, tr.loan.kinds.simple], []] : [];
}

/**
 * The payment plan as the CSV text (spec 0066: every MONEY cell of the three CSVs goes through `money`: two decimals, rounded on the text like the screen,
 * no thousands dots; month/year numbers, counts, dates and labels are written as they came, the effective yearly rate of the yearly CSV as a percentage (spec 0077); a point becomes a comma in `toCsv`).
 * Nothing is computed here.
 */
export function scheduleCsv(
  rows: LoanSchedule['rows'],
  totals: LoanSchedule['totals'],
  interestKind?: 'simple',
): string {
  const t = tr.loan.table;
  const c = tr.csv.schedule;
  // Spec 0054: the due date goes after the month when the server sent dates; without them the file is what it was.
  const dated = rows.some((r) => r.dueDate !== undefined);
  return toCsv([
    ...notes(),
    ...kindLines(interestKind, c.interestKind),
    [t.month, ...(dated ? [t.dueDate] : []), t.installment, t.interest, t.principal, t.remaining],
    ...rows.map((r) => [
      String(r.month),
      ...(dated ? [formatDate(r.dueDate ?? '')] : []),
      money(r.installmentTry),
      money(r.interestTry),
      money(r.principalTry),
      money(r.remainingTry),
    ]),
    [],
    [c.totalInterest, money(totals.totalInterestTry)],
    [c.totalPayment, money(totals.totalPaymentTry)],
  ]);
}

/**
 * The aging as the CSV text: one line per band, then the month "today" ends and the three totals; money cells are rounded to two decimals by `money`, the rest as the server sent it.
 * Spec 0060: when the server sent late interest (a late rate was asked for) the band table gets a late-interest column and the totals two more
 * lines; without it the file is what it always was.
 */
export function agingCsv(aging: LoanAging, interestKind?: 'simple'): string {
  const c = tr.csv.aging;
  const a = tr.loan.aging;
  const late =
    aging.totals.totalLateInterestTry !== undefined ||
    aging.buckets.some((b) => b.lateInterestTry !== undefined);
  return toCsv([
    ...notes(),
    ...kindLines(interestKind, c.interestKind),
    [aging.asOfDate === undefined ? c.month : c.dueCount, String(aging.asOfMonth)],
    ...(aging.asOfDate === undefined ? [] : [[c.asOfDate, formatDate(aging.asOfDate)]]),
    [],
    [c.band, c.amount, c.count, ...(late ? [c.lateInterest] : [])],
    ...aging.buckets.map((b) => [
      a.bands[b.band],
      money(b.overdueTry),
      String(b.installmentCount),
      ...(late ? [money(b.lateInterestTry ?? '')] : []),
    ]),
    [],
    [`${a.totals.overdue} (TRY)`, money(aging.totals.totalOverdueTry)],
    [`${a.totals.notYetDue} (TRY)`, money(aging.totals.notYetDueTry)],
    [`${a.totals.remaining} (TRY)`, money(aging.totals.remainingPrincipalTry)],
    ...(late
      ? [
          [c.totalLateInterest, money(aging.totals.totalLateInterestTry ?? '')],
          [c.totalDueWithLateInterest, money(aging.totals.totalDueWithLateInterestTry ?? '')],
        ]
      : []),
  ]);
}

/**
 * Spec 0062: the yearly summary as the CSV text. The effective yearly rate (spec 0053) goes on a line of its own above the table as the
 * screen's percentage without its sign (spec 0077: "26,82", two decimals, half to even, the point moved in the text); a simple-interest plan has none, so no such line is written (and it says "Basit" instead). Nothing is computed here.
 */
export function yearlyCsv(
  years: LoanYear[],
  effectiveAnnualRate?: string,
  interestKind?: 'simple',
): string {
  const c = tr.csv.yearly;
  const y = tr.loan.yearly;
  return toCsv([
    ...notes(),
    ...kindLines(interestKind, c.interestKind),
    ...(effectiveAnnualRate === undefined
      ? []
      : [[c.effective, roundRatioAsPercentText(effectiveAnnualRate)], []]),
    [y.year, y.months, y.interest, y.principal, y.payment, y.ending],
    ...years.map((r) => [
      String(r.year),
      String(r.months),
      money(r.interestTry),
      money(r.principalTry),
      money(r.paymentTry),
      money(r.endingBalanceTry),
    ]),
  ]);
}
