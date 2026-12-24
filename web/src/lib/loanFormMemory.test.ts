import { clearLoanForm, loadLoanForm, saveLoanForm, LOAN_FORM_KEY } from './loanFormMemory';

// Spec 0063: the loan form is remembered for the length of the tab (sessionStorage), never anything else.
const SAMPLE = {
  principal: '25000',
  rate: '3',
  period: 'annual',
  term: '24',
  method: 'bullet',
  interestKind: 'simple',
  startDate: '2026-01-31',
} as const;

describe('loanFormMemory (spec 0063)', () => {
  // CB-2
  it('gives back exactly what was saved', () => {
    saveLoanForm({ ...SAMPLE });

    expect(loadLoanForm()).toEqual(SAMPLE);
  });

  it('keeps the raw typed text, even text that is not a number yet', () => {
    saveLoanForm({ ...SAMPLE, principal: '10.0', rate: '', term: 'abc' });

    expect(loadLoanForm()).toEqual({ ...SAMPLE, principal: '10.0', rate: '', term: 'abc' });
  });

  it('has nothing to give when nothing was saved', () => {
    expect(loadLoanForm()).toBeNull();
  });

  // CB-3
  it.each([
    ['not JSON', '{oops'],
    ['an array', '[1,2]'],
    ['null', 'null'],
    ['a string', '"x"'],
    ['another version', JSON.stringify({ v: 2, form: SAMPLE })],
    ['no version', JSON.stringify({ form: SAMPLE })],
    ['no form', JSON.stringify({ v: 1 })],
    ['a missing field', JSON.stringify({ v: 1, form: { ...SAMPLE, term: undefined } })],
    ['a number where text is expected', JSON.stringify({ v: 1, form: { ...SAMPLE, rate: 3 } })],
    ['an unknown period', JSON.stringify({ v: 1, form: { ...SAMPLE, period: 'weekly' } })],
    ['an unknown method', JSON.stringify({ v: 1, form: { ...SAMPLE, method: 'balloon' } })],
    ['an unknown interest kind', JSON.stringify({ v: 1, form: { ...SAMPLE, interestKind: 'x' } })],
  ])('ignores stored data that is %s', (_name, raw) => {
    sessionStorage.setItem(LOAN_FORM_KEY, raw);

    expect(loadLoanForm()).toBeNull();
  });

  it('ignores extra fields instead of passing them on', () => {
    sessionStorage.setItem(
      LOAN_FORM_KEY,
      JSON.stringify({ v: 1, form: { ...SAMPLE, extra: 'x' }, other: 1 }),
    );

    expect(loadLoanForm()).toEqual(SAMPLE);
  });

  it('forgets on clear', () => {
    saveLoanForm({ ...SAMPLE });

    clearLoanForm();

    expect(loadLoanForm()).toBeNull();
    expect(sessionStorage.getItem(LOAN_FORM_KEY)).toBeNull();
  });

  // CB-3: storage that is not available must never break the screen
  it('does not throw when the storage refuses to read, write or remove', () => {
    const boom = () => {
      throw new DOMException('denied', 'SecurityError');
    };
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(boom);
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(boom);
    vi.spyOn(Storage.prototype, 'removeItem').mockImplementation(boom);

    expect(() => {
      saveLoanForm({ ...SAMPLE });
    }).not.toThrow();
    expect(loadLoanForm()).toBeNull();
    expect(() => {
      clearLoanForm();
    }).not.toThrow();

    vi.restoreAllMocks();
  });
});
