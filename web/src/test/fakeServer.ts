import { vi } from 'vitest';
import type { AssistantAnswer, Point, Scenario } from '../lib/api';

/** Reference case of spec 0001 as the server returns it (hand-calculated there). The UI never computes these. */
export const REFERENCE_POINTS: Point[] = [
  {
    years: 1,
    baseFundSizeTry: '220000000',
    scenarioFundSizeTry: '244000000',
    differenceTry: '24000000',
  },
  {
    years: 3,
    baseFundSizeTry: '460000000',
    scenarioFundSizeTry: '532000000',
    differenceTry: '72000000',
  },
  {
    years: 5,
    baseFundSizeTry: '700000000',
    scenarioFundSizeTry: '820000000',
    differenceTry: '120000000',
  },
];

/** What the server answers a valid question with (spec 0009): the stored figure of year 3, from the fake provider. */
export const ASSISTANT_ANSWER: AssistantAnswer = {
  text: 'Üçüncü yıl sonunda aidat artışlı fon büyüklüğü 532.000.000,00 TRY.',
  references: [{ years: 3, figure: 'scenario', valueTry: '532000000' }],
  source: 'Synthetic',
  provider: 'fake',
  hasData: true,
};

export interface FakeServer {
  signedIn: boolean;
  offline: boolean;
  /** When set, simulate waits for it (to observe the "calculating" state). */
  gate: Promise<void> | null;
  /** When set, the next simulate call answers 401 (session expired). */
  expireSession: boolean;
  /** When set, listing saved scenarios answers 500. */
  failList: boolean;
  /** When set, comparing waits for it (to observe the loading state). */
  compareGate: Promise<void> | null;
  /** When set, the next compare call fails as if the server were unreachable. */
  failCompareOnce: boolean;
  /** When set, every cross-scenario difference the fake server returns is this text (the UI must show it unchanged). */
  differenceOverride: string | null;
  /** When set, the assistant waits for it (to observe the "asking" state and a late reply). */
  assistantGate: Promise<void> | null;
  /** When set, the assistant answers this status with a body full of internal detail the UI must never show. */
  assistantStatus: number | null;
  /** When set, the assistant answers 400 with exactly this body (a 400 the UI has no field message for). */
  assistantBadRequest: unknown;
  /** When set, the next assistant call fails as if the server were unreachable. */
  failAssistantOnce: boolean;
  /** When set, saving a scenario waits for it (to observe a save answer that arrives late). */
  saveGate: Promise<void> | null;
  /** When set, saving a scenario answers this status with a body the UI has no field message for. */
  saveStatus: number | null;
  /** When set, opening a saved scenario waits for it (to observe a save made while the open is pending). */
  openGate: Promise<void> | null;
  /** When set, a loan schedule asked for this method (`annuity`, `equalPrincipal`, `bullet`) answers 500 (spec 0049: no partial comparison). */
  failLoanMethod: string | null;
  /** What a valid question gets. */
  assistantAnswer: AssistantAnswer;
  scenarios: Scenario[];
  requests: { method: string; url: string; body: unknown; csrf: string | null }[];
}

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

/**
 * The fake server's answer to POST /api/loan/schedule (spec 0044): a schedule with one row per month whose figures are fixed
 * text, so a test can see the screen show what it was given. Test code plays the server here; the UI never computes these.
 */
