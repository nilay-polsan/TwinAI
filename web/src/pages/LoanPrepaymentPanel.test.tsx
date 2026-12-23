import { render, screen, waitFor, within } from '@testing-library/react';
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

async function calculatePrepayment() {
  await userEvent.click(await screen.findByRole('button', { name: 'Ek ödemeyi hesapla' }));
}

function lastBody(): Record<string, string> {
  const call = server.requests.filter((r) => r.url === '/api/loan/prepayment').at(-1);
  return call?.body as Record<string, string>;
}

function section() {
  return screen
    .getByRole('heading', { level: 2, name: 'Ek ödeme simülasyonu' })
    .closest('section') as HTMLElement;
}

async function resultTable() {
  return screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });
}

describe('Ek ödeme bölümü (spec 0051, CB-6)', () => {
  it('appears only with a plan on screen and asks for the month, the amount and the effect', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Hesapla' });
    expect(screen.queryByLabelText('Ek ödeme ayı (ay sonu)')).toBeNull();

    await calculatePlan();

    expect(screen.getByLabelText('Ek ödeme ayı (ay sonu)')).toBeTruthy();
    expect(screen.getByLabelText('Ek ödeme tutarı (TRY)')).toBeTruthy();
    expect(screen.getByRole('radio', { name: 'Süreyi kısalt' })).toBeChecked();
    expect(screen.getByRole('radio', { name: 'Taksiti düşür' })).not.toBeChecked();
    expect(screen.getByRole('button', { name: 'Ek ödemeyi hesapla' })).toBeTruthy();
    // nothing is asked of the server until the button is pressed
    expect(server.requests.some((r) => r.url === '/api/loan/prepayment')).toBe(false);
  });

  it('sends the loan of the plan with the month, the amount as the money reader reads it, and the effect', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme ayı (ay sonu)', '3');
    await replace('Ek ödeme tutarı (TRY)', '2.000,5');
    await userEvent.click(screen.getByRole('radio', { name: 'Taksiti düşür' }));

    await calculatePrepayment();
    await resultTable();

    expect(lastBody()).toMatchObject({
      principalTry: '10000',
      termMonths: '12',
      method: 'annuity',
      extraMonth: '3',
      extraTry: '2000.5',
      effect: 'lowerInstallment',
    });
  });

  it('shows the server figures as given: months, the interest difference, the new totals and a table with the extra payment on its month', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme tutarı (TRY)', '2000');

    await calculatePrepayment();
    const table = await resultTable();

    const tiles = within(screen.getByRole('list', { name: 'Ek ödeme özeti' }));
    expect(tiles.getByText('Kısalan ay sayısı')).toBeTruthy();
    expect(tiles.getByText('2')).toBeTruthy();
    expect(tiles.getByText('Toplam faiz farkı (özgün − yeni)')).toBeTruthy();
    // text beyond what a floating-point number keeps exactly reaches the screen as the server sent it
    expect(tiles.getByText(/12\.345\.678\.901\.234\.567,89/)).toBeTruthy();
    expect(tiles.getByText('Yeni toplam faiz')).toBeTruthy();
    expect(tiles.getByText('Yeni toplam ödeme (ek ödeme dahil)')).toBeTruthy();

    const headers = within(table)
      .getAllByRole('columnheader')
      .map((h) => h.textContent);
    expect(headers).toEqual([
      'Ay',
      'Taksit (TRY)',
      'Faiz (TRY)',
      'Anapara (TRY)',
      'Ek ödeme (TRY)',
      'Kalan (TRY)',
    ]);
    for (const header of within(table).getAllByRole('columnheader')) {
      expect(header.getAttribute('scope')).toBe('col');
    }
    const rows = within(table).getAllByRole('row');
    expect(rows).toHaveLength(4);
    expect(within(rows[3] as HTMLElement).getByText(/2\.000,50/)).toBeTruthy();
  });

  it('keeps the other sections: still one plan table before and a second one only after the button is pressed', async () => {
    renderApp();
    await calculatePlan();
    expect(screen.getAllByRole('table')).toHaveLength(1);

    await calculatePrepayment();
    await resultTable();

    expect(screen.getAllByRole('table')).toHaveLength(2);
  });

  it('offers only lowering the instalment for a bullet loan, and says why', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: /Tek ödemeli/ }));
    await calculatePlan();

    expect(screen.queryByRole('radio', { name: 'Süreyi kısalt' })).toBeNull();
    expect(screen.getByRole('radio', { name: 'Taksiti düşür' })).toBeChecked();
    expect(within(section()).getByText(/vade kısaltılamaz/i)).toBeTruthy();

    await calculatePrepayment();
    await resultTable();
    expect(lastBody().effect).toBe('lowerInstallment');
  });

  it('shows the server message of a refused month or amount at its field', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme ayı (ay sonu)', '99');

    await calculatePrepayment();

    expect(
      await screen.findByText('Ek ödeme ayı 1 ile vadenin bir eksiği arasında olmalıdır.'),
    ).toBeTruthy();
    expect(screen.queryByRole('table', { name: 'Ek ödemeli ödeme planı' })).toBeNull();
  });

  it('removes the result when a field is edited, and never shows an answer that arrives after the edit', async () => {
    renderApp();
    await calculatePlan();
    await calculatePrepayment();
    await resultTable();

    await replace('Ek ödeme tutarı (TRY)', '2500');
    expect(screen.queryByRole('table', { name: 'Ek ödemeli ödeme planı' })).toBeNull();

    let release: () => void = () => undefined;
    server.gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    await calculatePrepayment();
    await replace('Ek ödeme tutarı (TRY)', '2600');
    release();
    server.gate = null;

    await waitFor(() => {
      expect(screen.queryByText('Hesaplanıyor…')).toBeNull();
    });
    expect(screen.queryByRole('table', { name: 'Ek ödemeli ödeme planı' })).toBeNull();
  });

  it('shows what the money reader read under the amount', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme tutarı (TRY)', '10.000');

    expect(within(section()).getByText(/Okunan değer.*10\.000,00 TRY/)).toBeTruthy();
  });

  it('carries the projection note, no sample-data label (spec 0059), and judges nothing: no saving, gain, best or cheapest wording', async () => {
    renderApp();
    await calculatePlan();
    await calculatePrepayment();
    await resultTable();

    const text = section().textContent;
    expect(text).not.toMatch(/ÖRNEK VERİ/);
    expect(text).toMatch(/varsayıma dayalı/i);
    expect(text).not.toMatch(/tasarruf|kazanç|kazan|kâr|en iyi|en ucuz|en pahalı|avantaj/i);
  });
});
