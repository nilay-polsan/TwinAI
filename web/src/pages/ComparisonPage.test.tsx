import { cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import type { Point, Scenario } from '../lib/api';
import { installFakeServer, type FakeServer } from '../test/fakeServer';

let server: FakeServer;

beforeEach(() => {
  server = installFakeServer();
  server.signedIn = true;
});

afterEach(() => {
  vi.unstubAllGlobals();
});

function renderApp(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}

function points(y1: string, y3: string, y5: string): Point[] {
  const base = ['220000000', '460000000', '700000000'];
  return [y1, y3, y5].map((scenarioFundSizeTry, i) => ({
    years: [1, 3, 5][i] as number,
    baseFundSizeTry: base[i] as string,
    scenarioFundSizeTry,
    differenceTry: String(BigInt(scenarioFundSizeTry) - BigInt(base[i] as string)),
  }));
}

function scenario(
  id: string,
  name: string,
  rate: string,
  pts: Point[],
  source = 'Synthetic',
): Scenario {
  return {
    id,
    name,
    createdUtc: '2026-12-01T09:00:00Z',
    source,
    input: {
      initialFundTry: '100000000',
      memberCount: 50000,
      monthlyDuesTry: '200',
      duesIncreaseRate: rate,
    },
    points: pts,
  };
}

// The spec's A (reference case), B (10 %) and C (0 %); the fake server answers with these saved figures.
function seedAbc(sourceOfC = 'Synthetic') {
  server.scenarios.push(
    scenario('a', 'A', '0.20', points('244000000', '532000000', '820000000')),
    scenario('b', 'B', '0.10', points('232000000', '496000000', '760000000')),
    scenario('c', 'C', '0', points('220000000', '460000000', '700000000'), sourceOfC),
  );
}

function rowOf(label: string): HTMLElement {
  return screen.getByRole('rowheader', { name: label }).closest('tr') as HTMLElement;
}

function cells(label: string): (string | null)[] {
  return within(rowOf(label))
    .getAllByRole('cell')
    .map((c) => c.textContent);
}

describe('comparison screen', () => {
  it('sends an anonymous visitor away from the comparison screen and shows no data (AC-1)', async () => {
    seedAbc();
    server.signedIn = false;

    renderApp('/compare?ids=a,b,c');

    expect(await screen.findByRole('heading', { name: 'Giriş' })).toBeInTheDocument();
    expect(
      screen.queryByRole('heading', { name: 'Senaryo Karşılaştırma' }),
    ).not.toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    expect(server.requests.some((r) => r.url.startsWith('/api/scenarios/compare'))).toBe(false);
  });

  it('offers a selection box per saved scenario and keeps Compare off until two are selected (AC-2)', async () => {
    seedAbc();
    const user = userEvent.setup();
    renderApp('/');
    const compare = await screen.findByRole('button', { name: 'Karşılaştır' });

    expect(screen.getAllByRole('checkbox')).toHaveLength(3);
    expect(compare).toBeDisabled();
    expect(screen.getByText('En az 2 senaryo seçin.')).toBeVisible();

    await user.click(screen.getByRole('checkbox', { name: 'A' }));
    expect(compare).toBeDisabled();
    expect(screen.getByText('En az 2 senaryo seçin.')).toBeVisible();

    await user.click(screen.getByRole('checkbox', { name: 'B' }));
    expect(compare).toBeEnabled();
  });

  it('ignores a repeated or surplus selection typed into the address (AC-2)', async () => {
    for (const n of ['1', '2', '3', '4', '5', '6']) {
      server.scenarios.push(scenario(`s${n}`, `Senaryo ${n}`, '0.20', points('1', '2', '3')));
    }
    const first = renderApp('/?select=s1,s1');

    expect(await screen.findByRole('button', { name: 'Karşılaştır' })).toBeDisabled();
    expect(screen.getAllByRole('checkbox', { checked: true })).toHaveLength(1);
    first.unmount();

    renderApp('/?select=s1,s2,s3,s4,s5,s6');
    await screen.findByRole('button', { name: 'Karşılaştır' });

    expect(screen.getAllByRole('checkbox', { checked: true })).toHaveLength(5);
    expect(screen.getByRole('checkbox', { name: 'Senaryo 6' })).not.toBeChecked();
  });

  it('refuses a sixth selection with a message (AC-2)', async () => {
    for (const n of ['1', '2', '3', '4', '5', '6']) {
      server.scenarios.push(scenario(`s${n}`, `Senaryo ${n}`, '0.20', points('1', '2', '3')));
    }
    const user = userEvent.setup();
    renderApp('/');
    await screen.findByRole('button', { name: 'Karşılaştır' });

    for (const n of ['1', '2', '3', '4', '5']) {
      await user.click(screen.getByRole('checkbox', { name: `Senaryo ${n}` }));
    }
    await user.click(screen.getByRole('checkbox', { name: 'Senaryo 6' }));

    expect(screen.getByRole('checkbox', { name: 'Senaryo 6' })).not.toBeChecked();
    expect(screen.getByRole('alert')).toHaveTextContent('En fazla 5 senaryo karşılaştırılabilir.');
    expect(screen.getAllByRole('checkbox', { checked: true })).toHaveLength(5);
  });

  it('keeps the selection when returning from the comparison to the list (AC-2)', async () => {
    seedAbc();
    const user = userEvent.setup();
    renderApp('/');
    await screen.findByRole('button', { name: 'Karşılaştır' });
    await user.click(screen.getByRole('checkbox', { name: 'B' }));
    await user.click(screen.getByRole('checkbox', { name: 'C' }));

    await user.click(screen.getByRole('button', { name: 'Karşılaştır' }));
    await screen.findByRole('table');
    await user.click(screen.getByRole('link', { name: 'Listeye dön' }));

    expect(await screen.findByRole('checkbox', { name: 'B' })).toBeChecked();
    expect(screen.getByRole('checkbox', { name: 'C' })).toBeChecked();
    expect(screen.getByRole('checkbox', { name: 'A' })).not.toBeChecked();
  });

  it('shows names, sources, inputs and the saved base, scenario and own difference of every selected scenario (AC-3)', async () => {
    seedAbc();
    renderApp('/compare?ids=a,b,c');

    await screen.findByRole('table');

    expect(screen.getAllByRole('columnheader').map((h) => h.textContent)).toEqual([
      'A(referans)',
      'B',
      'C',
    ]);
    expect(cells('Başlangıç sandık gelir büyüklüğü (TRY)')).toEqual([
      '100.000.000,00',
      '100.000.000,00',
      '100.000.000,00',
    ]);
    expect(cells('Üye sayısı')).toEqual(['50000', '50000', '50000']);
    expect(cells('Aylık aidat (TRY)')).toEqual(['200,00', '200,00', '200,00']);
    expect(cells('Aidat artış oranı (%)')).toEqual(['20', '10', '0']);
    expect(cells('1. yıl · baz fon büyüklüğü (TRY)')).toEqual([
      '220.000.000,00',
      '220.000.000,00',
      '220.000.000,00',
    ]);
    expect(cells('1. yıl · senaryo fon büyüklüğü (TRY)')).toEqual([
      '244.000.000,00',
      '232.000.000,00',
      '220.000.000,00',
    ]);
    expect(cells('3. yıl · senaryo fon büyüklüğü (TRY)')).toEqual([
      '532.000.000,00',
      '496.000.000,00',
      '460.000.000,00',
    ]);
    expect(cells('5. yıl · senaryo fon büyüklüğü (TRY)')).toEqual([
      '820.000.000,00',
      '760.000.000,00',
      '700.000.000,00',
    ]);
    expect(cells('5. yıl · kendi farkı (TRY)')).toEqual([
      '120.000.000,00',
      '60.000.000,00',
      '0,00',
    ]);
  });

  it('shows the differences to the reference exactly as the server returned them and none for the reference (AC-4)', async () => {
    seedAbc();
    renderApp('/compare?ids=a,b,c');
    await screen.findByRole('table');

    const first = cells('1. yıl · referansa göre fark (TRY)');
    expect(first[0]).not.toMatch(/\d/);
    expect(first.slice(1)).toEqual(['−12.000.000,00', '−24.000.000,00']);
    expect(cells('3. yıl · referansa göre fark (TRY)').slice(1)).toEqual([
      '−36.000.000,00',
      '−72.000.000,00',
    ]);
    expect(cells('5. yıl · referansa göre fark (TRY)').slice(1)).toEqual([
      '−60.000.000,00',
      '−120.000.000,00',
    ]);
  });

  it('recomputes nothing when the reference changes: it asks the server and shows its numbers (AC-5)', async () => {
    seedAbc();
    const user = userEvent.setup();
    renderApp('/compare?ids=a,b,c');
    await screen.findByRole('table');

    await user.selectOptions(screen.getByLabelText('Referans senaryo'), 'B');

    await screen.findByText('+12.000.000,00');
    expect(server.requests.some((r) => r.url.includes('reference=b'))).toBe(true);
    const diffs = cells('5. yıl · referansa göre fark (TRY)');
    expect(diffs[0]).toBe('+60.000.000,00');
    expect(diffs[1]).not.toMatch(/\d/);
    expect(diffs[2]).toBe('−60.000.000,00');
  });

  it('labels the screen as sample data and projection and every column with its own source (AC-7)', async () => {
    seedAbc('Real');
    renderApp('/compare?ids=a,b,c');
    await screen.findByRole('table');

    expect(screen.getAllByText('ÖRNEK VERİ').length).toBeGreaterThan(0);
    expect(screen.getAllByText('varsayıma dayalı projeksiyon').length).toBeGreaterThan(0);
    expect(cells('Veri kaynağı')).toEqual([
      'Sentetik (ÖRNEK VERİ)',
      'Sentetik (ÖRNEK VERİ)',
      'Gerçek',
    ]);
  });

  it('marks no scenario as best or worst (AC-8)', async () => {
    seedAbc();
    renderApp('/compare?ids=a,b,c');
    await screen.findByRole('table');

    expect(document.body.textContent).not.toMatch(/en iyi|en kötü|tavsiye|önerilen|best|worst/i);
  });

  it('reopening the address shows the same comparison with the same reference (AC-10)', async () => {
    seedAbc();
    const first = renderApp('/compare?ids=a,b,c&reference=b');
    await screen.findByRole('table');
    const before = screen.getByRole('table').textContent;
    first.unmount();

    renderApp('/compare?ids=a,b,c&reference=b');
    await screen.findByRole('table');

    expect(screen.getByRole('table').textContent).toBe(before);
    expect(screen.getByLabelText('Referans senaryo')).toHaveValue('b');
    // The reference comes from the address into the request, so the numbers are the server's answer for B.
    const requests = server.requests.filter((r) => r.url.startsWith('/api/scenarios/compare'));
    expect(requests.map((r) => r.url)).toEqual([requests[0]?.url, requests[0]?.url]);
    expect(requests[0]?.url).toContain('reference=b');
    expect(cells('5. yıl · referansa göre fark (TRY)')[0]).toBe('+60.000.000,00');
  });

  it('shows a Turkish error and no partial table for an invalid selection (AC-11)', async () => {
    seedAbc();
    for (const [path, message] of [
      ['/compare?ids=a,a', 'Aynı senaryo bir kereden fazla seçilemez.'],
      ['/compare?ids=a', 'Karşılaştırmak için en az 2 senaryo seçin.'],
      ['/compare?ids=a,zzz', 'Senaryo bulunamadı.'],
    ] as const) {
      const view = renderApp(path);

      expect(await screen.findByRole('alert')).toHaveTextContent(message);
      expect(screen.queryByRole('table')).not.toBeInTheDocument();
      expect(screen.getByRole('link', { name: 'Listeye dön' })).toBeInTheDocument();
      view.unmount();
    }
  });

  it('shows loading, unreachable-server and empty-list states (AC-12)', async () => {
    seedAbc();
    let release = () => {};
    server.compareGate = new Promise<void>((resolve) => {
      release = resolve;
    });
    server.failCompareOnce = true;
    const user = userEvent.setup();
    renderApp('/compare?ids=a,b');

    expect(await screen.findByText('Karşılaştırma yükleniyor…')).toBeInTheDocument();
    release();
    expect(await screen.findByRole('alert')).toHaveTextContent('Sunucuya ulaşılamadı.');
    expect(screen.getByRole('link', { name: 'Listeye dön' })).toHaveAttribute(
      'href',
      '/?select=a,b',
    );

    await user.click(screen.getByRole('button', { name: 'Yeniden dene' }));
    expect(await screen.findByRole('table')).toBeInTheDocument();
    cleanup();

    server.scenarios.length = 0;
    renderApp('/');

    expect(await screen.findByText(/Kayıtlı senaryo yok/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Karşılaştır' })).not.toBeInTheDocument();
  });

  it('can be completed by keyboard alone and labels every control (AC-12)', async () => {
    seedAbc();
    const user = userEvent.setup();
    renderApp('/');
    await screen.findByRole('button', { name: 'Karşılaştır' });
    screen.getAllByRole('checkbox').forEach((box) => {
      expect(box).toHaveAccessibleName();
    });

    screen.getByRole('checkbox', { name: 'A' }).focus();
    await user.keyboard(' ');
    screen.getByRole('checkbox', { name: 'C' }).focus();
    await user.keyboard(' ');
    screen.getByRole('button', { name: 'Karşılaştır' }).focus();
    await user.keyboard('{Enter}');

    await screen.findByRole('table');
    expect(screen.getByLabelText('Referans senaryo')).toBeInTheDocument();
    screen.getByLabelText('Referans senaryo').focus();
    await user.selectOptions(screen.getByLabelText('Referans senaryo'), 'C');
    await screen.findByText('+120.000.000,00');
    expect(screen.getByRole('link', { name: 'Listeye dön' })).toBeInTheDocument();
  });

  it('keeps the reference selector and its keyboard focus while a new reference loads (AC-12)', async () => {
    seedAbc();
    const user = userEvent.setup();
    renderApp('/compare?ids=a,b,c');
    await screen.findByRole('table');
    const select = screen.getByLabelText('Referans senaryo');
    select.focus();
    let release = () => {};
    server.compareGate = new Promise<void>((resolve) => {
      release = resolve;
    });

    await user.selectOptions(select, 'B');

    expect(screen.getByLabelText('Referans senaryo')).toBe(select);
    expect(select).toHaveFocus();
    expect(screen.getByRole('table')).toBeInTheDocument();
    release();
    await screen.findByText('+12.000.000,00');
    expect(screen.getByLabelText('Referans senaryo')).toBe(select);
    expect(select).toHaveFocus();
    expect(select).toHaveValue('b');
  });

  it('associates table headers with cells (AC-12)', async () => {
    seedAbc();
    renderApp('/compare?ids=a,b,c');
    await screen.findByRole('table');

    const table = screen.getByRole('table');
    expect(table).toHaveAccessibleName('Seçilen senaryoların yan yana karşılaştırması');
    expect(
      within(table)
        .getAllByRole('columnheader')
        .every((h) => h.getAttribute('scope') === 'col' || h.textContent === ''),
    ).toBe(true);
    const rows = within(table).getAllByRole('row').slice(1);
    for (const row of rows) {
      expect(within(row).getAllByRole('rowheader')).toHaveLength(1);
      expect(within(row).getByRole('rowheader')).toHaveAttribute('scope', 'row');
    }
  });

  it('shows a server-provided difference unchanged even when it is not what arithmetic would give (AC-13)', async () => {
    seedAbc();
    server.differenceOverride = '123456.78';
    renderApp('/compare?ids=a,b,c');
    await screen.findByRole('table');

    expect(cells('1. yıl · referansa göre fark (TRY)').slice(1)).toEqual([
      '+123.456,78',
      '+123.456,78',
    ]);
    expect(cells('5. yıl · referansa göre fark (TRY)').slice(1)).toEqual([
      '+123.456,78',
      '+123.456,78',
    ]);
  });
});