function loanSchedule(body: unknown, failMethod: string | null): Response {
  const request = body as {
    principalTry: string;
    rate: string;
    ratePeriod: string;
    termMonths: string;
    method: string;
    side: string;
    startDate?: string;
    interestKind?: string;
  };
  if (request.termMonths === '999') {
    return json(
      {
        title: 'Girdi geçersiz.',
        errors: { term: ['Vade 1 ile 360 ay arasında olmalıdır.'] },
        codes: { term: ['outOfRange'] },
      },
      400,
    );
  }
  if (failMethod !== null && request.method === failMethod) {
    return json({ title: 'boom' }, 500);
  }
  const months = Number(request.termMonths);
  // Spec 0049: the three methods answer with different fixed text (annuity keeps the figures of spec 0045), so a test can tell the rows of a comparison apart.
  const installment = (i: number): string => {
    if (request.method === 'equalPrincipal')
      return i === 0 ? '1000' : i === months - 1 ? '850' : '925';
    if (request.method === 'bullet') return i === months - 1 ? '10200' : '200';
    return '845.5959';
  };
  const rows = Array.from({ length: months }, (_, i) => ({
    month: i + 1,
    installmentTry: installment(i),
    interestTry: '200',
    principalTry: '645.5959',
    remainingTry: String((months - i - 1) * 1000),
    // Spec 0054: dates only when the request had a start date; the fake plays the server with fixed text (the 28th of each following month).
    ...(request.startDate === undefined
      ? {}
      : {
          dueDate: `${String(2026 + Math.floor((i + 1) / 12))}-${String(((i + 1) % 12) + 1).padStart(2, '0')}-28`,
        }),
  }));
  const years = Math.ceil(months / 12);
  const totals =
    request.method === 'equalPrincipal'
      ? { totalInterestTry: '1300', totalPaymentTry: '11300' }
      : request.method === 'bullet'
        ? { totalInterestTry: '2400', totalPaymentTry: '12400' }
        : { totalInterestTry: '1347.1', totalPaymentTry: '11347.1' };
  return json({
    source: 'Synthetic',
    side: request.side,
    method: request.method,
    monthlyRate: request.ratePeriod === 'annual' ? '0.0025' : request.rate,
    rows,
    totals,
    // Spec 0053: fixed text for the effective rate and a yearly block per twelve months, each year with figures of its own so a test can tell the rows apart.
    // Spec 0058: a simple-interest plan has no effective rate and says it is simple; the compound plan is what it was.
    ...(request.interestKind === 'simple'
      ? { interestKind: 'simple' }
      : { effectiveAnnualRate: '0.268241794562545318301696' }),
    yearly: Array.from({ length: years }, (_, i) => ({
      year: i + 1,
      months: Math.min(12, months - 12 * i),
      interestTry: `${(i + 1) * 100}.5`,
      principalTry: String((i + 1) * 1000),
      paymentTry: `${(i + 1) * 1000 + 100}.5`,
      endingBalanceTry: i === years - 1 ? '0' : String((years - i - 1) * 5000),
    })),
  });
}

/**
 * The fake server's answer to POST /api/loan/aging (spec 0046): five bands of fixed text (one of them beyond what a floating-point number
 * keeps exactly), so a test can see the screen show what it was given. Test code plays the server here; the UI never computes these.
 */
function loanAging(body: unknown): Response {
  const request = body as {
    side: string;
    method: string;
    asOfMonth?: string;
    asOfDate?: string;
    paidTry: string;
    lateRate?: string;
    lateRatePeriod?: string;
  };
  const bad = (field: string, message: string) =>
    json(
      {
        title: 'Girdi geçersiz.',
        errors: { [field]: [message] },
        codes: { [field]: ['outOfRange'] },
      },
      400,
    );
  if (request.asOfMonth === '99') return bad('asOfMonth', 'Ay 0 ile vade arasında olmalıdır.');
  if (request.asOfDate === '2020-01-01')
    return bad(
      'asOfDate',
      'Bugünün tarihi 2000-01-01 ile 2100-12-31 arasında olmalı ve başlangıç tarihinden önce olmamalıdır.',
    );
  if (request.paidTry === '-1')
    return bad('paidTry', "Ödenen tutar 0'dan küçük ya da planın toplam ödemesinden büyük olamaz.");
  if (Number(request.lateRate) > 1)
    return bad('lateRate', 'Gecikme faizi oranı %0 ile %100 arasında olmalıdır.');
  // Spec 0052: the late-interest members exist only when a late rate was sent (fixed text again; the UI never computes them).
  const late = request.lateRate !== undefined;
  const lateInterest: Record<string, string> = {
    current: '0',
    days1To30: '30',
    days31To60: '60',
    days61To90: '0',
    over90: '270.5',
  };
  const bucket = (band: string, overdueTry: string, installmentCount: number) => ({
    band,
    overdueTry,
    installmentCount,
    ...(late ? { lateInterestTry: lateInterest[band] } : {}),
  });
  return json({
    source: 'Synthetic',
    side: request.side,
    method: request.method,
    // Spec 0054: with dates the month shown is how many instalments were due (fixed text here) and the day is echoed.
    asOfMonth: request.asOfDate === undefined ? Number(request.asOfMonth) : 3,
    ...(request.asOfDate === undefined ? {} : { asOfDate: request.asOfDate }),
    buckets: [
      bucket('current', '1000', 1),
      bucket('days1To30', '1000.5', 1),
      bucket('days31To60', '2000', 2),
      bucket('days61To90', '0', 0),
      bucket('over90', '12345678901234567.89', 3),
    ],
    totals: {
      totalOverdueTry: '20000.5',
      notYetDueTry: '6000',
      remainingPrincipalTry: '5000',
      ...(late ? { totalLateInterestTry: '360.5', totalDueWithLateInterestTry: '20361' } : {}),
    },
  });
}

