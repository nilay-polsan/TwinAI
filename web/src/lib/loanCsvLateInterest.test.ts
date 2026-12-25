import type { LoanAging } from './api';
import { toCsv } from './csv';
import { formatDate, roundMoneyText } from './format';
import { agingCsv } from './loanCsv';
import { tr } from './tr';

// Spec 0060: the late interest of the aging (spec 0052) is in the CSV too, as the server sent it; nothing is computed here.
const bands = ['current', 'days1To30', 'days31To60', 'days61To90', 'over90'] as const;

function aging(options: { late?: boolean; asOfDate?: string } = {}): LoanAging {
  const late = options.late === true;
  return {
    source: 'Synthetic',
    side: 'lender',
    method: 'annuity',
    asOfMonth: 3,
    ...(options.asOfDate === undefined ? {} : { asOfDate: options.asOfDate }),
    buckets: bands.map((band, i) => ({
      band,
      overdueTry: i === 0 ? '0' : `${String(i)}000.5`,
      installmentCount: i,
      ...(late ? { lateInterestTry: i === 0 ? '0' : `${String(i * 10)}.25` } : {}),
    })),
    totals: {
      totalOverdueTry: '10002',
      notYetDueTry: '6000',
      remainingPrincipalTry: '5000',
      ...(late
        ? {
            totalLateInterestTry: '100.0000000001',
            totalDueWithLateInterestTry: '10102.0000000001',
          }
        : {}),
    },
  };
}

function lines(csv: string): string[][] {
  return csv
    .replace(String.fromCharCode(0xfeff), '')
    .replace(/\r\n$/, '')
    .split('\r\n')
    .map((l) => (l === '' ? [] : l.split(';')));
}

/** The file as it was before spec 0060 (no late interest anywhere), rebuilt from the same pieces, to prove it is unchanged. */
function legacyAgingCsv(a: LoanAging): string {
  const c = tr.csv.aging;
  const t = tr.loan.aging;
  return toCsv([
    [tr.projectionNote],
    [],
    [a.asOfDate === undefined ? c.month : c.dueCount, String(a.asOfMonth)],
    ...(a.asOfDate === undefined ? [] : [[c.asOfDate, formatDate(a.asOfDate)]]),
    [],
    [c.band, c.amount, c.count],
    ...a.buckets.map((b) => [
      t.bands[b.band],
      roundMoneyText(b.overdueTry),
      String(b.installmentCount),
    ]),
    [],
    [`${t.totals.overdue} (TRY)`, roundMoneyText(a.totals.totalOverdueTry)],
    [`${t.totals.notYetDue} (TRY)`, roundMoneyText(a.totals.notYetDueTry)],
    [`${t.totals.remaining} (TRY)`, roundMoneyText(a.totals.remainingPrincipalTry)],
  ]);
}

describe('agingCsv with a late rate (spec 0060 CB-1)', () => {
  const rows = lines(agingCsv(aging({ late: true })));

  it('adds a "Gecikme faizi (TRY)" column to the band table, the figures rounded to two decimals with a decimal comma', () => {
    const header = rows.findIndex((l) => l[0] === 'Dilim');
    expect(rows[header]).toEqual(['Dilim', 'Tutar (TRY)', 'Taksit sayısı', 'Gecikme faizi (TRY)']);
    expect(rows.slice(header + 1, header + 6)).toEqual([
      ['Güncel', '0,00', '0', '0,00'],
      ['1–30 gün', '1000,50', '1', '10,25'],
      ['31–60 gün', '2000,50', '2', '20,25'],
      ['61–90 gün', '3000,50', '3', '30,25'],
      ['90+ gün', '4000,50', '4', '40,25'],
    ]);
  });

  it('writes the total late interest and the total with it after the three usual totals, as sent', () => {
    expect(rows.slice(-5)).toEqual([
      ['Vadesi gelmiş, ödenmemiş (TRY)', '10002,00'],
      ['Vadesi gelmemiş (TRY)', '6000,00'],
      ['Plana göre kalan anapara (TRY)', '5000,00'],
      ['Toplam gecikme faizi (TRY)', '100,00'],
      ['Gecikme faizi dahil toplam (TRY)', '10102,00'],
    ]);
  });

  it('carries no sample-data line and no late-rate line (the server does not send the rate back)', () => {
    const csv = agingCsv(aging({ late: true }));
    expect(csv).not.toContain('ÖRNEK VERİ');
    expect(csv).not.toContain('oranı');
  });
});

describe('agingCsv without a late rate (spec 0060 CB-2)', () => {
  it('is byte for byte the file it was before', () => {
    expect(agingCsv(aging())).toBe(legacyAgingCsv(aging()));
  });

  it('has no late-interest column or total', () => {
    const csv = agingCsv(aging());
    expect(csv).not.toContain('Gecikme faizi');
    expect(csv).not.toContain('gecikme faizi');
  });
});

describe('agingCsv with dates and a late rate (spec 0060 CB-4)', () => {
  it('keeps the date lines and adds the same late-interest column and totals', () => {
    const rows = lines(agingCsv(aging({ late: true, asOfDate: '2026-04-30' })));
    expect(rows).toContainEqual(['Vadesi gelen taksit sayısı', '3']);
    expect(rows).toContainEqual(['Bugünün tarihi', '30.04.2026']);
    expect(rows).toContainEqual(['Dilim', 'Tutar (TRY)', 'Taksit sayısı', 'Gecikme faizi (TRY)']);
    expect(rows.slice(-2)).toEqual([
      ['Toplam gecikme faizi (TRY)', '100,00'],
      ['Gecikme faizi dahil toplam (TRY)', '10102,00'],
    ]);
  });
});
