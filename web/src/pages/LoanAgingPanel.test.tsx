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

function renderApp() {
  return render(
    <MemoryRouter initialEntries={['/borrowing']}>
      <App />
    </MemoryRouter>,
  );
}

async function replace(label: RegExp | string, text: string) {
  const field = await screen.findByLabelText(label);
  await userEvent.clear(field);
  await userEvent.type(field, text);
}

async function calculatePlan() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table');
}

async function calculateAging() {
  await userEvent.click(await screen.findByRole('button', { name: 'Yaşlandırmayı hesapla' }));
}

function lastAgingBody(): Record<string, string> {
  const call = server.requests.filter((r) => r.url === '/api/loan/aging').at(-1);
  return call?.body as Record<string, string>;
}

describe('Yaşlandırma bölümü (spec 0046, CB-6)', () => {
  it('appears only with a plan on screen, and asks for the month and the amount paid so far', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Hesapla' });
    expect(screen.queryByLabelText('Kaçıncı ay (bugün)')).toBeNull();

    await calculatePlan();

    expect(screen.getByLabelText('Kaçıncı ay (bugün)')).toBeTruthy();
    expect(screen.getByLabelText('Bugüne dek ödenen (TRY)')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' })).toBeTruthy();
    // nothing is asked of the server, and no second table exists, until the button is pressed
    expect(server.requests.some((r) => r.url === '/api/loan/aging')).toBe(false);
    expect(screen.getAllByRole('table')).toHaveLength(1);
  });

  it('is titled for the side: receivable aging for a lending Sandık, debt aging for a borrowing one', async () => {
    renderApp();
    await calculatePlan();
    expect(screen.getByRole('heading', { level: 2, name: 'Alacak yaşlandırması' })).toBeTruthy();

    await userEvent.click(screen.getByRole('radio', { name: 'Sandık borç alıyor' }));
    await calculatePlan();

    expect(screen.getByRole('heading', { level: 2, name: 'Borç yaşlandırması' })).toBeTruthy();
    expect(screen.queryByRole('heading', { name: 'Alacak yaşlandırması' })).toBeNull();
  });

  it('sends the plan, the month and the amount as invariant text with the csrf token', async () => {
    renderApp();
    await replace(/Anapara/, '10000');
    await replace(/Faiz oranı/, '2,5');
    await replace(/Vade/, '12');
    await calculatePlan();
    await replace('Kaçıncı ay (bugün)', '7');
    await replace('Bugüne dek ödenen (TRY)', '2500,50');

    await calculateAging();
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    expect(lastAgingBody()).toEqual({
      principalTry: '10000',
      rate: '0.025',
      ratePeriod: 'monthly',
      termMonths: '12',
      method: 'annuity',
      side: 'lender',
      asOfMonth: '7',
      paidTry: '2500.50',
    });
    expect(server.requests.filter((r) => r.url === '/api/loan/aging').at(-1)?.csrf).toBeTruthy();
  });

  it('shows the five bands in age order with the server figures only formatted, a large one without losing a digit', async () => {
    renderApp();
    await calculatePlan();

    await calculateAging();
    const table = await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    const rows = within(table).getAllByRole('row').slice(1);
    expect(rows.map((r) => within(r).getAllByRole('rowheader')[0]?.textContent)).toEqual([
      'Güncel',
      '1–30 gün',
      '31–60 gün',
      '61–90 gün',
      '90+ gün',
    ]);
    expect(within(rows[0] as HTMLElement).getByText('1.000,00')).toBeTruthy();
    expect(within(rows[1] as HTMLElement).getByText('1.000,50')).toBeTruthy(); // from "1000.5"
    expect(within(rows[2] as HTMLElement).getByText('2.000,00')).toBeTruthy();
    expect(within(rows[3] as HTMLElement).getByText('0,00')).toBeTruthy();
    // "12345678901234567.89" is beyond a double: the text is grouped, never turned into a number
    expect(within(rows[4] as HTMLElement).getByText('12.345.678.901.234.567,89')).toBeTruthy();
    expect(within(rows[4] as HTMLElement).getByText('3')).toBeTruthy(); // the instalment count, as given
  });

  it('shows the three totals the server returned', async () => {
    renderApp();
    await calculatePlan();

    await calculateAging();
    const totals = await screen.findByRole('list', { name: 'Yaşlandırma özeti' });

    expect(within(totals).getByText('Vadesi gelmiş, ödenmemiş')).toBeTruthy();
    expect(within(totals).getByText('20.000,50')).toBeTruthy();
    expect(within(totals).getByText('Vadesi gelmemiş')).toBeTruthy();
    expect(within(totals).getByText('6.000,00')).toBeTruthy();
    expect(within(totals).getByText('Plana göre kalan anapara')).toBeTruthy();
    expect(within(totals).getByText('5.000,00')).toBeTruthy();
  });

  it('draws one bar per band and describes the chart in words, with the amounts the table holds', async () => {
    renderApp();
    await calculatePlan();

    await calculateAging();
    const chart = await screen.findByRole('img', { name: /Dilimlere göre ödenmemiş tutar/ });

    expect(chart.querySelectorAll('rect[data-band]')).toHaveLength(5);
    const label = chart.getAttribute('aria-label') ?? '';
    expect(label).toContain('Güncel 1.000,00 TRY');
    expect(label).toContain('90+ gün 12.345.678.901.234.567,89 TRY');
  });

  // PB-2, spec 0002: a band is an age, never a verdict; colour follows position
  it('never calls a band best, worst, riskiest or recommended, and gives every band a position-based tone', async () => {
    renderApp();
    await calculatePlan();

    await calculateAging();
    const chart = await screen.findByRole('img', { name: /Dilimlere göre ödenmemiş tutar/ });

    expect(
      screen.queryByText(/en iyi|en kötü|en riskli|riskli|önerilen|tavsiye|kritik|tehlike/i),
    ).toBeNull();
    const tones = [...chart.querySelectorAll('rect[data-band]')].map((r) =>
      r.getAttribute('data-tone'),
    );
    expect(tones).toEqual(['0', '1', '2', '3', '4']);
  });

  it('marks the result as sample data and as a projection under assumptions, and says what a month and the 30-day rule are', async () => {
    renderApp();
    await calculatePlan();

    await calculateAging();
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    const section = screen.getByRole('region', { name: /yaşlandırması/ });
    expect(within(section).getAllByText('ÖRNEK VERİ').length).toBeGreaterThan(0);
    expect(within(section).getAllByText('varsayıma dayalı projeksiyon').length).toBeGreaterThan(0);
    expect(within(section).getByText(/Her ay 30 gün sayılır/)).toBeTruthy();
  });

  it('shows the server error under its field, linked to it, and no result', async () => {
    renderApp();
    await calculatePlan();
    await replace('Kaçıncı ay (bugün)', '99');

    await calculateAging();

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toBe('Ay 0 ile vade arasında olmalıdır.');
    const field = screen.getByLabelText('Kaçıncı ay (bugün)');
    expect(field.getAttribute('aria-invalid')).toBe('true');
    expect(field.getAttribute('aria-describedby') ?? '').toContain(alert.id);
    expect(screen.queryByRole('table', { name: 'Gecikme dilimleri' })).toBeNull();
  });

  it('shows the payment error under the payment field', async () => {
    renderApp();
    await calculatePlan();
    await replace('Bugüne dek ödenen (TRY)', '-1');

    await calculateAging();

    expect((await screen.findByRole('alert')).textContent).toMatch(/Ödenen tutar/);
    expect(screen.getByLabelText('Bugüne dek ödenen (TRY)').getAttribute('aria-invalid')).toBe(
      'true',
    );
  });

  it('hides the aging as soon as its own month or amount no longer matches it', async () => {
    renderApp();
    await calculatePlan();
    await calculateAging();
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    await replace('Bugüne dek ödenen (TRY)', '300');

    expect(screen.queryByRole('table', { name: 'Gecikme dilimleri' })).toBeNull();
  });

  it('goes away with the plan when the loan form is edited, and is not carried to the next plan', async () => {
    renderApp();
    await calculatePlan();
    await calculateAging();
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    await replace(/Anapara/, '20000');

    expect(screen.queryByRole('region', { name: /yaşlandırması/ })).toBeNull();
    await calculatePlan();
    expect(screen.queryByRole('table', { name: 'Gecikme dilimleri' })).toBeNull();
  });

  it('keeps what was typed and says so when the server cannot be reached', async () => {
    renderApp();
    await calculatePlan();
    await replace('Bugüne dek ödenen (TRY)', '1500');
    server.offline = true;

    await calculateAging();

    expect((await screen.findByRole('alert')).textContent).toMatch(/Sunucuya ulaşılamadı/);
    expect(screen.getByLabelText<HTMLInputElement>('Bugüne dek ödenen (TRY)').value).toBe('1500');
  });
});

describe('Ödenen tutar yardımı (spec 0047, CB-6)', () => {
  it('tells that the amount shown in the plan can be typed as it is, half a cent of difference being ignored, and keeps the decimals hint', async () => {
    renderApp();
    await calculatePlan();

    const hint = screen.getByLabelText('Bugüne dek ödenen (TRY)').getAttribute('aria-describedby');
    const text = (hint?.split(' ') ?? [])
      .map((id) => document.getElementById(id)?.textContent ?? '')
      .join(' ');

    expect(text).toContain(
      'Planda gösterilen tutarı olduğu gibi yazabilirsiniz; yarım kuruşa kadar fark yoksayılır.',
    );
    expect(text).toContain('En çok 6 ondalık basamak.');
  });
});
