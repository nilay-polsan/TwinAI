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
  await screen.findByRole('table', { name: 'Gecikme dilimleri' });
}

function lastAgingBody(): Record<string, string> {
  const call = server.requests.filter((r) => r.url === '/api/loan/aging').at(-1);
  return call?.body as Record<string, string>;
}

const LATE_RATE = 'Gecikme faizi oranı (%, isteğe bağlı)';

describe('Gecikme faizi (spec 0052, CB-6)', () => {
  it('is optional: left empty, nothing about late interest is sent or shown', async () => {
    renderApp();
    await calculatePlan();

    await calculateAging();

    const body = lastAgingBody();
    expect(Object.keys(body)).not.toContain('lateRate');
    expect(Object.keys(body)).not.toContain('lateRatePeriod');
    const table = screen.getByRole('table', { name: 'Gecikme dilimleri' });
    expect(within(table).queryByRole('columnheader', { name: 'Gecikme faizi (TRY)' })).toBeNull();
    expect(screen.queryByText('Ödenmemiş tutar + gecikme faizi')).toBeNull();
    expect(within(table).getAllByRole('columnheader')).toHaveLength(3);
  });

  it('explains the rule next to the field and offers a monthly or yearly rate', async () => {
    renderApp();
    await calculatePlan();

    expect(screen.getByLabelText(LATE_RATE)).toBeTruthy();
    expect(
      screen.getByText(/Boş bırakırsanız gecikme faizi hesaplanmaz\. Basit faiz, ödenmemiş tutar/),
    ).toBeTruthy();
    const group = screen.getByRole('group', { name: 'Gecikme faizi dönemi' });
    expect(within(group).getByRole('radio', { name: 'Aylık' })).toBeChecked();
    expect(within(group).getByRole('radio', { name: 'Yıllık' })).not.toBeChecked();
  });

  it('sends the rate as a ratio with its period, only when a rate is typed', async () => {
    renderApp();
    await calculatePlan();
    await replace(LATE_RATE, '3');

    await calculateAging();

    expect(lastAgingBody()).toMatchObject({ lateRate: '0.03', lateRatePeriod: 'monthly' });
  });

  it('sends a yearly rate with the yearly period', async () => {
    renderApp();
    await calculatePlan();
    await replace(LATE_RATE, '36,5');
    const group = screen.getByRole('group', { name: 'Gecikme faizi dönemi' });
    await userEvent.click(within(group).getByRole('radio', { name: 'Yıllık' }));

    await calculateAging();

    expect(lastAgingBody()).toMatchObject({ lateRate: '0.365', lateRatePeriod: 'annual' });
  });

  it('shows the late interest the server returned: two totals and a column, only formatted', async () => {
    renderApp();
    await calculatePlan();
    await replace(LATE_RATE, '3');

    await calculateAging();

    const tiles = screen.getByRole('list', { name: 'Yaşlandırma özeti' });
    expect(within(tiles).getByText('Gecikme faizi')).toBeTruthy();
    expect(within(tiles).getByText('360,50')).toBeTruthy(); // from "360.5"
    expect(within(tiles).getByText('Ödenmemiş tutar + gecikme faizi')).toBeTruthy();
    expect(within(tiles).getByText('20.361,00')).toBeTruthy(); // from "20361"
    const table = screen.getByRole('table', { name: 'Gecikme dilimleri' });
    expect(within(table).getByRole('columnheader', { name: 'Gecikme faizi (TRY)' })).toBeTruthy();
    const rows = within(table).getAllByRole('row').slice(1);
    expect(within(rows[1] as HTMLElement).getByText('30,00')).toBeTruthy();
    expect(within(rows[2] as HTMLElement).getByText('60,00')).toBeTruthy();
    expect(within(rows[4] as HTMLElement).getByText('270,50')).toBeTruthy();
    // The bands and amounts that were there are unchanged.
    expect(within(rows[1] as HTMLElement).getByText('1.000,50')).toBeTruthy();
  });

  it('removes the result when the rate or its period is edited, and a cleared rate asks for no late interest again', async () => {
    renderApp();
    await calculatePlan();
    await replace(LATE_RATE, '3');
    await calculateAging();

    await userEvent.type(screen.getByLabelText(LATE_RATE), '5');
    expect(screen.queryByRole('table', { name: 'Gecikme dilimleri' })).toBeNull();

    await calculateAging();
    const group = screen.getByRole('group', { name: 'Gecikme faizi dönemi' });
    await userEvent.click(within(group).getByRole('radio', { name: 'Yıllık' }));
    expect(screen.queryByRole('table', { name: 'Gecikme dilimleri' })).toBeNull();

    await userEvent.clear(screen.getByLabelText(LATE_RATE));
    await calculateAging();
    expect(Object.keys(lastAgingBody())).not.toContain('lateRate');
    expect(screen.queryByRole('columnheader', { name: 'Gecikme faizi (TRY)' })).toBeNull();
  });

  it("shows the server's message under the late rate field when it is refused", async () => {
    renderApp();
    await calculatePlan();
    await replace(LATE_RATE, '200');

    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));

    expect(
      await screen.findByText('Gecikme faizi oranı %0 ile %100 arasında olmalıdır.'),
    ).toBeTruthy();
    expect(screen.queryByRole('table', { name: 'Gecikme dilimleri' })).toBeNull();
  });

  it('keeps the neutral wording: the interest is a figure, never good or bad', async () => {
    renderApp();
    await calculatePlan();
    await replace(LATE_RATE, '3');
    await calculateAging();

    const section = screen
      .getByRole('heading', { level: 2, name: 'Alacak yaşlandırması' })
      .closest('section');
    expect(section?.textContent ?? '').not.toMatch(/en iyi|en kötü|en riskli|kazanç|tasarruf|kâr/i);
    expect(screen.getAllByText('ÖRNEK VERİ').length).toBeGreaterThan(0);
  });
});
