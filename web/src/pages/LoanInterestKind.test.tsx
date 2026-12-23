import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import { agingCsv, scheduleCsv } from '../lib/loanCsv';
import { installFakeServer, type FakeServer } from '../test/fakeServer';

let server: FakeServer;

beforeEach(() => {
  server = installFakeServer();
  server.signedIn = true;
});

afterEach(() => {
  vi.unstubAllGlobals();
});

function renderApp() {
  return render(
    <MemoryRouter initialEntries={['/borrowing']}>
      <App />
    </MemoryRouter>,
  );
}

async function calculate() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table');
}

function scheduleBodies(): Record<string, string>[] {
  return server.requests
    .filter((r) => r.url === '/api/loan/schedule')
    .map((r) => r.body as Record<string, string>);
}

describe('Faiz türü: basit ve bileşik (spec 0058)', () => {
  // CB-5: the choice is on the form, compound first and chosen, with a sentence for the kind that is chosen
  it('offers compound (chosen) and simple, and explains the chosen kind', async () => {
    renderApp();

    const compound = await screen.findByRole('radio', { name: 'Bileşik' });
    const simple = screen.getByRole('radio', { name: 'Basit' });

    expect(compound).toBeChecked();
    expect(simple).not.toBeChecked();
    expect(screen.getByText(/kalan borç üzerinden işler/)).toBeTruthy();

    await userEvent.click(simple);

    expect(screen.getByText(/yalnızca ilk anapara üzerinden işler/)).toBeTruthy();
    expect(screen.getByText(/eşit taksit ve eşit anapara aynı planı verir/)).toBeTruthy();
    expect(screen.getByRole('group', { name: 'Faiz türü' })).toHaveAccessibleDescription(
      /yalnızca ilk anapara/,
    );
  });

  // PB-1: compound sends no interestKind at all, so the request is the one it always was, and the compound extras stay
  it('sends no interestKind for compound and keeps the effective rate and the prepayment', async () => {
    renderApp();
    await calculate();

    expect(scheduleBodies().every((b) => !('interestKind' in b))).toBe(true);
    expect(await screen.findByText('Efektif yıllık faiz: %26,82')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Ek ödemeyi hesapla' })).toBeTruthy();
    expect(screen.queryByText(/Basit faizde/)).toBeNull();
  });

  // CB-4, CB-6: simple is sent, the plan is shown, and what a simple plan does not have says so instead of showing a wrong number
  it('sends interestKind simple, shows the plan and says the effective rate and the prepayment do not apply', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Basit' }));
    await calculate();

    expect(scheduleBodies().at(-1)?.interestKind).toBe('simple');
    expect(screen.getByText(/Basit faizde efektif yıllık faiz hesaplanmaz/)).toBeTruthy();
    expect(screen.queryByText(/Efektif yıllık faiz:/)).toBeNull();
    expect(screen.getByText(/Basit faizde erken ödeme hesaplanmaz/)).toBeTruthy();
    expect(screen.queryByRole('button', { name: 'Ek ödemeyi hesapla' })).toBeNull();
  });

  // CB-5: the aging asks for the same simple loan the plan was computed for
  it('asks for the aging of the simple loan', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Basit' }));
    await calculate();

    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('list', { name: 'Yaşlandırma özeti' });

    const body = server.requests.filter((r) => r.url === '/api/loan/aging').at(-1)?.body as Record<
      string,
      string
    >;
    expect(body.interestKind).toBe('simple');
  });

  // CB-5: the three methods of the comparison are asked for the same kind
  it('asks the comparison for the chosen kind too', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Basit' }));
    await userEvent.click(await screen.findByRole('button', { name: /Yöntemleri karşılaştır/ }));
    await screen.findAllByRole('table');

    const bodies = scheduleBodies();
    expect(bodies.length).toBeGreaterThanOrEqual(3);
    expect(bodies.every((b) => b.interestKind === 'simple')).toBe(true);
  });

  // CB-5: a simple file says so on its own line; a compound one is what it was
  it('writes the kind into a simple CSV and leaves a compound CSV unchanged', () => {
    const rows = [
      {
        month: 1,
        installmentTry: '1240',
        interestTry: '240',
        principalTry: '1000',
        remainingTry: '0',
      },
    ];
    const totals = { totalInterestTry: '240', totalPaymentTry: '1240' };

    expect(scheduleCsv(rows, totals, 'simple')).toContain('Faiz türü;Basit');
    expect(scheduleCsv(rows, totals)).not.toContain('Faiz türü');
    expect(scheduleCsv(rows, totals)).toBe(scheduleCsv(rows, totals, undefined));

    const aging = {
      source: 'Synthetic',
      side: 'lender' as const,
      method: 'annuity' as const,
      asOfMonth: 3,
      buckets: [],
      totals: { totalOverdueTry: '0', notYetDueTry: '0', remainingPrincipalTry: '0' },
    };
    expect(agingCsv(aging, 'simple')).toContain('Faiz türü;Basit');
    expect(agingCsv(aging)).not.toContain('Faiz türü');
  });
});
