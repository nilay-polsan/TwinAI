import { formatMoney } from './format';
import { normalizeNumber, percentToRatio, ratioToPercent, toFieldText } from './inputs';

describe('formatMoney', () => {
  it.each([
    ['244000000', '244.000.000,00'],
    ['3.6', '3,60'],
    ['3.600000', '3,60'],
    ['0', '0,00'],
    ['1234567.89', '1.234.567,89'],
    ['224.668766', '224,67'],
  ])('formats %s as %s', (input, expected) => {
    expect(formatMoney(input)).toBe(expected);
  });

  it.each([
    ['0.125', '0,12'], // tie → even
    ['0.135', '0,14'], // tie → even
    ['0.1250001', '0,13'], // not a tie → up
    ['0.124999', '0,12'],
  ])('rounds %s half to even → %s', (input, expected) => {
    expect(formatMoney(input)).toBe(expected);
  });

  it('keeps every digit of a value too large for a floating-point number', () => {
    expect(formatMoney('12345678901234567890123.456')).toBe('12.345.678.901.234.567.890.123,46');
  });

  it('shows a negative sign with a real minus and never "-0,00"', () => {
    expect(formatMoney('-1500.5')).toBe('−1.500,50');
    expect(formatMoney('-0.001')).toBe('0,00');
  });

  it('leaves text that is not a decimal number untouched', () => {
    expect(formatMoney('abc')).toBe('abc');
  });
});

describe('form text conversion', () => {
  it.each([
    ['20', '0.20'],
    ['12,5', '0.125'],
    ['12.5', '0.125'],
    ['5', '0.05'],
    ['0', '0.00'],
    ['200', '2.00'],
    ['-50', '-0.50'],
    ['0,01', '0.0001'],
    ['.5', '0.005'], // F1: no leading digit must not slip through unshifted (0.5 % is not 50 %)
    [',5', '0.005'],
    ['-.5', '-0.005'],
    ['5.', '0.05'],
    ['5,', '0.05'],
    ['-5', '-0.05'],
    ['+20', '0.20'], // B-7: a leading plus is the same percent, not a ratio of 20 (= 2000 %)
    ['+,5', '0.005'],
    ['+0.5', '0.005'],
    ['+.5', '0.005'],
    ['+12,5', '0.125'],
    ['+0', '0.00'],
  ])('percent %s → ratio %s', (percent, ratio) => {
    expect(percentToRatio(percent)).toBe(ratio);
  });

  it('trims around a plus-signed percent', () => {
    expect(percentToRatio(' +5 ')).toBe('0.05');
  });

  it('gives a plus-signed percent the same ratio as the unsigned one', () => {
    for (const percent of ['20', '12,5', '5', '0,01', '.5', '200']) {
      expect(percentToRatio('+' + percent)).toBe(percentToRatio(percent));
    }
  });

  it('passes text that is not a number through for the server to reject', () => {
    expect(percentToRatio('+1e5')).toBe('+1e5');
    expect(percentToRatio('+')).toBe('+');
    expect(percentToRatio('+-5')).toBe('+-5');
    expect(percentToRatio('-+5')).toBe('-+5');
    expect(percentToRatio('abc')).toBe('abc');
    expect(percentToRatio('')).toBe('');
    expect(percentToRatio('1e5')).toBe('1e5');
    expect(percentToRatio('.')).toBe('.');
    expect(percentToRatio('-')).toBe('-');
  });

  it.each([
    ['0.2', '20'],
    ['0.20', '20'],
    ['0.125', '12,5'],
    ['-0.5', '-50'],
    ['-0.05', '-5'],
    ['+0.2', '20'], // the API never sends a plus; the conversion stays consistent with percentToRatio
    ['2', '200'],
    ['0', '0'],
    ['0.0001', '0,01'],
  ])('ratio %s → percent %s', (ratio, percent) => {
    expect(ratioToPercent(ratio)).toBe(percent);
  });

  it('is reversible', () => {
    for (const percent of ['20', '12,5', '-50', '200', '0,01', '0']) {
      expect(ratioToPercent(percentToRatio(percent))).toBe(percent);
    }
  });

  it('turns a decimal comma into the invariant dot and back', () => {
    expect(normalizeNumber(' 1234,5 ')).toBe('1234.5');
    expect(toFieldText('1234.5')).toBe('1234,5');
  });

  // Spec 0008 (A-2): the server refuses a plus-signed number, so the page drops a typed leading plus before it sends.
  it('drops a typed leading plus from every number field', () => {
    const cases: [string, string][] = [
      ['+50000', '50000'],
      ['+200', '200'],
      ['+1000', '1000'],
      [' +12,5 ', '12.5'],
      ['+.5', '.5'],
      ['+0', '0'],
    ];
    for (const [typed, sent] of cases) {
      expect(normalizeNumber(typed)).toBe(sent);
    }
    expect(percentToRatio('+20')).toBe('0.20');
  });

  it('leaves a lone, doubled or exponent plus for the server to refuse', () => {
    for (const text of ['+', '+-5', '-+5', '+ 5', '++5']) {
      expect(normalizeNumber(text)).toBe(text);
    }
    expect(normalizeNumber('-5')).toBe('-5');
  });
});
