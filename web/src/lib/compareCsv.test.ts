import type { LoanPrepayment, LoanSchedule } from './api';
import { compareCsv, prepaymentCsv } from './loanCsv';

// Spec 0074: the comparison and the prepayment plan as CSV text, the figures as the server wrote them (nothing is computed here).
function schedule(
  method: LoanSchedule['method'],
  first: string,
  last: string,
  interest: string,
  payment: string,
): LoanSchedule {
  return {
    source: 'Synthetic',
    side: 'lender',
    method,
    monthlyRate: '0.02',
    rows: [
      {
        month: 1,
        installmentTry: first,
        interestTry: '1',
        principalTry: '1',
        remainingTry: '1',
      },
      { month: 2, installmentTry: last, interestTry: '1', principalTry: '1', remainingTry: '0' },
    ],
    totals: { totalInterestTry: interest, totalPaymentTry: payment },
    yearly: [],
  } as unknown as LoanSchedule;
}

const SCHEDULES = [
  schedule('annuity', '845.5959', '845.5959', '1347.1', '11347.1'),
  schedule('equalPrincipal', '1000', '850.005', '1300', '11300'),
  schedule('bullet', '200', '10200', '2400.015', '12400'),
];

describe('compareCsv (spec 0074, CB-1, CB-3, CB-4)', () => {
  it('writes the note, the interest kind, the header and one line per method in the fixed order, in the Excel (tr-TR) form', () => {
    const text = compareCsv(SCHEDULES);
    expect(text.startsWith('﻿varsayıma dayalı projeksiyon\r\n\r\n')).toBe(true);
    expect(text).toContain('Faiz türü;Bileşik\r\n\r\n');
    expect(text).toContain(
      'Yöntem;İlk taksit (TRY);Son taksit (TRY);Toplam faiz (TRY);Toplam ödeme (TRY)\r\n',
    );
    const lines = text.split('\r\n');
    const header = lines.findIndex((l) => l.startsWith('Yöntem;'));
    expect(lines.slice(header + 1, header + 4)).toEqual([
      'Eşit taksit;845,60;845,60;1347,10;11347,10',
      // 850.005 rounds half-even like the screen: 850,00; 2400.015 → 2400,02
      'Eşit anapara;1000,00;850,00;1300,00;11300,00',
      'Tek ödemeli;200,00;10200,00;2400,02;12400,00',
    ]);
    expect(text).not.toContain('ÖRNEK VERİ');
    expect(text).not.toContain('bu iki satır');
  });

  it('says "Basit" and carries the screen note about the two equal rows for a simple-interest comparison', () => {
    const text = compareCsv(SCHEDULES, 'simple');
    expect(text).toContain('Faiz türü;Basit\r\n');
    expect(text).toContain(
      // the note holds a semicolon, so the cell is quoted
      '"Basit faizde eşit taksit ve eşit anapara aynı planı verir; tablodaki bu iki satır bu yüzden aynıdır."\r\n',
    );
  });

  it('is neutral: no ranking or recommending word, nothing derived (spec 0002)', () => {
    const text = compareCsv(SCHEDULES).toLowerCase();
    for (const word of ['en iyi', 'en ucuz', 'en düşük', 'önerilen', 'tavsiye', 'fark']) {
      expect(text).not.toContain(word);
    }
  });

  it('leaves a missing instalment empty and does not throw', () => {
    const empty = { ...schedule('annuity', '1', '1', '1', '1'), rows: [] } as LoanSchedule;
    const text = compareCsv([empty]);
    expect(text).toContain('Eşit taksit;;;1,00;1,00\r\n');
  });

  it('does not write a figure that would start a formula as one (the cell guard of spec 0050 applies)', () => {
    const text = compareCsv([schedule('annuity', '=1+1', '1', '1', '1')]);
    expect(text).toContain("'=1+1");
  });
});

const PLAN: LoanPrepayment = {
  source: 'Synthetic',
  side: 'lender',
  method: 'equalPrincipal',
  effect: 'shortenTerm',
  monthlyRate: '0.02',
  rows: [
    {
      month: 1,
      installmentTry: '1000',
      interestTry: '120',
      principalTry: '880',
      extraPaymentTry: '0',
      remainingTry: '9120',
    },
    {
      month: 2,
      installmentTry: '1000.005',
      interestTry: '100',
      principalTry: '900',
      extraPaymentTry: '2000.5',
      remainingTry: '5299.5',
    },
  ],
  monthsSaved: 2,
  totals: {
    totalInterestTry: '1000.25',
    totalPaymentTry: '13000',
    originalTotalInterestTry: '1347.1',
    originalTotalPaymentTry: '11347.1',
    interestDifferenceTry: '12345678901234567.89',
  },
};

describe('prepaymentCsv (spec 0074, CB-2, CB-3)', () => {
  it('writes the note, what was asked, the plan with an empty cell in the months without an extra payment, and the four totals', () => {
    const text = prepaymentCsv(PLAN, '2', '2000.5');
    expect(text.startsWith('﻿varsayıma dayalı projeksiyon\r\n\r\n')).toBe(true);
    expect(text).toContain('Yöntem;Eşit anapara\r\n');
    expect(text).toContain('Ek ödemenin etkisi;Süreyi kısalt\r\n');
    expect(text).toContain('Ek ödeme ayı (ay sonu);2\r\n');
    expect(text).toContain('Ek ödeme tutarı (TRY);2000,50\r\n\r\n');
    expect(text).toContain(
      'Ay;Taksit (TRY);Faiz (TRY);Anapara (TRY);Ek ödeme (TRY);Kalan (TRY)\r\n',
    );
    expect(text).toContain('1;1000,00;120,00;880,00;;9120,00\r\n');
    // 1000.005 rounds half-even like the screen: 1000,00
    expect(text).toContain('2;1000,00;100,00;900,00;2000,50;5299,50\r\n');
    expect(text).toContain('Kısalan ay sayısı;2\r\n');
    expect(text).toContain('Toplam faiz farkı (özgün − yeni) (TRY);12345678901234567,89\r\n');
    expect(text).toContain('Yeni toplam faiz (TRY);1000,25\r\n');
    expect(text.endsWith('Yeni toplam ödeme (ek ödeme dahil) (TRY);13000,00\r\n')).toBe(true);
    expect(text).not.toContain('ÖRNEK VERİ');
  });

  it('names the other effect as the screen does', () => {
    const text = prepaymentCsv({ ...PLAN, effect: 'lowerInstallment', monthsSaved: 0 }, '2', '5');
    expect(text).toContain('Ek ödemenin etkisi;Taksiti düşür\r\n');
    expect(text).toContain('Kısalan ay sayısı;0\r\n');
  });
});
