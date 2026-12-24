import type { LoanAging, LoanSchedule, LoanYear } from './api';
import { toCsv } from './csv';
import { formatDate } from './format';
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

/** The payment plan as the CSV text: the server's figures as written (a point becomes a comma in `toCsv`), nothing computed here. */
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
      r.installmentTry,
      r.interestTry,
      r.principalTry,
      r.remainingTry,
    ]),
    [],
    [c.totalInterest, totals.totalInterestTry],
    [c.totalPayment, totals.totalPaymentTry],
  ]);
}

/**
 * The aging as the CSV text: one line per band, then the month "today" ends and the three totals, all as the server sent them.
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
      b.overdueTry,
      String(b.installmentCount),
      ...(late ? [b.lateInterestTry ?? ''] : []),
    ]),
    [],
    [`${a.totals.overdue} (TRY)`, aging.totals.totalOverdueTry],
    [`${a.totals.notYetDue} (TRY)`, aging.totals.notYetDueTry],
    [`${a.totals.remaining} (TRY)`, aging.totals.remainingPrincipalTry],
    ...(late
      ? [
          [c.totalLateInterest, aging.totals.totalLateInterestTry ?? ''],
          [c.totalDueWithLateInterest, aging.totals.totalDueWithLateInterestTry ?? ''],
        ]
      : []),
  ]);
}

/**
 * Spec 0062: the yearly summary as the CSV text. The effective yearly rate (spec 0053) goes on a line of its own above the table as the
 * server's ratio text; a simple-interest plan has none, so no such line is written (and it says "Basit" instead). Nothing is computed here.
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
    ...(effectiveAnnualRate === undefined ? [] : [[c.effective, effectiveAnnualRate], []]),
    [y.year, y.months, y.interest, y.principal, y.payment, y.ending],
    ...years.map((r) => [
      String(r.year),
      String(r.months),
      r.interestTry,
      r.principalTry,
      r.paymentTry,
      r.endingBalanceTry,
    ]),
  ]);
}
