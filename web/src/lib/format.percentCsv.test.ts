import { formatRatioAsPercent, roundRatioAsPercentText } from './format';
import { yearlyCsv } from './loanCsv';

// Spec 0077, CB-1: the effective yearly rate in the yearly CSV is the percentage of the screen (spec 0053, CB-4) written for a file: the decimal
// point moved in the TEXT, two decimals, half to even, no percent sign, no thousands dots, the CSV writer's decimal comma.
describe('roundRatioAsPercentText', () => {
  it.each([
    ['0.268241794562545318301696', '26.82'],
    ['0.3448888242462984371781349182', '34.49'],
    ['0.126825030131969720661201', '12.68'],
    ['0.0137', '1.37'],
    ['0.005', '0.50'],
    ['0.5', '50.00'],
    ['0', '0.00'],
    ['1', '100.00'],
    ['4095', '409500.00'],
    ['0.0001', '0.01'],
    ['0.00001', '0.00'],
  ])('writes %s as %s', (ratio, written) => {
    expect(roundRatioAsPercentText(ratio)).toBe(written);
  });

  it('rounds an exact tie to the even cent, as the screen does', () => {
    expect(roundRatioAsPercentText('0.12345')).toBe('12.34');
    expect(roundRatioAsPercentText('0.12355')).toBe('12.36');
  });

  it('keeps a text that is not a number as it came', () => {
    expect(roundRatioAsPercentText('abc')).toBe('abc');
    expect(roundRatioAsPercentText('')).toBe('');
  });

  it('never passes the value through a floating-point number', () => {
    expect(roundRatioAsPercentText('0.1234999999999999999999999')).toBe('12.35');
    expect(roundRatioAsPercentText('0.1234500000000000000000001')).toBe('12.35');
  });

  it('is the screen percentage without its percent sign (same digits, point for comma)', () => {
    for (const ratio of [
      '0.268241794562545318301696',
      '0.3448888242462984371781349182',
      '0.005',
      '0.12345',
    ]) {
      expect(`%${roundRatioAsPercentText(ratio).replace('.', ',')}`).toBe(
        formatRatioAsPercent(ratio),
      );
    }
  });
});

describe('yearlyCsv effective rate line (spec 0077)', () => {
  const years = [
    {
      year: 1,
      months: 12,
      interestTry: '1',
      principalTry: '2',
      paymentTry: '3',
      endingBalanceTry: '4',
    },
  ];

  it('writes the 28-digit ratio the live check found as a percentage of two decimals', () => {
    const text = yearlyCsv(years, '0.3448888242462984371781349182');
    expect(text).toContain('Efektif yıllık faiz (%);34,49\r\n');
    expect(text).not.toContain('0,3448');
    expect(text).not.toContain('Efektif yıllık faiz (oran)');
  });

  it('keeps the simple-interest file free of the line', () => {
    expect(yearlyCsv(years, undefined, 'simple')).not.toContain('Efektif');
  });
});
