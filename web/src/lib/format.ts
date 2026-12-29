const DECIMAL_TEXT = /^(-?)(\d+)(?:\.(\d+))?$/;

/**
 * Display-only formatting of a decimal string from the API as "1.234,50" (tr-TR, 2 decimals, half-to-even).
 * The server computes every figure; this only groups digits and rounds for the eye, on the text itself so
 * large values never pass through a floating-point number.
 */
export function formatMoney(text: string): string {
  const rounded = roundToCents(text);
  if (rounded === null) {
    return text;
  }
  const digits = rounded.cents.toString().padStart(3, '0');
  const whole = digits.slice(0, -2).replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  const result = `${whole},${digits.slice(-2)}`;
  return rounded.cents === 0n ? result : `${rounded.negative ? '−' : ''}${result}`;
}

/**
 * Spec 0066: the same two-decimal rounding as `formatMoney` (half to even, on the text, no floating point) but written as plain text for a
 * file: "974.8712698833794019153070517" -> "974.87", an ASCII minus (none on a zero result), no thousands dots. A text that is not a decimal
 * figure is returned as it came. The CSV writer turns the point into a decimal comma.
 */
export function roundMoneyText(text: string): string {
  const rounded = roundToCents(text);
  if (rounded === null) {
    return text;
  }
  const digits = rounded.cents.toString().padStart(3, '0');
  const result = `${digits.slice(0, -2)}.${digits.slice(-2)}`;
  return rounded.cents === 0n || !rounded.negative ? result : `-${result}`;
}

/** The figure in whole cents (a BigInt) rounded half to even, and its sign; null when the text is not a plain decimal. */
function roundToCents(text: string): { negative: boolean; cents: bigint } | null {
  const match = DECIMAL_TEXT.exec(text.trim());
  if (!match) {
    return null;
  }
  const intPart = match[2] ?? '0';
  const frac = match[3] ?? '';

  const kept = frac.slice(0, 2).padEnd(2, '0');
  const rest = frac.slice(2);
  let cents = BigInt(intPart + kept);
  if (roundsUp(rest, kept)) {
    cents += 1n;
  }
  return { negative: (match[1] ?? '') === '-', cents };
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

/** A ratio text ("0.2682…") with its decimal point moved two places to the right in the TEXT ("26.82…"); null when it is not a plain decimal. */
function shiftRatioToPercentText(ratio: string): string | null {
  const match = DECIMAL_TEXT.exec(ratio.trim());
  if (!match) {
    return null;
  }
  const sign = match[1] ?? '';
  const intPart = match[2] ?? '0';
  const digits = intPart + (match[3] ?? '');
  const point = intPart.length + 2;
  const padded = digits.padEnd(point, '0');
  const rest = padded.slice(point);
  return `${sign}${padded.slice(0, point)}${rest === '' ? '' : `.${rest}`}`;
}

/**
 * Spec 0053: a ratio text from the API ("0.2682…") as a percentage ("%26,82"), by moving the decimal point two places in the TEXT and
 * rounding it like money (two decimals, half to even): the ratio never passes through a floating-point number and nothing is computed.
 */
export function formatRatioAsPercent(ratio: string): string {
  const shifted = shiftRatioToPercentText(ratio);
  return shifted === null ? ratio : `%${formatMoney(shifted)}`;
}

/**
 * Spec 0081: a ratio text as the percentage it was typed as ("0.12345" -> "%12,345"): the decimal point is moved two places in the TEXT and the
 * digits are grouped with every decimal kept (at least two), nothing is rounded and nothing passes through a floating-point number. The print
 * summary uses it because it says what the calculation was given; the screen keeps `formatRatioAsPercent` (two decimals, half to even).
 */
export function formatRatioAsTypedPercent(ratio: string): string {
  const shifted = shiftRatioToPercentText(ratio);
  if (shifted === null) {
    return ratio;
  }
  return shifted.startsWith('-')
    ? `%-${formatExact(shifted.slice(1))}`
    : `%${formatExact(shifted)}`;
}

/**
 * Spec 0077: the same percentage as `formatRatioAsPercent` (decimal point moved in the text, two decimals, half to even) written as plain text
 * for a file, without the percent sign: "0.2682417945…" -> "26.82". A text that is not a decimal figure is returned as it came. The CSV
 * writer turns the point into a decimal comma.
 */
export function roundRatioAsPercentText(ratio: string): string {
  const shifted = shiftRatioToPercentText(ratio);
  return shifted === null ? ratio : roundMoneyText(shifted);
}
