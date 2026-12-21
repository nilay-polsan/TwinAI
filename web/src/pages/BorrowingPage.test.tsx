import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import { installFakeServer, type FakeServer } from '../test/fakeServer';

let server: FakeServer;

beforeEach(() => {
  server = installFakeServer();
  server.signedIn = true;
});

afterEach(() => {
  vi.unstubAllGlobals();
});

function renderApp(path = '/borrowing') {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}

async function replace(label: RegExp, text: string) {
  const field = await screen.findByLabelText(label);
  await userEvent.clear(field);
  await userEvent.type(field, text);
}

function lastLoanBody(): Record<string, string> {
  const call = server.requests.filter((r) => r.url === '/api/loan/schedule').at(-1);
  return call?.body as Record<string, string>;
}

async function calculate() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
}

describe('Borçlanma ekranı (spec 0045)', () => {
  // CB-1
  it('adds a Borçlanma entry to the menu that opens the screen', async () => {
    renderApp('/');

    const nav = await screen.findByRole('navigation', { name: 'Ana menü' });
    await userEvent.click(within(nav).getByRole('link', { name: 'Borçlanma' }));

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Borçlanma Simülasyonu' }),
    ).toBeTruthy();
  });

  // CB-2
  it('offers the side, amount, rate, rate period, term and method, with no result before a calculation', async () => {
    renderApp();

    expect(await screen.findByRole('radio', { name: 'Sandık borç veriyor' })).toBeTruthy();
    expect(screen.getByRole('radio', { name: 'Sandık borç alıyor' })).toBeTruthy();
    expect(screen.getByLabelText('Anapara (TRY)')).toBeTruthy();
    expect(screen.getByLabelText('Faiz oranı (%)')).toBeTruthy();
    expect(screen.getByRole('radio', { name: 'Aylık' })).toBeTruthy();
    expect(screen.getByRole('radio', { name: 'Yıllık' })).toBeTruthy();
    expect(screen.getByLabelText('Vade (ay)')).toBeTruthy();
    for (const method of ['Eşit taksit', 'Eşit anapara', 'Tek ödemeli']) {
      expect(screen.getByRole('radio', { name: method })).toBeTruthy();
    }
    expect(screen.queryByRole('table')).toBeNull();
    expect(server.requests.some((r) => r.url === '/api/loan/schedule')).toBe(false);
  });

  // CB-2: the wire form; PB-2: the percentage moves a point in the text, no number is made
  it('sends the typed values as invariant text with the rate as a ratio', async () => {
    renderApp();
    await replace(/Anapara/, '10000');
    await replace(/Faiz oranı/, '2,5');
    await replace(/Vade/, '12');

    await calculate();
    await screen.findByRole('table');

    expect(lastLoanBody()).toEqual({
      principalTry: '10000',
      rate: '0.025',
      ratePeriod: 'monthly',
      termMonths: '12',
      method: 'annuity',
      side: 'lender',
    });
    expect(server.requests.filter((r) => r.url === '/api/loan/schedule').at(-1)?.csrf).toBe(
      'test-token',
    );
  });

  it('moves the decimal point of a percentage in the text for fractions, whole numbers and long tails', async () => {
    renderApp();

    for (const [typed, ratio] of [
      ['0,5', '0.005'],
      ['12,345', '0.12345'],
      ['100', '1.00'],
      ['7', '0.07'],
    ] as const) {
      await replace(/Faiz oranı/, typed);
      await calculate();
      await screen.findByRole('table');
      expect(lastLoanBody().rate).toBe(ratio);
    }
  });

  it('sends the chosen side, period and method', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Sandık borç alıyor' }));
    await userEvent.click(screen.getByRole('radio', { name: 'Yıllık' }));
    await userEvent.click(screen.getByRole('radio', { name: 'Eşit anapara' }));

    await calculate();
    await screen.findByRole('table');

    expect(lastLoanBody()).toMatchObject({
      side: 'borrower',
      ratePeriod: 'annual',
      method: 'equalPrincipal',
    });
  });

  it('says that an annual rate is nominal only while Yıllık is chosen', async () => {
    renderApp();
    await screen.findByRole('radio', { name: 'Aylık' });
    expect(screen.queryByText(/aylık = yıllık \/ 12/)).toBeNull();

    await userEvent.click(screen.getByRole('radio', { name: 'Yıllık' }));

    expect(screen.getByText(/Yıllık oran nominal sayılır, aylık = yıllık \/ 12/)).toBeTruthy();
  });

  // Review D-4: the note is read out together with the period choices.
  it('ties the nominal note to the period choices for a screen reader', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Yıllık' }));

    expect(screen.getByRole('group', { name: 'Faiz dönemi' })).toHaveAccessibleDescription(
      /Yıllık oran nominal sayılır/,
    );
  });

  // CB-3
  it('shows one table row per month with the server figures only formatted', async () => {
    renderApp();
    await replace(/Vade/, '12');

    await calculate();
    const table = await screen.findByRole('table');

    // 12 months + the header row
    expect(within(table).getAllByRole('row')).toHaveLength(13);
    const first = within(table).getAllByRole('row')[1] as HTMLElement;
    expect(within(first).getByText('845,60')).toBeTruthy(); // from "845.5959"
    expect(within(first).getByText('11.000,00')).toBeTruthy(); // from "11000"
    const last = within(table).getAllByRole('row')[12] as HTMLElement;
    expect(within(last).getByText('0,00')).toBeTruthy();
  });

  it('shows the totals the server returned, and the first instalment, as summary tiles', async () => {
    renderApp();

    await calculate();
    const tiles = await screen.findByRole('list', { name: 'Borç özeti' });

    expect(within(tiles).getByText('1.347,10')).toBeTruthy(); // "1347.1"
    expect(within(tiles).getByText('11.347,10')).toBeTruthy(); // "11347.1"
    expect(within(tiles).getByText('845,60')).toBeTruthy();
  });

  it('labels the tiles for a lending Sandık as income and collection', async () => {
    renderApp();

    await calculate();
    const tiles = await screen.findByRole('list', { name: 'Borç özeti' });

    expect(within(tiles).getByText('Faiz geliri')).toBeTruthy();
    expect(within(tiles).getByText('Toplam tahsilat')).toBeTruthy();
    expect(within(tiles).queryByText('Faiz gideri')).toBeNull();
  });

  it('labels the tiles for a borrowing Sandık as expense and payment', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Sandık borç alıyor' }));

    await calculate();
    const tiles = await screen.findByRole('list', { name: 'Borç özeti' });

    expect(within(tiles).getByText('Faiz gideri')).toBeTruthy();
    expect(within(tiles).getByText('Toplam ödeme')).toBeTruthy();
    expect(within(tiles).queryByText('Faiz geliri')).toBeNull();
  });

  it('draws the remaining balance as a line with one point per month', async () => {
    renderApp();
    await replace(/Vade/, '12');

    await calculate();
    const chart = await screen.findByRole('img', { name: /Kalan borç/ });

    const line = chart.querySelector('polyline[data-series="balance"]');
    expect(line?.getAttribute('points')?.trim().split(/\s+/)).toHaveLength(12);
  });

  it('draws a one-month schedule without breaking', async () => {
    renderApp();
    await replace(/Vade/, '1');

    await calculate();

    expect(await screen.findByRole('img', { name: /Kalan borç/ })).toBeTruthy();
    expect(within(screen.getByRole('table')).getAllByRole('row')).toHaveLength(2);
  });

  // CB-4
  it('marks the result as sample data and as a projection under assumptions, and says the sides compute the same', async () => {
    renderApp();

    await calculate();
    await screen.findByRole('table');

    expect(screen.getAllByText('ÖRNEK VERİ').length).toBeGreaterThan(0);
    expect(screen.getAllByText('varsayıma dayalı projeksiyon').length).toBeGreaterThan(0);
    expect(screen.getByText(/Hesap iki tarafta aynıdır; yalnızca etiketler değişir/)).toBeTruthy();
  });

  it('never calls a figure best, worst or recommended (spec 0002 neutrality)', async () => {
    renderApp();

    await calculate();
    await screen.findByRole('table');

    expect(screen.queryByText(/en iyi|en kötü|önerilen|tavsiye/i)).toBeNull();
  });

  // Errors
  it('shows the server field error under the field in Turkish and no result', async () => {
    renderApp();
    await replace(/Vade/, '999');

    await calculate();

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toBe('Vade 1 ile 360 ay arasında olmalıdır.');
    expect(screen.getByLabelText('Vade (ay)').getAttribute('aria-invalid')).toBe('true');
    expect(screen.queryByRole('table')).toBeNull();
  });

  it('keeps the input and says so when the server cannot be reached', async () => {
    renderApp();
    await replace(/Anapara/, '25000');
    server.offline = true;

    await calculate();

    expect((await screen.findByRole('alert')).textContent).toMatch(/Sunucuya ulaşılamadı/);
    expect(screen.getByLabelText<HTMLInputElement>('Anapara (TRY)').value).toBe('25000');
  });

  it('hides a result as soon as the form no longer matches it', async () => {
    renderApp();
    await calculate();
    await screen.findByRole('table');

    await replace(/Anapara/, '20000');

    expect(screen.queryByRole('table')).toBeNull();
  });
});
