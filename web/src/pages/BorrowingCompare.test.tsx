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

function scheduleBodies(): Record<string, string>[] {
  return server.requests
    .filter((r) => r.url === '/api/loan/schedule')
    .map((r) => r.body as Record<string, string>);
}

async function compare() {
  await userEvent.click(await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' }));
}

async function comparisonTable() {
  return screen.findByRole('table', { name: 'Yöntem karşılaştırması' });
}

describe('Borç yöntem karşılaştırması (spec 0049)', () => {
  // CB-1
  it('offers the comparison and sends nothing before the button is pressed', async () => {
    renderApp();

    expect(
      await screen.findByRole('heading', { level: 2, name: 'Yöntem karşılaştırması' }),
    ).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Yöntemleri karşılaştır' })).toBeTruthy();
    expect(scheduleBodies()).toHaveLength(0);
    expect(screen.queryByRole('table')).toBeNull();
  });

  // CB-1
  it('asks for the plan of every method with the same loan, once each', async () => {
    renderApp();
    await compare();
    await comparisonTable();

    const bodies = scheduleBodies();
    expect(bodies).toHaveLength(3);
    expect(bodies.map((b) => b.method).sort()).toEqual(['annuity', 'bullet', 'equalPrincipal']);
    for (const body of bodies) {
      expect(body).toMatchObject({
        principalTry: '10000',
        rate: '0.02',
        ratePeriod: 'monthly',
        termMonths: '12',
        side: 'lender',
      });
    }
  });

  // CB-1: the loan the user typed, not the reference
  it('compares the loan on the form, including the side and the rate period', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Sandık borç alıyor' }));
    await userEvent.click(screen.getByRole('radio', { name: 'Yıllık' }));
    const principal = screen.getByLabelText('Anapara (TRY)');
    await userEvent.clear(principal);
    await userEvent.type(principal, '25000');

    await compare();
    await comparisonTable();

    for (const body of scheduleBodies()) {
      expect(body).toMatchObject({ principalTry: '25000', ratePeriod: 'annual', side: 'borrower' });
    }
  });

  // CB-2
  it('shows one row per method in a fixed order with the server text of each figure', async () => {
    renderApp();
    await compare();
    const table = await comparisonTable();

    const rows = within(table).getAllByRole('row');
    // header + three methods
    expect(rows).toHaveLength(4);
    const cells = (row: HTMLElement) =>
      within(row)
        .getAllByRole('cell')
        .map((c) => c.textContent);
    expect(within(rows[1] as HTMLElement).getByRole('rowheader').textContent).toBe('Eşit taksit');
    expect(within(rows[2] as HTMLElement).getByRole('rowheader').textContent).toBe('Eşit anapara');
    expect(within(rows[3] as HTMLElement).getByRole('rowheader').textContent).toBe('Tek ödemeli');
    // first, last, total interest, total payment: the fake server's text through formatMoney
    expect(cells(rows[1] as HTMLElement)).toEqual(['845,60', '845,60', '1.347,10', '11.347,10']);
    expect(cells(rows[2] as HTMLElement)).toEqual(['1.000,00', '850,00', '1.300,00', '11.300,00']);
    expect(cells(rows[3] as HTMLElement)).toEqual(['200,00', '10.200,00', '2.400,00', '12.400,00']);
  });

  // CB-2: the screen shows what it was given and computes nothing
  it('has no difference, saving or total column of its own', async () => {
    renderApp();
    await compare();
    const table = await comparisonTable();

    const headers = within(table)
      .getAllByRole('columnheader')
      .map((h) => h.textContent);
    expect(headers).toEqual([
      'Yöntem',
      'İlk taksit (TRY)',
      'Son taksit (TRY)',
      'Toplam faiz (TRY)',
      'Toplam ödeme (TRY)',
    ]);
    expect(screen.queryByText(/fark|tasarruf/i)).toBeNull();
  });

  // CB-3
  it('never calls a method best, cheapest or recommended (spec 0002 neutrality)', async () => {
    renderApp();
    await compare();
    await comparisonTable();

    expect(
      screen.queryByText(/en iyi|en kötü|en ucuz|en pahalı|önerilen|tavsiye|avantaj/i),
    ).toBeNull();
    const section = screen.getByRole('region', { name: 'Yöntem karşılaştırması' });
    expect(within(section).queryByText('ÖRNEK VERİ')).toBeNull();
    expect(within(section).getByText(/varsayıma dayalı/i)).toBeTruthy();
  });

  // CB-4
  it('shows the server message of a refusal and no table', async () => {
    renderApp();
    const term = await screen.findByLabelText('Vade (ay)');
    await userEvent.clear(term);
    await userEvent.type(term, '999');

    await compare();

    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('Vade 1 ile 360 ay arasında olmalıdır.');
    expect(screen.queryByRole('table')).toBeNull();
  });

  // CB-4
  it('shows no partial result when one of the three answers fails', async () => {
    server.failLoanMethod = 'bullet';
    renderApp();

    await compare();

    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(screen.queryByRole('table')).toBeNull();
    expect(scheduleBodies()).toHaveLength(3);
  });

  // CB-4
  it('says the server could not be reached when it is offline', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' });
    server.offline = true;

    await compare();

    expect((await screen.findByRole('alert')).textContent).toMatch(/ulaşılamadı|bağlan/i);
    expect(screen.queryByRole('table')).toBeNull();
  });

  // CB-1: the result belongs to the loan it was computed for
  it('removes the comparison as soon as the loan on the form changes', async () => {
    renderApp();
    await compare();
    await comparisonTable();

    await userEvent.type(screen.getByLabelText('Anapara (TRY)'), '0');

    await waitFor(() => {
      expect(screen.queryByRole('table', { name: 'Yöntem karşılaştırması' })).toBeNull();
    });
  });

  // CB-1: the method is no input of a comparison
  it('keeps the comparison when only the method choice of the plan changes', async () => {
    renderApp();
    await compare();
    await comparisonTable();

    await userEvent.click(screen.getByRole('radio', { name: 'Tek ödemeli' }));

    expect(screen.getByRole('table', { name: 'Yöntem karşılaştırması' })).toBeTruthy();
  });

  // CB-1: an answer that arrives after an edit is not used
  it('ignores an answer that arrives after the form was edited', async () => {
    let release: () => void = () => undefined;
    server.gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    renderApp();
    await compare();
    await userEvent.type(screen.getByLabelText('Anapara (TRY)'), '0');

    release();

    await waitFor(() => {
      expect(screen.queryByText('Karşılaştırılıyor…')).toBeNull();
    });
    expect(screen.queryByRole('table', { name: 'Yöntem karşılaştırması' })).toBeNull();
  });

  // CB-1 (review L1): editing the form while a request is in flight frees the button at once
  it('lets the user compare again right after an edit while a request is pending', async () => {
    let release: () => void = () => undefined;
    server.gate = new Promise<void>((resolve) => {
      release = resolve;
    });
    renderApp();
    await compare();
    expect(await screen.findByRole('button', { name: 'Karşılaştırılıyor…' })).toBeDisabled();

    await userEvent.type(screen.getByLabelText('Anapara (TRY)'), '0');

    const again = await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' });
    expect(again).toBeEnabled();
    release();
  });

  // CB-5
  it('announces the result politely, labels the columns and scrolls inside its own box', async () => {
    renderApp();
    await compare();
    const table = await comparisonTable();

    for (const header of within(table).getAllByRole('columnheader')) {
      expect(header.getAttribute('scope')).toBe('col');
    }
    const region = screen.getByRole('region', {
      name: 'Yöntem karşılaştırma tablosu (kaydırılabilir)',
    });
    expect(region.getAttribute('tabindex')).toBe('0');
    expect(region.contains(table)).toBe(true);
    expect(document.querySelector('[aria-live="polite"]')).toBeTruthy();
  });

  // PB-1: the plan below still works next to the comparison
  it('leaves the plan calculation as it was', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));

    expect(await screen.findByRole('table', { name: 'Ay ay ödeme planı' })).toBeTruthy();
  });
});
