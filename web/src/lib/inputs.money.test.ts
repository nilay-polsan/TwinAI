import { describe, expect, it } from 'vitest';
import { moneyReading, normalizeMoney } from './inputs';

// Spec 0048: a Turkish "10.000" means ten thousand; text handling only, the server still judges every number.
describe('normalizeMoney', () => {
  const cases: [string, string][] = [
    // thousands dots (one group)
    ['10.000', '10000'],
    ['250.000', '250000'],
    ['1.500', '1500'], // the documented ambiguity (CB-4): read as a thousand five hundred
    ['999.999', '999999'],
    // thousands dots (several groups)
    ['1.000.000', '1000000'],
    ['1.234.567,89', '1234567.89'],
    ['12.345.678', '12345678'],
    // thousands dots with a decimal comma
    ['10.000,50', '10000.50'],
    ['1.000,5', '1000.5'],
    // a decimal point stays a decimal point
    ['1.5', '1.5'],
    ['12.50', '12.50'],
    ['1.2345', '1.2345'],
    ['0.125', '0.125'], // starts with 0: money with three decimals stays a decimal
    ['0,125', '0.125'],
    ['100.5', '100.5'],
    ['1.0000', '1.0000'], // four digits after the dot is not a thousands group
    ['.5', '.5'],
    // plain numbers and commas
    ['10000', '10000'],
    ['10000,5', '10000.5'],
    ['200', '200'],
    ['0', '0'],
    // whitespace and a typed plus (spec 0008) behave as in normalizeNumber
    [' 10.000 ', '10000'],
    ['+10.000', '10000'],
    ['+50000', '50000'],
    ['-10.000', '-10000'],
    // not shaped like a number: left for the server to refuse
    ['', ''],
    ['abc', 'abc'],
    ['+', '+'],
    ['1.00.000', '1.00.000'],
    ['01.000', '01.000'],
    ['1.000.00', '1.000.00'],
  ];

  it.each(cases)('reads %j as %j', (typed, sent) => {
    expect(normalizeMoney(typed)).toBe(sent);
  });
});

describe('moneyReading', () => {
  it('shows what the app read, grouped with a decimal comma', () => {
    expect(moneyReading('10.000')).toBe('Okunan değer: 10.000,00 TRY');
    expect(moneyReading('1234,5')).toBe('Okunan değer: 1.234,50 TRY');
    expect(moneyReading('100000000')).toBe('Okunan değer: 100.000.000,00 TRY');
  });

  it('keeps every typed decimal instead of rounding to cents', () => {
    expect(moneyReading('123,456789')).toBe('Okunan değer: 123,456789 TRY');
  });

  it('shows nothing for an empty, unreadable or signed text', () => {
    for (const text of ['', '   ', 'abc', '-5', '+', '1e5', '1.00.000']) {
      expect(moneyReading(text)).toBe('');
    }
  });
});
