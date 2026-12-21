import { formatExact } from './format';
import { tr } from './tr';
// Optional sign (a plus means the same number), then digits with an optional point; ".5" and "5." count, a lone "." or "-" does not.
const DECIMAL_TEXT = /^([-+]?)(?=\.?\d)(\d*)(?:\.(\d*))?$/;

/** The user types "12,5" or "12.5"; the API wants invariant text with a dot. Anything else is left for the server to judge. */
export function normalizeNumber(text: string): string {
  // The server takes no sign on a positive number (spec 0008), so a typed "+12" goes out as "12"; "+-5" and a lone "+" stay for the server to refuse.
  return tidy(text).replace(/^\+(?=[\d.])/, '');
}

function tidy(text: string): string {
  return text.trim().replace(',', '.');
}

// A Turkish money amount with thousands dots: "10.000", "1.000.000", "10.000,50". The first group has no leading zero, so "0.125" stays a decimal.
const THOUSANDS_TEXT = /^([-+]?)([1-9]\d{0,2}(?:\.\d{3})+)(,\d+)?$/;

/**
 * Money field text → API text (spec 0048). Like normalizeNumber, plus: a thousands-dotted amount ("10.000" = ten thousand)
 * loses its dots. Text handling only; a one-group "1.500" is read as 1500 (the page says so). Anything else is left for the server.
 */
export function normalizeMoney(text: string): string {
  const match = THOUSANDS_TEXT.exec(text.trim());
  if (!match) {
    return normalizeNumber(text);
  }
  const whole = (match[2] ?? '').replaceAll('.', '');
  return normalizeNumber(`${match[1] ?? ''}${whole}${match[3] ?? ''}`);
}

/** "Okunan değer: 10.000,00 TRY" for a money field's text, or '' when the text is not a readable non-negative amount. */
export function moneyReading(text: string): string {
  const read = normalizeMoney(text);
  if (!/^\d*\.?\d+$|^\d+\.$/.test(read) || read === '.') {
    return '';
  }
  return `${tr.money.read} ${formatExact(read)} TRY`;
}

/** "20" or "12,5" percent → "0.20" / "0.125" ratio, by moving the decimal point in the text (no arithmetic). */
export function percentToRatio(text: string): string {
  const match = DECIMAL_TEXT.exec(tidy(text));
  if (!match) {
    return tidy(text);
  }
  const sign = match[1] === '-' ? '-' : '';
  const intPart = match[2] === '' || match[2] === undefined ? '0' : match[2];
  const digits = intPart + (match[3] ?? '');
  const point = intPart.length - 2;
  const shifted =
    point <= 0
      ? `0.${'0'.repeat(-point)}${digits}`
      : `${digits.slice(0, point)}.${digits.slice(point)}`;
  return sign + shifted;
}

/** "0.2" ratio → "20" percent for a form field (comma as the decimal separator, no trailing zeros). */
export function ratioToPercent(ratio: string): string {
  const match = DECIMAL_TEXT.exec(ratio);
  if (!match) {
    return ratio;
  }
  const sign = match[1] === '-' ? '-' : '';
  const frac = (match[3] ?? '').padEnd(2, '0');
  const whole = ((match[2] ?? '0') + frac.slice(0, 2)).replace(/^0+(?=\d)/, '');
  const decimals = frac.slice(2).replace(/0+$/, '');
  return sign + whole + (decimals ? `,${decimals}` : '');
}

/** An API number as form text: decimal comma. */
export function toFieldText(value: string): string {
  return value.replace('.', ',');
}
