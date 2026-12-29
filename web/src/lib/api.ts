export interface SimulationInput {
  initialFundTry: string;
  memberCount: string;
  monthlyDuesTry: string;
  duesIncreaseRate: string;
}

/** What the loan schedule endpoint receives (spec 0044): invariant text, the rate as a ratio. */
export interface LoanInput {
  principalTry: string;
  rate: string;
  ratePeriod: 'monthly' | 'annual';
  termMonths: string;
  method: 'annuity' | 'equalPrincipal' | 'bullet';
  side: 'lender' | 'borrower';
  /** Spec 0054: the day the loan starts, "yyyy-MM-dd"; left out when the user gave none (every month then counts 30 days). */
  startDate?: string;
  /** Spec 0058: sent only for simple interest; left out it is the compound plan the server always computed. */
  interestKind?: 'simple';
}

export interface LoanRow {
  month: number;
  installmentTry: string;
  interestTry: string;
  principalTry: string;
  remainingTry: string;
  /** Spec 0054: the due date, present only when the request carried a start date. */
  dueDate?: string;
}

export interface LoanSchedule {
  source: string;
  side: 'lender' | 'borrower';
  method: 'annuity' | 'equalPrincipal' | 'bullet';
  monthlyRate: string;
  rows: LoanRow[];
  totals: { totalInterestTry: string; totalPaymentTry: string };
  /** Spec 0053: what the monthly rate compounds to over a year, a ratio text ("0.2682…"), and the plan in blocks of up to twelve months. */
  effectiveAnnualRate?: string;
  yearly: LoanYear[];
  /** Spec 0058: "simple" only for a simple-interest plan (which has no effective rate); absent for the compound plan. */
  interestKind?: 'simple';
}

/** One block of up to twelve months of a plan (spec 0053); `months` is below 12 only for the last year. */
export interface LoanYear {
  year: number;
  months: number;
  interestTry: string;
  principalTry: string;
  paymentTry: string;
  endingBalanceTry: string;
}

/** What the loan aging endpoint receives (spec 0046): the loan, the month "today" ends, and what has been paid so far. */
export interface LoanAgingInput extends LoanInput {
  /** The month "today" ends (without dates) or, with a start date (spec 0054), `asOfDate`: "yyyy-MM-dd". One of the two. */
  asOfMonth?: string;
  asOfDate?: string;
  paidTry: string;
  /** Spec 0052: both or neither; sent only when a late rate was typed (a ratio, 0.03 = 3 %). */
  lateRate?: string;
  lateRatePeriod?: 'monthly' | 'annual';
}

export type AgingBand = 'current' | 'days1To30' | 'days31To60' | 'days61To90' | 'over90';

export interface LoanAgingBucket {
  band: AgingBand;
  overdueTry: string;
  installmentCount: number;
  /** Present only when a late rate was sent (spec 0052). */
  lateInterestTry?: string;
}

export interface LoanAging {
  source: string;
  side: 'lender' | 'borrower';
  method: 'annuity' | 'equalPrincipal' | 'bullet';
  asOfMonth: number;
  /** Spec 0054: echoed when the aging was asked for with dates. */
  asOfDate?: string;
  buckets: LoanAgingBucket[];
  totals: {
    totalOverdueTry: string;
    notYetDueTry: string;
    remainingPrincipalTry: string;
    /** Present only when a late rate was sent (spec 0052). */
    totalLateInterestTry?: string;
    totalDueWithLateInterestTry?: string;
  };
}

/** One extra payment of the list (spec 0083): the month it is made at the end of and its amount, API text. */
export interface PrepaymentItem {
  month: string;
  amount: string;
}

/**
 * What the loan prepayment endpoint receives (spec 0051): the loan, the month the extra payment is made at the end of, its amount and what it changes.
 * Spec 0083: several extra payments go as a list instead (never together with the single month and amount); one effect holds for all.
 */
export type LoanPrepaymentInput = LoanInput & {
  effect: 'shortenTerm' | 'lowerInstallment';
} & (
    | { extraMonth: string; extraTry: string; prepayments?: undefined }
    | { prepayments: PrepaymentItem[]; extraMonth?: undefined; extraTry?: undefined }
  );

export interface PrepaymentRow {
  month: number;
  installmentTry: string;
  interestTry: string;
  principalTry: string;
  extraPaymentTry: string;
  remainingTry: string;
}

export interface LoanPrepayment {
  source: string;
  side: 'lender' | 'borrower';
  method: 'annuity' | 'equalPrincipal' | 'bullet';
  effect: 'shortenTerm' | 'lowerInstallment';
  monthlyRate: string;
  rows: PrepaymentRow[];
  monthsSaved: number;
  totals: {
    totalInterestTry: string;
    totalPaymentTry: string;
    originalTotalInterestTry: string;
    originalTotalPaymentTry: string;
    interestDifferenceTry: string;
  };
}

