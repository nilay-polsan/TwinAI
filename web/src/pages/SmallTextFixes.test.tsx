import { fireEvent, render, screen } from '@testing-library/react';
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

function renderApp(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}

const LATE_RATE = 'Gecikme faizi oranı (%, isteğe bağlı)';

async function calculatePlan() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table', { name: 'Ay ay ödeme planı' });
}

describe('Küçük düzeltmeler (spec 0065)', () => {
  // CB-1: without a start date the late-interest hint keeps counting months, as before
  it('keeps the month-count late-interest hint when no start date was given', async () => {
    renderApp('/borrowing');
    await calculatePlan();

    const field = await screen.findByLabelText(LATE_RATE);

    expect(field).toHaveAccessibleDescription(/gecikmiş ay sayısıyla/);
    expect(field).not.toHaveAccessibleDescription(/takvime göre/);
  });

  // CB-1: with a start date the hint says the days are real calendar days, interest = days / 30 of a month's rate (BR-14, BR-16)
  it('says the late days are real calendar days (days / 30) when a start date was given', async () => {
    renderApp('/borrowing');
    fireEvent.change(await screen.findByLabelText('Başlangıç tarihi (isteğe bağlı)'), {
      target: { value: '2026-01-31' },
    });
    await calculatePlan();

    const field = await screen.findByLabelText(LATE_RATE);

    expect(field).toHaveAccessibleDescription(/takvime göre/);
    expect(field).toHaveAccessibleDescription(/gün \/ 30/);
    expect(field).not.toHaveAccessibleDescription(/gecikmiş ay sayısıyla/);
    expect(field).toHaveAccessibleDescription(/Boş bırakırsanız gecikme faizi hesaplanmaz/);
  });

  // CB-2: the simulation form fields share their rows, so a label that wraps cannot push one input lower than the others
  it('lays the simulation fields on shared rows (subgrid) from the sm breakpoint', async () => {
    renderApp('/');
    const inputs = [
      await screen.findByLabelText(/Başlangıç sandık gelir büyüklüğü/),
      screen.getByLabelText('Üye sayısı'),
      screen.getByLabelText(/Aylık aidat/),
      screen.getByLabelText(/Aidat artış oranı/),
    ];

    for (const input of inputs) {
      const root = input.closest('div');
      expect(root).toHaveClass('sm:row-span-3', 'sm:grid', 'sm:grid-rows-subgrid');
    }
  });

  // CB-3: the sticky top bar is opaque on a phone, so the page title behind it cannot show through
  it('uses the opaque-on-phone glass bar for the sticky top bar', async () => {
    renderApp('/');
    await screen.findByRole('button', { name: 'Çıkış' });

    const bar = document.querySelector('header.sticky');

    expect(bar).not.toBeNull();
    expect(bar).toHaveClass('glass-bar', 'sticky');
    expect(bar).not.toHaveClass('glass');
  });
});
