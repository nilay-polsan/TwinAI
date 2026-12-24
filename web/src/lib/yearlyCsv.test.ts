import type { LoanYear } from './api';
import { yearlyCsv } from './loanCsv';

// Spec 0062: the yearly summary as CSV text, the server's figures as written (nothing is computed here).
const YEARS: LoanYear[] = [
  {
    year: 1,
    months: 12,
    interestTry: '100.5',
    principalTry: '1000',
    paymentTry: '1100.5',
    endingBalanceTry: '10000',
  },
  {
    year: 2,
    months: 6,
    interestTry: '200.25',
    principalTry: '2000',
    paymentTry: '2200.25',
    endingBalanceTry: '0',
  },
];
const RATE = '0.268241794562545318301696';

describe('yearlyCsv (spec 0062, CB-1, CB-3)', () => {
  it('writes the note, the effective rate, the header and one line per year, in the Excel (tr-TR) form', () => {
    const text = yearlyCsv(YEARS, RATE);
    expect(text.startsWith('﻿varsayıma dayalı projeksiyon\r\n\r\n')).toBe(true);
    expect(text).toContain('Efektif yıllık faiz (oran);0,268241794562545318301696\r\n\r\n');
    expect(text).toContain(
      'Yıl;Ay sayısı;Faiz (TRY);Anapara (TRY);Ödeme (TRY);Dönem sonu kalan (TRY)\r\n',
    );
    expect(text).toContain('1;12;100,50;1000,00;1100,50;10000,00\r\n');
    expect(text.endsWith('2;6;200,25;2000,00;2200,25;0,00\r\n')).toBe(true);
    expect(text).not.toContain('Faiz türü');
    expect(text).not.toContain('ÖRNEK VERİ');
  });

  it('says "Basit" on a line of its own and writes no effective rate for a simple-interest plan', () => {
    const text = yearlyCsv(YEARS, undefined, 'simple');
    expect(text).toContain('Faiz türü;Basit\r\n');
    expect(text).not.toContain('Efektif');
  });

  it('writes no effective rate line when the server sent none, and nothing else changes', () => {
    const text = yearlyCsv(YEARS, undefined);
    expect(text).not.toContain('Efektif');
    expect(text).not.toContain('Faiz türü');
    expect(text.split('\r\n').filter((l) => /^\d+;/.test(l))).toHaveLength(2);
  });

  it('does not write a figure that would start a formula as one (the cell guard of spec 0050 applies)', () => {
    const text = yearlyCsv([{ ...(YEARS[0] as LoanYear), interestTry: '=1+1' }], RATE);
    expect(text).toContain("'=1+1");
  });
});
