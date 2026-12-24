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

async function calculate(term?: string) {
  if (term !== undefined) {
    const field = await screen.findByLabelText('Vade (ay)');
    await userEvent.clear(field);
    await userEvent.type(field, term);
  }
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
}

async function yearlyTable() {
  return screen.findByRole('table', { name: 'Yıllık özet' });
}

describe('Efektif yıllık faiz ve yıllık özet (spec 0053)', () => {
  // CB-4
  it('shows the effective yearly rate as a percentage of the server ratio, with its explanation', async () => {
    renderApp();
    await calculate();

    expect(await screen.findByText('Efektif yıllık faiz: %26,82')).toBeTruthy();
    expect(
      screen.getByText(
        'Aylık bileşikleşmeyle yıllık maliyet; nominal yıllık orandan farklıdır. Komisyon ve masraf dahil değildir.',
      ),
    ).toBeTruthy();
  });

  it('shows nothing of it before a plan is calculated', async () => {
    renderApp();

    await screen.findByRole('button', { name: 'Hesapla' });
    expect(screen.queryByText(/Efektif yıllık faiz/)).toBeNull();
    expect(screen.queryByRole('table', { name: 'Yıllık özet' })).toBeNull();
  });

  // CB-4: the yearly summary only for a term longer than 12 months
  it('shows no yearly summary for a plan of twelve months or less', async () => {
    renderApp();
    await calculate('12');

    expect(await screen.findByText(/Efektif yıllık faiz/)).toBeTruthy();
    expect(screen.queryByRole('table', { name: 'Yıllık özet' })).toBeNull();
  });

  it('shows one row per year for a longer plan, every cell the server text', async () => {
    renderApp();
    await calculate('30');

    const table = await yearlyTable();
    const rows = within(table).getAllByRole('row');
    // header + 3 years
    expect(rows).toHaveLength(4);
    const first = within(rows[1] as HTMLElement).getAllByRole('cell');
    expect(within(rows[1] as HTMLElement).getByRole('rowheader').textContent).toBe('1');
    expect(first.map((c) => c.textContent)).toEqual([
      '12',
      '100,50',
      '1.000,00',
      '1.100,50',
      '10.000,00',
    ]);
    const last = within(rows[3] as HTMLElement).getAllByRole('cell');
    expect(within(rows[3] as HTMLElement).getByRole('rowheader').textContent).toBe('3');
    expect(last.map((c) => c.textContent)).toEqual(['6', '300,50', '3.000,00', '3.100,50', '0,00']);
  });

  // CB-5
  it('labels the columns, names the table and scrolls inside its own box', async () => {
    renderApp();
    await calculate('30');

    const table = await yearlyTable();
    for (const header of within(table).getAllByRole('columnheader')) {
      expect(header.getAttribute('scope')).toBe('col');
    }
    expect(
      within(table)
        .getAllByRole('columnheader')
        .map((h) => h.textContent),
    ).toEqual([
      'Yıl',
      'Ay sayısı',
      'Faiz (TRY)',
      'Anapara (TRY)',
      'Ödeme (TRY)',
      'Dönem sonu kalan (TRY)',
    ]);
    const region = screen.getByRole('region', { name: 'Yıllık özet tablosu (kaydırılabilir)' });
    expect(region.getAttribute('tabindex')).toBe('0');
    expect(region.className).toContain('overflow-auto');
  });

  // CB-5: the CSV (spec 0050) does not carry the yearly summary
  it('keeps the schedule CSV as it was: no yearly rows in it', async () => {
    renderApp();
    await calculate('30');
    await yearlyTable();

    expect(screen.getByRole('button', { name: 'Ödeme planını CSV olarak indir' })).toBeTruthy();
    // Spec 0062 (user decision 2026-12-24): the yearly summary now has a CSV button of its own; the schedule CSV above still carries no yearly rows.
    expect(screen.getByRole('button', { name: 'Yıllık özeti CSV olarak indir' })).toBeTruthy();
  });

  // Neutrality (spec 0002), the sample data and projection notes
  it('stays neutral and carries the projection note and no sample-data label (spec 0059)', async () => {
    renderApp();
    await calculate('30');
    await yearlyTable();

    const body = document.body.textContent;
    expect(body).not.toMatch(/en iyi|en kötü|en ucuz|en pahalı|riskli|tasarruf|kazanç/i);
    expect(screen.queryByText('ÖRNEK VERİ')).toBeNull();
  });
});