/**
 * The fake server's answer to POST /api/loan/prepayment (spec 0051): three rows of fixed text (the extra payment on the last one) and totals, one of them
 * beyond what a floating-point number keeps exactly, so a test can see the screen show what it was given. The UI never computes these.
 */
function loanPrepayment(body: unknown): Response {
  const request = body as {
    side: string;
    method: string;
    effect: string;
    extraMonth: string;
    extraTry: string;
    prepayments?: { month: string; amount: string }[];
  };
  const bad = (field: string, message: string) =>
    json(
      {
        title: 'Girdi geçersiz.',
        errors: { [field]: [message] },
        codes: { [field]: ['outOfRange'] },
      },
      400,
    );
  // Spec 0083: a list names the row that is wrong ("prepayments[1].month"), the way the server does.
  const wrong = request.prepayments?.findIndex((p) => p.month === '99') ?? -1;
  if (wrong >= 0)
    return bad(
      `prepayments[${String(wrong)}].month`,
      'Ek ödeme ayı 1 ile vadenin bir eksiği arasında, önceki ek ödemelerden sonra kalan planın içinde ve bir öncekinden büyük olmalıdır.',
    );
  if (request.extraMonth === '99')
    return bad('extraMonth', 'Ek ödeme ayı 1 ile vadenin bir eksiği arasında olmalıdır.');
  if (request.extraTry === '-1')
    return bad(
      'extraTry',
      "Ek ödeme 0'dan büyük olmalı ve o ayın sonundaki kalan anaparayı geçmemelidir.",
    );
  return json({
    source: 'Synthetic',
    side: request.side,
    method: request.method,
    effect: request.effect,
    monthlyRate: '0.02',
    rows: [
      {
        month: 1,
        installmentTry: '1000',
        interestTry: '120',
        principalTry: '880',
        extraPaymentTry: '0',
        remainingTry: '9120',
      },
      {
        month: 2,
        installmentTry: '1000',
        interestTry: '100',
        principalTry: '900',
        extraPaymentTry: '0',
        remainingTry: '8220',
      },
      {
        month: 3,
        installmentTry: '1000',
        interestTry: '80',
        principalTry: '920',
        extraPaymentTry: '2000.5',
        remainingTry: '5299.5',
      },
    ],
    monthsSaved: request.effect === 'shortenTerm' ? 2 : 0,
    totals: {
      totalInterestTry: '1000.25',
      totalPaymentTry: '13000',
      originalTotalInterestTry: '1347.1',
      originalTotalPaymentTry: '11347.1',
      interestDifferenceTry: '12345678901234567.89',
    },
  });
}

