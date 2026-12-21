import { toCsv } from './csv';

const BOM = '﻿';

describe('toCsv (spec 0050, CB-3, CB-5)', () => {
  it('starts with a UTF-8 byte order mark and ends every row with CRLF', () => {
    expect(toCsv([['a', 'b'], ['c']])).toBe(`${BOM}a;b\r\nc\r\n`);
  });

  it('uses ";" between cells', () => {
    expect(toCsv([['1', '2', '3']])).toBe(`${BOM}1;2;3\r\n`);
  });

  it('keeps Turkish letters as they are', () => {
    expect(toCsv([['Ay', 'Taksit (TRY)', 'Kalan borç', 'ÖRNEK VERİ', 'ığüşöç']])).toBe(
      `${BOM}Ay;Taksit (TRY);Kalan borç;ÖRNEK VERİ;ığüşöç\r\n`,
    );
  });

  describe('a decimal figure (the server writes it with a point) gets a comma, by text', () => {
    it.each([
      ['1234.50', '1234,50'],
      ['0.0025', '0,0025'],
      ['845.5959', '845,5959'],
      ['12345678901234567.89', '12345678901234567,89'],
      ['0.000001', '0,000001'],
      ['10', '10'],
      ['0', '0'],
      ['-5.25', '-5,25'],
      ['-7', '-7'],
    ])('%s → %s', (input, expected) => {
      expect(toCsv([[input]])).toBe(`${BOM}${expected}\r\n`);
    });
  });

  describe('a text that starts like a formula is neutralised with a leading apostrophe', () => {
    it.each([
      ['=SUM(A1:A9)', "'=SUM(A1:A9)"],
      ['+90 555', "'+90 555"],
      ['-abc', "'-abc"],
      ['@cell', "'@cell"],
      ['\tTab', "'\tTab"],
      ['-', "'-"],
      ['=', "'="],
    ])('%s', (input, expected) => {
      expect(toCsv([[input]])).toBe(`${BOM}${expected}\r\n`);
    });

    it('does not touch a negative number, nor a text that only contains the signs', () => {
      expect(toCsv([['-12.5', 'a=b', 'a+b', 'a-b', 'a@b']])).toBe(
        `${BOM}-12,5;a=b;a+b;a-b;a@b\r\n`,
      );
    });
  });

  describe('quoting', () => {
    it.each([
      ['a;b', '"a;b"'],
      ['say "hi"', '"say ""hi"""'],
      ['line\nbreak', '"line\nbreak"'],
      ['line\r\nbreak', '"line\r\nbreak"'],
      ['plain, comma', 'plain, comma'],
    ])('%j', (input, expected) => {
      expect(toCsv([[input]])).toBe(`${BOM}${expected}\r\n`);
    });

    it('quotes after the formula guard, so the apostrophe sits inside the quotes', () => {
      expect(toCsv([['=a;b']])).toBe(`${BOM}"'=a;b"\r\n`);
    });
  });

  it('writes an empty cell and an empty row', () => {
    expect(toCsv([['a', '', 'c'], [], ['d']])).toBe(`${BOM}a;;c\r\n\r\nd\r\n`);
  });

  it('writes only the byte order mark for no rows', () => {
    expect(toCsv([])).toBe(BOM);
  });

  it('does not treat a figure with a thousands point or a comma as a number to convert', () => {
    // Only the server's plain form (digits, one point) is converted; anything else is text and stays as written.
    expect(toCsv([['1.234,50', '1,5', '1.2.3', '.5', '5.', '1e5']])).toBe(
      `${BOM}1.234,50;1,5;1.2.3;.5;5.;1e5\r\n`,
    );
  });
});
