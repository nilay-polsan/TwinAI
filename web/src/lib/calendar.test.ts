import type { LoanAging, LoanRow } from './api';
import { formatDate } from './format';
import { agingCsv, scheduleCsv } from './loanCsv';

// Spec 0054: the server's dates are shown and exported as text; nothing here makes a Date.
describe('formatDate', () => {
  it.each([
    ['2026-01-31', '31.01.2026'],
    ['2026-02-28', '28.02.2026'],
    ['2024-02-29', '29.02.2024'],
    ['2130-12-31', '31.12.2130'],
    ['2000-01-01', '01.01.2000'],
  ])('rearranges %s as %s', (input, expected) => {
    expect(formatDate(input)).toBe(expected);
  });

  it.each(['', 'abc', '2026-1-5', '2026-01-31T00:00:00', '31.01.2026', ' 2026-01-31'])(
    'returns %j as it came',
    (input) => {
      expect(formatDate(input)).toBe(input);
    },
  );
});

const totals = { totalInterestTry: '30', totalPaymentTry: '2030' };

function rows(dated: boolean): LoanRow[] {
  return [1, 2].map((month) => ({
    month,
    installmentTry: '1015',
    interestTry: '15',
    principalTry: '1000',
    remainingTry: String((2 - month) * 1000),
    ...(dated ? { dueDate: month === 1 ? '2026-02-28' : '2026-03-31' } : {}),
  }));
}

describe('scheduleCsv with due dates', () => {
  it('puts the due date after the month when the server sent dates', () => {
    const lines = scheduleCsv(rows(true), totals).split('\r\n');
    const header = lines.findIndex((l) => l.startsWith('Ay;'));

    expect(lines[header]).toBe(
      'Ay;Vade tarihi;Taksit (TRY);Faiz (TRY);Anapara (TRY);Kalan borç (TRY)',
    );
    expect(lines[header + 1]).toBe('1;28.02.2026;1015,00;15,00;1000,00;1000,00');
    expect(lines[header + 2]).toBe('2;31.03.2026;1015,00;15,00;1000,00;0,00');
  });

  it('is exactly the old file when there are no dates', () => {
    const lines = scheduleCsv(rows(false), totals).split('\r\n');
    const header = lines.findIndex((l) => l.startsWith('Ay;'));

    expect(lines[header]).toBe('Ay;Taksit (TRY);Faiz (TRY);Anapara (TRY);Kalan borç (TRY)');
    expect(lines[header + 1]).toBe('1;1015,00;15,00;1000,00;1000,00');
    expect(scheduleCsv(rows(false), totals)).not.toContain('Vade tarihi');
  });
});

function aging(asOfDate?: string): LoanAging {
  return {
    source: 'Synthetic',
    side: 'lender',
    method: 'annuity',
    asOfMonth: 3,
    ...(asOfDate === undefined ? {} : { asOfDate }),
    buckets: [
      { band: 'current', overdueTry: '1000', installmentCount: 1 },
      { band: 'days1To30', overdueTry: '0', installmentCount: 0 },
      { band: 'days31To60', overdueTry: '0', installmentCount: 0 },
      { band: 'days61To90', overdueTry: '0', installmentCount: 0 },
      { band: 'over90', overdueTry: '0', installmentCount: 0 },
    ],
    totals: { totalOverdueTry: '1000', notYetDueTry: '9000', remainingPrincipalTry: '9000' },
  };
}

describe('agingCsv with a day today', () => {
  it('adds the day as a line after the month when the server echoed it', () => {
    const lines = agingCsv(aging('2026-04-30')).split('\r\n');
    const month = lines.findIndex((l) => l.startsWith('Vadesi gelen taksit sayısı;'));

    expect(lines[month]).toBe('Vadesi gelen taksit sayısı;3');
    expect(lines[month + 1]).toBe('Bugünün tarihi;30.04.2026');
    expect(lines.some((l) => l.startsWith('Kaçıncı ay (bugün)'))).toBe(false);
  });

  it('is exactly the old file without it', () => {
    const csv = agingCsv(aging());

    expect(csv).not.toContain('Bugünün tarihi');
    expect(csv).toContain('Kaçıncı ay (bugün);3');
  });
});