/** The fake server's answer to GET /api/scenarios/compare (test code plays the server here; the UI never does this). */
async function compare(server: FakeServer, url: string): Promise<Response> {
  if (server.compareGate) await server.compareGate;
  if (server.failCompareOnce) {
    server.failCompareOnce = false;
    throw new TypeError('Failed to fetch');
  }
  const query = new URL(url, 'http://localhost').searchParams;
  const ids = (query.get('ids') ?? '').split(',').filter((id) => id !== '');
  const reference = query.get('reference') ?? ids[0];
  const bad = (field: string, message: string) =>
    json({ title: 'Girdi geçersiz.', errors: { [field]: [message] } }, 400);

  if (ids.length < 2) return bad('ids', 'Karşılaştırmak için en az 2 senaryo seçin.');
  if (ids.length > 5) return bad('ids', 'En çok 5 senaryo karşılaştırılabilir.');
  if (new Set(ids).size !== ids.length)
    return bad('ids', 'Aynı senaryo bir kereden fazla seçilemez.');
  const found = ids.map((id) => server.scenarios.find((s) => s.id === id));
  if (found.some((s) => !s)) return bad('ids', 'Senaryo bulunamadı.');
  if (!ids.includes(reference ?? '')) {
    return bad('reference', 'Referans senaryo seçilen senaryolardan biri olmalıdır.');
  }

  const scenarios = found as Scenario[];
  const base = scenarios.find((s) => s.id === reference) as Scenario;
  return json({
    referenceId: reference,
    scenarios: scenarios.map((scenario) => ({
      scenario,
      differenceToReference:
        scenario.id === reference
          ? null
          : scenario.points.map((p, i) => ({
              years: p.years,
              differenceTry:
                server.differenceOverride ??
                String(
                  BigInt(p.scenarioFundSizeTry) -
                    BigInt((base.points[i] as Point).scenarioFundSizeTry),
                ),
            })),
    })),
  });
}

/** The fake server's answer to POST /api/scenarios/{id}/assistant: the server's own rules (trim, 500 characters) and a scripted reply. */
async function assistant(server: FakeServer, id: string, body: unknown): Promise<Response> {
  if (server.assistantGate) await server.assistantGate;
  if (server.failAssistantOnce) {
    server.failAssistantOnce = false;
    throw new TypeError('Failed to fetch');
  }
  if (server.assistantStatus === 401) {
    server.signedIn = false;
    return json({ title: 'Unauthorized' }, 401);
  }
  if (server.assistantStatus) {
    return json(
      { title: 'DAHILI-AYRINTI Host=db.internal Password=hunter2', code: 'assistantUnavailable' },
      server.assistantStatus,
    );
  }
  if (server.assistantBadRequest) return json(server.assistantBadRequest, 400);
  const question = ((body as { question?: string | null }).question ?? '').trim();
  const bad = (message: string) =>
    json({ title: 'Girdi geçersiz.', errors: { question: [message] } }, 400);
  if (!question) return bad('Soru boş bırakılamaz.');
  if (question.length > 500) return bad('Soru en çok 500 karakter olabilir.');
  if (!server.scenarios.some((s) => s.id === id))
    return json({ title: 'Senaryo bulunamadı.' }, 404);
  return json(server.assistantAnswer);
}

