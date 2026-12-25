import type { LoanAging, LoanRow } from './api';
import { toCsv } from './csv';
import { agingCsv, scheduleCsv, AGING_FILE_NAME, SCHEDULE_FILE_NAME } from './loanCsv';

const BOM = '﻿';

const rows: LoanRow[] = [
  {
    month: 1,
    installmentTry: '845.5959',
    interestTry: '200',
    principalTry: '645.5959',
    remainingTry: '9354.4041',
  },
  {
    month: 2,
    installmentTry: '845.5959',
    interestTry: '187.0881',
    principalTry: '658.5078',
    remainingTry: '0',
  },
];

const aging: LoanAging = {
  source: 'Synthetic',
  side: 'lender',
  method: 'annuity',
  asOfMonth: 6,
  buckets: [
    { band: 'current', overdueTry: '1000', installmentCount: 1 },
    { band: 'days1To30', overdueTry: '1000.5', installmentCount: 1 },
    { band: 'days31To60', overdueTry: '2000', installmentCount: 2 },
    { band: 'days61To90', overdueTry: '0', installmentCount: 0 },
    { band: 'over90', overdueTry: '12345678901234567.89', installmentCount: 3 },
  ],
  totals: { totalOverdueTry: '20000.5', notYetDueTry: '6000', remainingPrincipalTry: '5000' },
};

function parse(csv: string): string[][] {
  return csv
    .replace(BOM, '')
    .split('\r\n')
    .slice(0, -1)
    .map((line) => (line === '' ? [] : line.split(';')));
}

describe('file names (spec 0050, CB-1, CB-2)', () => {
  it('are the ASCII names the spec gives', () => {
    expect(SCHEDULE_FILE_NAME).toBe('odeme-plani.csv');
    expect(AGING_FILE_NAME).toBe('yaslandirma.csv');
  });
});

describe('scheduleCsv (CB-1, CB-3, CB-4)', () => {
  const csv = scheduleCsv(rows, { totalInterestTry: '387.0881', totalPaymentTry: '10387.0881' });
  const lines = parse(csv);

  it('opens with the assumption note and no sample-data line (BR-8; BR-7 label removed by spec 0059)', () => {
    expect(csv).not.toContain('ÖRNEK VERİ');
    expect(lines[0]).toEqual(['varsayıma dayalı projeksiyon']);
  });

  it('has the Turkish header and one line per month, money rounded to two decimals with a decimal comma', () => {
    const header = lines.findIndex((l) => l[0] === 'Ay');
    expect(lines[header]).toEqual([
      'Ay',
      'Taksit (TRY)',
      'Faiz (TRY)',
      'Anapara (TRY)',
      'Kalan borç (TRY)',
    ]);
    expect(lines[header + 1]).toEqual(['1', '845,60', '200,00', '645,60', '9354,40']);
    expect(lines[header + 2]).toEqual(['2', '845,60', '187,09', '658,51', '0,00']);
  });

  it('ends with the total interest and the total payment', () => {
    expect(lines.at(-2)).toEqual(['Toplam faiz (TRY)', '387,09']);
    expect(lines.at(-1)).toEqual(['Toplam ödeme (TRY)', '10387,09']);
  });

  it('is exactly what toCsv writes (BOM, CRLF)', () => {
    expect(csv.startsWith(BOM)).toBe(true);
    expect(csv.endsWith('\r\n')).toBe(true);
    expect(csv).toBe(toCsv(parseRows(csv)));
  });
});

describe('agingCsv (CB-2, CB-3, CB-4)', () => {
  const csv = agingCsv(aging);
  const lines = parse(csv);

  it('opens with the assumption note and no sample-data line (spec 0059)', () => {
    expect(csv).not.toContain('ÖRNEK VERİ');
    expect(lines[0]).toEqual(['varsayıma dayalı projeksiyon']);
  });

  it('has one line per band with its amount and instalment count, the band names as on screen', () => {
    const header = lines.findIndex((l) => l[0] === 'Dilim');
    expect(lines[header]).toEqual(['Dilim', 'Tutar (TRY)', 'Taksit sayısı']);
    expect(lines.slice(header + 1, header + 6)).toEqual([
      ['Güncel', '1000,00', '1'],
      ['1–30 gün', '1000,50', '1'],
      ['31–60 gün', '2000,00', '2'],
      ['61–90 gün', '0,00', '0'],
      ['90+ gün', '12345678901234567,89', '3'],
    ]);
  });

  it('ends with the three totals', () => {
    expect(lines.slice(-3)).toEqual([
      ['Vadesi gelmiş, ödenmemiş (TRY)', '20000,50'],
      ['Vadesi gelmemiş (TRY)', '6000,00'],
      ['Plana göre kalan anapara (TRY)', '5000,00'],
    ]);
  });

  it('carries the month "today" ends, as a plain figure', () => {
    expect(lines.some((l) => l[0] === 'Kaçıncı ay (bugün)' && l[1] === '6')).toBe(true);
  });
});

/** Reads the cells back (no quoting in these fixtures), to prove the builders go through toCsv. */
function parseRows(csv: string): string[][] {
  return csv
    .replace(BOM, '')
    .split('\r\n')
    .slice(0, -1)
    .map((line) => (line === '' ? [] : line.split(';').map((cell) => cell.replace(',', '.'))));
}
