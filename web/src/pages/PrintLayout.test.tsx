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
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

async function showPlan() {
  render(
    <MemoryRouter initialEntries={['/borrowing']}>
      <App />
    </MemoryRouter>,
  );
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  return screen.findByRole('table', { name: 'Ay ay ödeme planı' });
}

// Spec 0084: jsdom does not lay out a page, so these tests pin the class markers; the real PDF is proven in the plan's evidence.
describe('Yazdırma yerleşimi (spec 0084)', () => {
  // CB-1: a sticky header is a screen-only aid; in print it must sit in the normal table flow, or the header row prints blank
  it('keeps the plan table header out of sticky positioning in print', async () => {
    const table = await showPlan();
    const head = table.querySelector('thead');
    expect(head).not.toBeNull();
    expect(head?.className).toContain('sticky');
    expect(head?.className).toContain('print:static');
  });

  // CB-2: the chart title stays with its chart: the whole figure is one unbreakable block
  it('keeps the balance chart title and chart on the same page', async () => {
    await showPlan();
    const figures = screen.getAllByRole('figure');
    expect(figures.length).toBeGreaterThanOrEqual(2);
    for (const figure of figures) {
      expect(figure.className).toContain('print:break-inside-avoid');
    }
  });

  // CB-2: the aging chart is a figure too, so its title also stays with the bars
  it('keeps the aging chart title and chart on the same page', async () => {
    await showPlan();
    await userEvent.type(await screen.findByLabelText('Kaçıncı ay (bugün)'), '3');
    await userEvent.type(await screen.findByLabelText('Bugüne dek ödenen (TRY)'), '100');
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });
    const aging = screen
      .getAllByRole('figure')
      .filter((figure) => figure.querySelector('svg[aria-label^="Dilimlere göre"]') !== null);
    expect(aging.length).toBeGreaterThanOrEqual(1);
    for (const figure of screen.getAllByRole('figure')) {
      expect(figure.className).toContain('print:break-inside-avoid');
    }
  });
});
