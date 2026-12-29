import type { LoanPrepayment } from './api';
import { prepaymentCsv } from './loanCsv';
import { prepaymentSummaryRows } from './printSummary';

// Spec 0083, CB-6: the file and the print summary write the month and the amount of every extra payment, the effect once; one payment is as it always was.
const LOAN = {
  principalTry: '12000',
  rate: '0.01',
  ratePeriod: 'monthly',
  termMonths: '12',
  method: 'equalPrincipal',
  side: 'lender',
} as const;

const PLAN: LoanPrepayment = {
  source: 'Synthetic',
  side: 'lender',
  method: 'equalPrincipal',
  effect: 'shortenTerm',
  monthlyRate: '0.01',
  rows: [
    {
      month: 1,
      installmentTry: '1120',
      interestTry: '120',
      principalTry: '1000',
      extraPaymentTry: '3000',
      remainingTry: '8000',
    },
  ],
  monthsSaved: 5,
  totals: {
    totalInterestTry: '540',
    totalPaymentTry: '12540',
    originalTotalInterestTry: '780',
    originalTotalPaymentTry: '12780',
    interestDifferenceTry: '240',
  },
};

describe('prepaymentCsv with several payments', () => {
  it('is the same text for one payment whether or not the list is empty', () => {
    expect(prepaymentCsv(PLAN, '4', '3000', [])).toBe(prepaymentCsv(PLAN, '4', '3000'));
  });

  it('adds a numbered month and amount line pair for each later payment, after the first and before the table', () => {
    const lines = prepaymentCsv(PLAN, '4', '3000', [
      { month: '7', amount: '2000' },
      { month: '9', amount: '1000.5' },
    ]).split(/\r?\n/);

    const first = lines.findIndex((l) => l.startsWith('Ek ödeme tutarı (TRY);'));
    expect(lines.slice(first - 1, first + 5)).toEqual([
      'Ek ödeme ayı (ay sonu);4',
      'Ek ödeme tutarı (TRY);3000,00',
      '2. ek ödeme ayı (ay sonu);7',
      '2. ek ödeme tutarı (TRY);2000,00',
      '3. ek ödeme ayı (ay sonu);9',
      '3. ek ödeme tutarı (TRY);1000,50',
    ]);
    expect(lines[first + 5]).toBe('');
  });
});

describe('prepaymentSummaryRows with several payments', () => {
  it('lists the single month and amount as before', () => {
    expect(
      prepaymentSummaryRows({ ...LOAN, extraMonth: '4', extraTry: '3000', effect: 'shortenTerm' }),
    ).toEqual([
      ['Ek ödeme ayı (ay sonu)', '4'],
      ['Ek ödeme tutarı (TRY)', '3.000,00'],
      ['Ek ödemenin etkisi', 'Süreyi kısalt'],
    ]);
  });

  it('lists every payment in order and the effect once', () => {
    expect(
      prepaymentSummaryRows({
        ...LOAN,
        prepayments: [
          { month: '4', amount: '3000' },
          { month: '7', amount: '2000.25' },
        ],
        effect: 'lowerInstallment',
      }),
    ).toEqual([
      ['Ek ödeme ayı (ay sonu)', '4'],
      ['Ek ödeme tutarı (TRY)', '3.000,00'],
      ['2. ek ödeme ayı (ay sonu)', '7'],
      ['2. ek ödeme tutarı (TRY)', '2.000,25'],
      ['Ek ödemenin etkisi', 'Taksiti düşür'],
    ]);
  });
});
