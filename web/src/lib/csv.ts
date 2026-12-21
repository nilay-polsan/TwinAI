/** Excel reads a UTF-8 file as Turkish text only when it starts with this mark (built from its code so the source holds no invisible character). */
const BYTE_ORDER_MARK = String.fromCharCode(0xfeff);

/** What the server writes for a decimal figure: digits with at most one point, an optional minus (never a thousands separator or an exponent). */
const PLAIN_FIGURE = /^-?\d+(?:\.\d+)?$/;

/** A cell Excel would read as a formula. A figure with a minus is not text, so it is judged before this. */
const FORMULA_START = /^[=+\-@\t\r]/;

function cell(text: string): string {
  let value = text;
  if (PLAIN_FIGURE.test(value)) {
    // Excel in Turkish settings reads "1234,50": the point becomes a comma in the text, nothing is computed.
    value = value.replace('.', ',');
  } else if (FORMULA_START.test(value)) {
    value = `'${value}`;
  }
  return /[;"\r\n]/.test(value) ? `"${value.replaceAll('"', '""')}"` : value;
}

/**
 * Spec 0050: rows of text → the CSV Excel opens in Turkish settings: ";" between cells, CRLF after each row, a UTF-8 byte order mark first.
 * A server figure ("1234.50") gets a decimal comma by text; a text that would start a formula gets a leading apostrophe; a cell that holds
 * ";", a quote or a line break is quoted.
 */
export function toCsv(rows: readonly (readonly string[])[]): string {
  return `${BYTE_ORDER_MARK}${rows.map((row) => `${row.map(cell).join(';')}\r\n`).join('')}`;
}
