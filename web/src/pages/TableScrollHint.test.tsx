import { render, screen } from '@testing-library/react';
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

const HINT = 'Tabloyu yana kaydırarak tüm sütunları görebilirsiniz.';

// Every horizontally scrollable table of the loan screen is a labelled region ("... (kaydırılabilir)").
function scrollRegions() {
  return screen
    .getAllByRole('region')
    .filter((r) => /kaydırılabilir/.test(r.getAttribute('aria-label') ?? ''));
}

describe('Kaydırılan tablolarda dar ekran ipucu ve başlık sarması (spec 0064)', () => {
  // CB-2, CB-3: the hint follows each scroll region and is shown below the md breakpoint only
  it('puts a narrow-screen-only hint right after every scrollable loan table', async () => {
    renderApp();
    const term = await screen.findByLabelText('Vade (ay)');
    await userEvent.clear(term);
    await userEvent.type(term, '36');
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table', { name: 'Yıllık özet' });
    await userEvent.click(screen.getByRole('button', { name: 'Yöntemleri karşılaştır' }));
    await screen.findByRole('table', { name: 'Yöntem karşılaştırması' });
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: /Gecikme dilimleri|dilim/i });
    await userEvent.type(screen.getByLabelText('Ek ödeme tutarı (TRY)'), '10.000');
    await userEvent.click(screen.getByRole('button', { name: 'Ek ödemeyi hesapla' }));
    await screen.findByRole('table', { name: /Ek ödemeli/ });

    const regions = scrollRegions();
    expect(regions.length).toBeGreaterThanOrEqual(5);
    for (const region of regions) {
      const hint = region.nextElementSibling;
      expect(hint?.textContent).toBe(HINT);
      expect(hint?.className).toContain('lg:hidden');
      expect(hint?.className).toMatch(/text-slate-(700|800|900)/);
    }
  });

  // CB-1: the headers of the yearly and comparison tables may wrap, so the table fits its card instead of being cut mid-number
  it('lets the column headers of the yearly and comparison tables wrap', async () => {
    renderApp();
    const term = await screen.findByLabelText('Vade (ay)');
    await userEvent.clear(term);
    await userEvent.type(term, '36');
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    const yearly = await screen.findByRole('table', { name: 'Yıllık özet' });
    await userEvent.click(screen.getByRole('button', { name: 'Yöntemleri karşılaştır' }));
    const compare = await screen.findByRole('table', { name: 'Yöntem karşılaştırması' });

    for (const table of [yearly, compare]) {
      const headers = table.querySelectorAll('thead th');
      expect(headers.length).toBeGreaterThan(3);
      for (const th of headers) {
        expect(th.className).not.toContain('whitespace-nowrap');
      }
    }
  });

  it('shows no hint before any table exists', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Hesapla' });

    expect(screen.queryByText(HINT)).toBeNull();
  });
});