/** An in-memory stand-in for the API, installed as the global fetch. */
export function installFakeServer(): FakeServer {
  const server: FakeServer = {
    signedIn: false,
    offline: false,
    gate: null,
    expireSession: false,
    failList: false,
    compareGate: null,
    failCompareOnce: false,
    differenceOverride: null,
    assistantGate: null,
    assistantStatus: null,
    assistantBadRequest: null,
    failAssistantOnce: false,
    saveGate: null,
    saveStatus: null,
    openGate: null,
    failLoanMethod: null,
    assistantAnswer: ASSISTANT_ANSWER,
    scenarios: [],
    requests: [],
  };

  vi.stubGlobal(
    'fetch',
    vi.fn(async (input: string, init?: RequestInit): Promise<Response> => {
      if (server.offline) {
        throw new TypeError('Failed to fetch');
      }
      const method = init?.method ?? 'GET';
      const body = typeof init?.body === 'string' ? (JSON.parse(init.body) as unknown) : undefined;
      const headers = (init?.headers ?? {}) as Record<string, string>;
      server.requests.push({ method, url: input, body, csrf: headers['X-CSRF-TOKEN'] ?? null });

      if (input === '/api/csrf') return json({ token: 'test-token' });
      if (input === '/api/auth/login') {
        const credentials = body as { username: string; password: string };
        if (credentials.username === 'admin' && credentials.password === 'secret') {
          server.signedIn = true;
          return json({ username: 'admin' });
        }
        return json({ title: 'Kullanıcı adı veya parola hatalı.' }, 401);
      }
      if (input === '/api/auth/logout') {
        server.signedIn = false;
        return new Response(null, { status: 204 });
      }
      if (!server.signedIn) return json({ title: 'Unauthorized' }, 401);
      if (input === '/api/auth/me') return json({ username: 'admin' });

      if (input === '/api/simulate') {
        if (server.gate) await server.gate;
        if (server.expireSession) {
          server.signedIn = false;
          return json({ title: 'Unauthorized' }, 401);
        }
        const request = body as { memberCount: string };
        if (request.memberCount === '-1') {
          return json(
            {
              title: 'Girdi geçersiz.',
              errors: { memberCount: ['Üye sayısı 0 ile 10.000.000 arasında olmalıdır.'] },
            },
            400,
          );
        }
        return json({ source: 'Synthetic', points: REFERENCE_POINTS });
      }

      if (input === '/api/loan/schedule') {
        if (server.gate) await server.gate;
        return loanSchedule(body, server.failLoanMethod);
      }

      if (input === '/api/loan/aging') {
        if (server.gate) await server.gate;
        return loanAging(body);
      }

      if (input === '/api/loan/prepayment') {
        if (server.gate) await server.gate;
        return loanPrepayment(body);
      }

      if (input === '/api/scenarios' && method === 'GET') {
        if (server.failList) return json({ title: 'boom' }, 500);
        return json(server.scenarios.map(({ id, name, createdUtc }) => ({ id, name, createdUtc })));
      }
      if (input === '/api/scenarios' && method === 'POST') {
        if (server.saveGate) await server.saveGate;
        if (server.saveStatus) return json({ title: 'boom' }, server.saveStatus);
        const request = body as {
          name: string;
          input: Scenario['input'] & { memberCount: string };
        };
        const name = request.name.trim();
        if (!name) {
          return json({ errors: { name: ['Senaryo adı boş olamaz.'] } }, 400);
        }
        if (server.scenarios.some((s) => s.name === name)) {
          return json(
            { errors: { name: ['Bu ada sahip bir senaryo zaten kayıtlı; başka bir ad girin.'] } },
            400,
          );
        }
        const scenario: Scenario = {
          id: `id-${String(server.scenarios.length + 1)}`,
          name,
          createdUtc: '2026-12-01T09:00:00Z',
          source: 'Synthetic',
          input: { ...request.input, memberCount: Number(request.input.memberCount) },
          points: REFERENCE_POINTS,
        };
        server.scenarios.push(scenario);
        return json(scenario, 201);
      }
      if (input.startsWith('/api/scenarios/compare')) {
        return compare(server, input);
      }
      const asked = /^\/api\/scenarios\/([^/]+)\/assistant$/.exec(input);
      if (asked && method === 'POST') return assistant(server, asked[1] as string, body);
      const opened = /^\/api\/scenarios\/(.+)$/.exec(input);
      if (opened) {
        if (server.openGate) await server.openGate;
        const found = server.scenarios.find((s) => s.id === opened[1]);
        return found ? json(found) : json({ title: 'Senaryo bulunamadı.' }, 404);
      }
      return json({ title: 'Not found' }, 404);
    }),
  );

  return server;
}