export interface Point {
  years: number;
  baseFundSizeTry: string;
  scenarioFundSizeTry: string;
  differenceTry: string;
}

export interface Simulation {
  source: string;
  points: Point[];
}

export interface Scenario {
  id: string;
  name: string;
  createdUtc: string;
  source: string;
  input: {
    initialFundTry: string;
    memberCount: number;
    monthlyDuesTry: string;
    duesIncreaseRate: string;
  };
  points: Point[];
}

export interface DifferencePoint {
  years: number;
  differenceTry: string;
}

/** `differenceToReference` is null for the reference itself. */
export interface ComparedScenario {
  scenario: Scenario;
  differenceToReference: DifferencePoint[] | null;
}

export interface Comparison {
  referenceId: string;
  scenarios: ComparedScenario[];
}

export interface ScenarioSummary {
  id: string;
  name: string;
  createdUtc: string;
}

/** One stored engine figure the assistant's answer rests on (spec 0009); `figure` is base, scenario or difference. */
export interface AssistantReference {
  years: number;
  figure: string;
  valueTry: string;
}

/** The server's answer to a question about a saved scenario; the screen shows it as it is. */
export interface AssistantAnswer {
  text: string;
  references: AssistantReference[];
  source: string;
  provider: string;
  hasData: boolean;
}

/** Server field name → Turkish messages. */
export type FieldErrors = Record<string, string[]>;

export class ApiError extends Error {
  readonly status: number;
  readonly fieldErrors: FieldErrors;

  constructor(status: number, message: string, fieldErrors: FieldErrors = {}) {
    super(message);
    this.status = status;
    this.fieldErrors = fieldErrors;
  }
}

/** The server could not be reached at all. */
export class NetworkError extends Error {}

let onUnauthorized: (() => void) | null = null;

/** The session ended (expired or signed out elsewhere): the app returns to the login screen. */
export function setUnauthorizedHandler(handler: (() => void) | null): void {
  onUnauthorized = handler;
}

interface Problem {
  title?: string;
  errors?: FieldErrors;
}

async function csrfToken(): Promise<string> {
  const response = await fetch('/api/csrf', { credentials: 'same-origin' });
  return ((await response.json()) as { token: string }).token;
}

async function request<T>(method: 'GET' | 'POST', url: string, body?: unknown): Promise<T> {
  let response: Response;
  try {
    const headers: Record<string, string> = {};
    if (method === 'POST') {
      headers['X-CSRF-TOKEN'] = await csrfToken();
      headers['Content-Type'] = 'application/json';
    }
    response = await fetch(url, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      credentials: 'same-origin',
    });
  } catch {
    throw new NetworkError();
  }

  if (response.status === 401 && url !== '/api/auth/login') {
    onUnauthorized?.();
  }
  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as Problem | null;
    throw new ApiError(response.status, problem?.title ?? '', problem?.errors ?? {});
  }
  if (response.status === 204) {
    return undefined as T;
  }
  return (await response.json()) as T;
}

export const api = {
  me: () => request<{ username: string }>('GET', '/api/auth/me'),
  login: (username: string, password: string) =>
    request<{ username: string }>('POST', '/api/auth/login', { username, password }),
  logout: () => request<undefined>('POST', '/api/auth/logout', {}),
  simulate: (input: SimulationInput) => request<Simulation>('POST', '/api/simulate', input),
  loanSchedule: (input: LoanInput) => request<LoanSchedule>('POST', '/api/loan/schedule', input),
  loanAging: (input: LoanAgingInput) => request<LoanAging>('POST', '/api/loan/aging', input),
  loanPrepayment: (input: LoanPrepaymentInput) =>
    request<LoanPrepayment>('POST', '/api/loan/prepayment', input),
  saveScenario: (name: string, input: SimulationInput) =>
    request<Scenario>('POST', '/api/scenarios', { name, input }),
  listScenarios: () => request<ScenarioSummary[]>('GET', '/api/scenarios'),
  openScenario: (id: string) => request<Scenario>('GET', `/api/scenarios/${id}`),
  askAssistant: (id: string, question: string) =>
    request<AssistantAnswer>('POST', `/api/scenarios/${encodeURIComponent(id)}/assistant`, {
      question,
    }),
  compare: (ids: string[], reference?: string) =>
    request<Comparison>(
      'GET',
      `/api/scenarios/compare?ids=${ids.map(encodeURIComponent).join(',')}` +
        (reference ? `&reference=${encodeURIComponent(reference)}` : ''),
    ),
};
