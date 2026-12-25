import type { LoanAging, LoanYear } from './api';
import { roundMoneyText } from './format';
import { agingCsv, scheduleCsv, yearlyCsv } from './loanCsv';
import { tr } from './tr';

// Spec 0066: the money cells of the three loan CSVs are written with two decimals, rounded on the text exactly like the screen (formatMoney:
// half to even on an exact tie), with no thousands dots. Rates, counts, dates and labels are untouched.

describe('roundMoneyText (spec 0066 CB-1)', () => {
  it.each([
    // the live-check finding: the 25-digit server figure
    ['974.8712698833794019153070517', '974.87'],
    ['1000', '1000.00'],
    ['0', '0.00'],
    ['1000.5', '1000.50'],
    ['100.0000000001', '100.00'],
    ['10102.0000000001', '10102.00'],
    ['12345678901234567.89', '12345678901234567.89'],
    ['999999999999999999.999', '1000000000000000000.00'],
    // exact ties go to the even cent, like the screen
    ['0.005', '0.00'],
    ['0.015', '0.02'],
    ['0.025', '0.02'],
    ['0.035', '0.04'],
    ['0.995', '1.00'],
    ['1.995', '2.00'],
    // just off a tie
    ['0.0050000001', '0.01'],
    ['0.004999', '0.00'],
    // figures seen in the existing CSV tests
    ['845.5959', '845.60'],
    ['9354.4041', '9354.40'],
    ['187.0881', '187.09'],
    ['658.5078', '658.51'],
    // signs: ASCII minus kept, no minus on a zero result
    ['-5', '-5.00'],
    ['-1.005', '-1.00'],
    ['-1.015', '-1.02'],
    ['-0.001', '0.00'],
    ['-0.005', '0.00'],
    // not a decimal text: returned as it came (the CSV cell guard still applies to it)
    ['', ''],
    ['abc', 'abc'],
    ['=1+1', '=1+1'],
    ['1,5', '1,5'],
  ])('%s -> %s', (input, expected) => {
    expect(roundMoneyText(input)).toBe(expected);
  });
});

/** The byte order mark Excel needs, built from its code so the source holds no invisible character. */
const BOM = String.fromCharCode(0xfeff);

function parse(csv: string): string[][] {
  return csv
    .replace(BOM, '')
    .split('\r\n')
    .filter((line, i, all) => i < all.length - 1 || line !== '')
    .map((line) => (line === '' ? [] : line.split(';')));
}

const LONG = '974.8712698833794019153070517';

describe('the three CSVs write money with two decimals (spec 0066 CB-1, CB-2)', () => {
  it('payment plan: money cells rounded, month and due date untouched', () => {
    const rows = [
      {
        month: 1,
        dueDate: '2026-02-28',
        installmentTry: LONG,
        interestTry: '200',
        principalTry: '774.8712698833794019153070517',
        remainingTry: '9225.1287301166205980846929483',
      },
    ];
    const lines = parse(
      scheduleCsv(rows, { totalInterestTry: '387.0881', totalPaymentTry: '10387.0881' }),
    );

    expect(lines).toContainEqual(['1', '28.02.2026', '974,87', '200,00', '774,87', '9225,13']);
    expect(lines.at(-2)).toEqual(['Toplam faiz (TRY)', '387,09']);
    expect(lines.at(-1)).toEqual(['Toplam ödeme (TRY)', '10387,09']);
  });

  it('payment plan without dates keeps its columns and only the money changes', () => {
    const rows = [
      {
        month: 3,
        installmentTry: '10',
        interestTry: '0.004',
        principalTry: '9.996',
        remainingTry: '0',
      },
    ];
    const lines = parse(scheduleCsv(rows, { totalInterestTry: '0', totalPaymentTry: '10' }));

    expect(lines).toContainEqual(['3', '10,00', '0,00', '10,00', '0,00']);
  });

  it('aging: amounts, late interest and totals rounded; counts, month and date untouched', () => {
    const aging: LoanAging = {
      source: 'Synthetic',
      side: 'lender',
      method: 'annuity',
      asOfMonth: 4,
      asOfDate: '2026-04-30',
      buckets: [
        { band: 'current', overdueTry: '1000', installmentCount: 1, lateInterestTry: '0' },
        {
          band: 'days1To30',
          overdueTry: LONG,
          installmentCount: 12,
          lateInterestTry: '30.0000000000001',
        },
        { band: 'days31To60', overdueTry: '0', installmentCount: 0, lateInterestTry: '0' },
        { band: 'days61To90', overdueTry: '0', installmentCount: 0, lateInterestTry: '0' },
        { band: 'over90', overdueTry: '0.004', installmentCount: 0, lateInterestTry: '0' },
      ],
      totals: {
        totalOverdueTry: '1974.8712698833794019153070517',
        notYetDueTry: '6000',
        remainingPrincipalTry: '5000.123456',
        totalLateInterestTry: '91.0000000000001',
        totalDueWithLateInterestTry: '2065.8712698833794019153070517',
      },
    };
    const lines = parse(agingCsv(aging));

    expect(lines).toContainEqual(['Bugünün tarihi', '30.04.2026']);
    expect(lines).toContainEqual([tr.loan.aging.bands.days1To30, '974,87', '12', '30,00']);
    expect(lines).toContainEqual(['Toplam gecikme faizi (TRY)', '91,00']);
    expect(lines).toContainEqual(['Gecikme faizi dahil toplam (TRY)', '2065,87']);
    const totals = lines.filter((l) => l.length === 2 && l[0]?.endsWith('(TRY)'));
    expect(totals.map((l) => l[1])).toEqual(
      expect.arrayContaining(['1974,87', '6000,00', '5000,12', '91,00', '2065,87']),
    );
    // no long decimal is left anywhere in the file
    expect(agingCsv(aging)).not.toMatch(/,\d{3,}/);
  });

  it('yearly summary: money rounded, year and months untouched, the effective rate keeps all its digits', () => {
    const years: LoanYear[] = [
      {
        year: 1,
        months: 12,
        interestTry: '100.0000000001',
        principalTry: LONG,
        paymentTry: '1100.5',
        endingBalanceTry: '9025.1287301166205980846929483',
      },
    ];
    const rate = '0.268241794562545318301696';
    const text = yearlyCsv(years, rate);
    const lines = parse(text);

    expect(lines).toContainEqual(['1', '12', '100,00', '974,87', '1100,50', '9025,13']);
    expect(text).toContain('Efektif yıllık faiz (oran);0,268241794562545318301696\r\n');
  });

  it('a text that is not a decimal figure is still guarded as a formula, not rounded', () => {
    const years: LoanYear[] = [
      {
        year: 1,
        months: 12,
        interestTry: '=1+1',
        principalTry: '1',
        paymentTry: '1',
        endingBalanceTry: '0',
      },
    ];

    expect(parse(yearlyCsv(years))).toContainEqual(['1', '12', "'=1+1", '1,00', '1,00', '0,00']);
  });
});
