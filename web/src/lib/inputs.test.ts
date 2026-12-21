import { percentToRatio } from './inputs';

// Spec 0045: the interest rate is typed as a percentage and goes out as a ratio; the move is made on the text, never with a number.
describe('percentToRatio', () => {
  it.each([
    ['2,5', '0.025'],
    ['2.5', '0.025'],
    ['20', '0.20'],
    ['0,5', '0.005'],
    ['100', '1.00'],
    ['12,345', '0.12345'],
    ['0', '0.00'],
    ['0,05', '0.0005'],
  ])('moves the point of %s to %s', (typed, ratio) => {
    expect(percentToRatio(typed)).toBe(ratio);
  });

  it('leaves what is not a number for the server to refuse', () => {
    expect(percentToRatio('abc')).toBe('abc');
  });
});
