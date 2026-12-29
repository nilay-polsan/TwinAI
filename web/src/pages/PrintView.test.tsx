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
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

function renderApp() {
  return render(
    <MemoryRouter initialEntries={['/borrowing']}>
      <App />
    </MemoryRouter>,
  );
}

async function calculatePlan() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table', { name: 'Ay ay ödeme planı' });
}

/** Every block of the page with a result on screen: the plan, the three-way comparison and the aging table. */
async function showEverything() {
  await calculatePlan();
  await userEvent.click(await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' }));
  await screen.findByRole('table', { name: 'Yöntem karşılaştırması' });
  await userEvent.type(await screen.findByLabelText('Kaçıncı ay (bugün)'), '3');
  await userEvent.type(await screen.findByLabelText('Bugüne dek ödenen (TRY)'), '100');
  await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
  await screen.findByRole('table', { name: 'Gecikme dilimleri' });
}

describe('Yazdırma görünümü (spec 0075)', () => {
  // CB-1: the button exists only while a result is on screen, and prints once
  it('has no Print button until a result is shown, then one that calls window.print once', async () => {
    const print = vi.spyOn(window, 'print').mockImplementation(() => undefined);
    renderApp();
    await screen.findByRole('button', { name: 'Hesapla' });
    expect(screen.queryByRole('button', { name: 'Yazdır' })).toBeNull();

    await calculatePlan();
    const button = screen.getByRole('button', { name: 'Yazdır' });
    expect(print).not.toHaveBeenCalled();
    await userEvent.click(button);

    expect(print).toHaveBeenCalledTimes(1);
  });

  it('removes the Print button again when the form changes and the result is gone', async () => {
    renderApp();
    await calculatePlan();
    expect(screen.getByRole('button', { name: 'Yazdır' })).toBeInTheDocument();

    await userEvent.type(await screen.findByLabelText('Anapara (TRY)'), '1');

    await waitFor(() => {
      expect(screen.queryByRole('button', { name: 'Yazdır' })).toBeNull();
    });
  });

  // CB-2: what must not reach the paper carries print:hidden
  it('hides the shell, the form, the buttons and the scroll hints from the printout', async () => {
    const { container } = renderApp();
    await showEverything();

    expect(container.querySelector('aside')).toHaveClass('print:hidden');
    expect(screen.getByRole('button', { name: 'Çıkış' }).closest('header')).toHaveClass(
      'print:hidden',
    );
    expect(container.querySelector('.bg-aurora')).toHaveClass('print:hidden');
    expect(screen.getByLabelText('Anapara (TRY)').closest('form')).toHaveClass('print:hidden');
    expect(screen.getByLabelText(/Gecikme faizi oranı/).closest('form')).toHaveClass(
      'print:hidden',
    );
    expect(screen.getByLabelText('Ek ödeme tutarı (TRY)').closest('form')).toHaveClass(
      'print:hidden',
    );
    expect(screen.getByRole('button', { name: 'Yöntemleri karşılaştır' })).toHaveClass(
      'print:hidden',
    );
    expect(screen.getByRole('button', { name: 'Yazdır' })).toHaveClass('print:hidden');
    for (const name of ['Ödeme planını CSV olarak indir', 'Yaşlandırmayı CSV olarak indir']) {
      expect(screen.getByRole('button', { name }).parentElement).toHaveClass('print:hidden');
    }
    const hints = screen.getAllByText('Tabloyu yana kaydırarak tüm sütunları görebilirsiniz.');
    expect(hints.length).toBeGreaterThanOrEqual(3);
    for (const hint of hints) {
      expect(hint).toHaveClass('print:hidden');
    }
  });

  // CB-5: an empty form must not reach the paper, a result must
  it('hides the compare, aging and prepayment sections from the printout while they have no result, and shows them once they do', async () => {
    renderApp();
    await calculatePlan();
    const titles = ['Yöntem karşılaştırması', 'Alacak yaşlandırması', 'Ek ödeme simülasyonu'];
    for (const title of titles) {
      const section = screen.getByRole('heading', { name: title }).closest('section');
      expect(section).toHaveClass('print:hidden');
    }

    await userEvent.click(screen.getByRole('button', { name: 'Yöntemleri karşılaştır' }));
    await screen.findByRole('table', { name: 'Yöntem karşılaştırması' });
    await userEvent.type(await screen.findByLabelText('Kaçıncı ay (bugün)'), '3');
    await userEvent.type(await screen.findByLabelText('Bugüne dek ödenen (TRY)'), '100');
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });
    await userEvent.click(screen.getByRole('button', { name: 'Ek ödemeyi hesapla' }));
    await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });

    for (const title of titles) {
      const section = screen.getByRole('heading', { name: title }).closest('section');
      expect(section).not.toHaveClass('print:hidden');
    }
  });

  // CB-3: white text on a gradient would vanish on paper (browsers do not print backgrounds by default)
  it('turns the gradient header and the summary tiles into dark text on white for print', async () => {
    renderApp();
    await calculatePlan();

    const hero = screen
      .getByRole('heading', { level: 1, name: 'Borçlanma Simülasyonu' })
      .closest('header');
    expect(hero).toHaveClass('print:bg-none', 'print:bg-white', 'print:text-slate-900');
    const tiles = within(screen.getByRole('list', { name: 'Borç özeti' })).getAllByRole('listitem');
    expect(tiles).toHaveLength(3);
    for (const tile of tiles) {
      expect(tile).toHaveClass('print:bg-none', 'print:bg-white', 'print:text-slate-900');
    }
  });

  it('keeps the "varsayıma dayalı projeksiyon" note readable on paper, in the header and the results card', async () => {
    renderApp();
    await calculatePlan();

    const notes = screen.getAllByText('varsayıma dayalı projeksiyon');
    expect(notes.length).toBeGreaterThanOrEqual(2);
    for (const note of notes) {
      expect(note).not.toHaveClass('print:hidden');
      expect(note.className).toMatch(/print:text-slate-(700|800|900)/);
    }
  });

  it('prints the cards flat: no shadow, no blur, nothing clipped', async () => {
    renderApp();
    await calculatePlan();

    const card = screen
      .getByRole('heading', { level: 2, name: 'Ödeme planı' })
      .closest('div.relative');
    expect(card).toHaveClass(
      'print:shadow-none',
      'print:backdrop-blur-none',
      'print:overflow-visible',
    );
  });

  // CB-4: a long table flows over the pages instead of scrolling inside a box
  it('lets every table region flow over the pages and keeps a row in one piece', async () => {
    renderApp();
    await showEverything();

    const regions = [
      'Ödeme planı tablosu (kaydırılabilir)',
      'Yöntem karşılaştırma tablosu (kaydırılabilir)',
      'Gecikme dilimleri tablosu (kaydırılabilir)',
    ];
    for (const name of regions) {
      const region = screen.getByRole('region', { name });
      expect(region).toHaveClass('print:overflow-visible', 'print:max-h-none');
      for (const row of within(region).getAllByRole('row').slice(1)) {
        expect(row).toHaveClass('print:break-inside-avoid');
      }
    }
  });

  it('does the same for the yearly summary and the prepayment plan', async () => {
    renderApp();
    const term = await screen.findByLabelText('Vade (ay)');
    await userEvent.clear(term);
    await userEvent.type(term, '36');
    await calculatePlan();
    await userEvent.type(await screen.findByLabelText('Ek ödeme ayı (ay sonu)'), '3');
    await userEvent.type(await screen.findByLabelText('Ek ödeme tutarı (TRY)'), '1000');
    await userEvent.click(screen.getByRole('button', { name: 'Ek ödemeyi hesapla' }));
    await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });

    for (const name of [
      'Yıllık özet tablosu (kaydırılabilir)',
      'Ek ödemeli ödeme planı tablosu (kaydırılabilir)',
    ]) {
      const region = screen.getByRole('region', { name });
      expect(region).toHaveClass('print:overflow-visible', 'print:max-h-none');
      for (const row of within(region).getAllByRole('row').slice(1)) {
        expect(row).toHaveClass('print:break-inside-avoid');
      }
    }
    for (const name of ['Yıllık özeti CSV olarak indir']) {
      expect(screen.getByRole('button', { name }).parentElement).toHaveClass('print:hidden');
    }
  });
});
