import { formatRatioAsPercent } from './format';

// Spec 0053, CB-4: the server's ratio text shown as a percentage by moving the decimal point in the TEXT (no arithmetic), rounded half to even like money.
describe('formatRatioAsPercent', () => {
  it.each([
    ['0.268241794562545318301696', '%26,82'],
    ['0.126825030131969720661201', '%12,68'],
    ['0.0137', '%1,37'],
    ['0.005', '%0,50'],
    ['0.5', '%50,00'],
    ['0', '%0,00'],
    ['1', '%100,00'],
    ['4095', '%409.500,00'],
    ['0.0001', '%0,01'],
    ['0.00001', '%0,00'],
    ['12.5', '%1.250,00'],
  ])('shows %s as %s', (ratio, shown) => {
    expect(formatRatioAsPercent(ratio)).toBe(shown);
  });

  it('rounds an exact tie to the even cent, as money does', () => {
    expect(formatRatioAsPercent('0.12345')).toBe('%12,34');
    expect(formatRatioAsPercent('0.12355')).toBe('%12,36');
  });

  it('keeps a text that is not a number as it came', () => {
    expect(formatRatioAsPercent('abc')).toBe('abc');
    expect(formatRatioAsPercent('')).toBe('');
  });

  it('never passes the value through a floating-point number', () => {
    // 17 significant digits are the most a double keeps; this ratio carries 24 and its rounded percentage depends on the digits beyond that.
    expect(formatRatioAsPercent('0.1234999999999999999999999')).toBe('%12,35');
    expect(formatRatioAsPercent('0.1234500000000000000000001')).toBe('%12,35');
  });
});
