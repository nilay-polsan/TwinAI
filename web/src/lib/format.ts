const DECIMAL_TEXT = /^(-?)(\d+)(?:\.(\d+))?$/;

/**
 * Display-only formatting of a decimal string from the API as "1.234,50" (tr-TR, 2 decimals, half-to-even).
 * The server computes every figure; this only groups digits and rounds for the eye, on the text itself so
 * large values never pass through a floating-point number.
 */
export function formatMoney(text: string): string {
  const match = DECIMAL_TEXT.exec(text.trim());
  if (!match) {
    return text;
  }
  const sign = match[1] ?? '';
  const intPart = match[2] ?? '0';
  const frac = match[3] ?? '';

  const kept = frac.slice(0, 2).padEnd(2, '0');
  const rest = frac.slice(2);
  let cents = BigInt(intPart + kept);
  if (roundsUp(rest, kept)) {
    cents += 1n;
  }

  const digits = cents.toString().padStart(3, '0');
  const whole = digits.slice(0, -2).replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  const result = `${whole},${digits.slice(-2)}`;
  return cents === 0n ? result : `${sign === '-' ? '−' : ''}${result}`;
}

function roundsUp(rest: string, kept: string): boolean {
  if (rest === '') {
    return false;
  }
  const first = rest.charAt(0);
  if (first !== '5') {
    return first > '5';
  }
  if (/[1-9]/.test(rest.slice(1))) {
    return true;
  }
  return Number(kept.slice(-1)) % 2 === 1; // exact tie: round to even
}

/** A server date "yyyy-MM-dd" as "31.01.2026" (spec 0054): the digits are rearranged as text, no date object; anything else is returned as it came. */
export function formatDate(text: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(text);
  return match ? `${match[3] ?? ''}.${match[2] ?? ''}.${match[1] ?? ''}` : text;
}

/** A non-negative decimal text as "1.234,50": digits grouped, every typed decimal kept (at least two), nothing rounded. */
export function formatExact(text: string): string {
  const [intPart = '', frac = ''] = text.split('.');
  const whole = (intPart === '' ? '0' : intPart)
    .replace(/^0+(?=\d)/, '')
    .replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  return `${whole},${frac.padEnd(2, '0')}`;
}
