// Spec 0063: the Borçlanma form is remembered for the length of the tab and nothing else.
// Only the typed text of the form fields is kept (never an answer from the server); it lives in sessionStorage, so it goes
// when the tab closes, and it is cleared on sign-out. Storage that is missing or refuses (private mode, quota) is not an error.

export const LOAN_FORM_KEY = 'twin.loan.form.v1';
const VERSION = 1;

export interface LoanFormValues {
  principal: string;
  rate: string;
  period: 'monthly' | 'annual';
  term: string;
  method: 'annuity' | 'equalPrincipal' | 'bullet';
  interestKind: 'compound' | 'simple';
  startDate: string;
}

const PERIODS: readonly string[] = ['monthly', 'annual'];
const METHODS: readonly string[] = ['annuity', 'equalPrincipal', 'bullet'];
const KINDS: readonly string[] = ['compound', 'simple'];

function isText(value: unknown): value is string {
  return typeof value === 'string';
}

/** Only a complete, well-typed form comes back, and only the known fields (nothing else is passed on). */
function parse(raw: string): LoanFormValues | null {
  let data: unknown;
  try {
    data = JSON.parse(raw);
  } catch {
    return null;
  }
  if (typeof data !== 'object' || data === null) return null;
  const { v, form } = data as { v?: unknown; form?: unknown };
  if (v !== VERSION || typeof form !== 'object' || form === null) return null;
  const f = form as Record<string, unknown>;
  const { principal, rate, period, term, method, interestKind, startDate } = f;
  if (
    !isText(principal) ||
    !isText(rate) ||
    !isText(term) ||
    !isText(startDate) ||
    !isText(period) ||
    !PERIODS.includes(period) ||
    !isText(method) ||
    !METHODS.includes(method) ||
    !isText(interestKind) ||
    !KINDS.includes(interestKind)
  ) {
    return null;
  }
  return {
    principal,
    rate,
    period: period as LoanFormValues['period'],
    term,
    method: method as LoanFormValues['method'],
    interestKind: interestKind as LoanFormValues['interestKind'],
    startDate,
  };
}

export function loadLoanForm(): LoanFormValues | null {
  try {
    const raw = sessionStorage.getItem(LOAN_FORM_KEY);
    return raw === null ? null : parse(raw);
  } catch {
    return null;
  }
}

export function saveLoanForm(form: LoanFormValues): void {
  try {
    sessionStorage.setItem(LOAN_FORM_KEY, JSON.stringify({ v: VERSION, form }));
  } catch {
    // Storage unavailable or full: the form simply is not remembered.
  }
}

export function clearLoanForm(): void {
  try {
    sessionStorage.removeItem(LOAN_FORM_KEY);
  } catch {
    // Nothing to clear when the storage is not there.
  }
}
