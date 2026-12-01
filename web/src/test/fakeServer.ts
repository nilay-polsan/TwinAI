import { vi } from 'vitest';
import type { Point, Scenario } from '../lib/api';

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

export interface FakeServer {
  signedIn: boolean;
  offline: boolean;
  /** When set, simulate waits for it (to observe the "calculating" state). */
  gate: Promise<void> | null;
  /** When set, the next simulate call answers 401 (session expired). */
  expireSession: boolean;
  /** When set, listing saved scenarios answers 500. */
  failList: boolean;
  scenarios: Scenario[];
  requests: { method: string; url: string; body: unknown }[];
}

function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  });
}

/** An in-memory stand-in for the API, installed as the global fetch. */
export function installFakeServer(): FakeServer {
  const server: FakeServer = {
    signedIn: false,
    offline: false,
    gate: null,
    expireSession: false,
    failList: false,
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
      server.requests.push({ method, url: input, body });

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

      if (input === '/api/scenarios' && method === 'GET') {
        if (server.failList) return json({ title: 'boom' }, 500);
        return json(server.scenarios.map(({ id, name, createdUtc }) => ({ id, name, createdUtc })));
      }
      if (input === '/api/scenarios' && method === 'POST') {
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
      const opened = /^\/api\/scenarios\/(.+)$/.exec(input);
      if (opened) {
        const found = server.scenarios.find((s) => s.id === opened[1]);
        return found ? json(found) : json({ title: 'Senaryo bulunamadı.' }, 404);
      }
      return json({ title: 'Not found' }, 404);
    }),
  );

  return server;
}
