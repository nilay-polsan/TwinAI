import { formatRatioAsPercent, formatRatioAsTypedPercent } from './format';

// Spec 0081: the print summary says what was typed, so a ratio becomes a percentage with every typed decimal kept (at least two), nothing rounded.
describe('formatRatioAsTypedPercent', () => {
  it.each([
    ['0.12345', '%12,345'],
    ['0.1875', '%18,75'],
    ['0.3', '%30,00'],
    ['0.02', '%2,00'],
    ['0.125', '%12,50'],
    ['0.123456789', '%12,3456789'],
    ['0', '%0,00'],
    ['1', '%100,00'],
    ['4095', '%409.500,00'],
    ['0.0005', '%0,05'],
    ['0.000123', '%0,0123'],
  ])('writes %s as %s', (ratio, shown) => {
    expect(formatRatioAsTypedPercent(ratio)).toBe(shown);
  });

  it('keeps the decimals the user typed in a long tail and never rounds them', () => {
    expect(formatRatioAsTypedPercent('0.1234999999999999999999999')).toBe(
      '%12,34999999999999999999999',
    );
    expect(formatRatioAsTypedPercent('0.1234500000000000000000001')).toBe(
      '%12,34500000000000000000001',
    );
  });

  it('returns a text that is not a plain decimal as it came', () => {
    expect(formatRatioAsTypedPercent('abc')).toBe('abc');
    expect(formatRatioAsTypedPercent('')).toBe('');
    expect(formatRatioAsTypedPercent('1e-3')).toBe('1e-3');
  });

  it('agrees with the screen figure whenever the ratio has at most two decimals as a percentage', () => {
    for (const ratio of ['0.02', '0.1875', '0.3', '0.125', '0.2682']) {
      expect(formatRatioAsTypedPercent(ratio)).toBe(formatRatioAsPercent(ratio));
    }
  });

  it('writes a negative ratio with its sign in front, no leading zeros', () => {
    expect(formatRatioAsTypedPercent('-0.12345')).toBe('%-12,345');
  });
});
