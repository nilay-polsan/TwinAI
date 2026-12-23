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

function renderApp(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}

async function replace(label: RegExp | string, text: string) {
  const field = await screen.findByLabelText(label);
  await userEvent.clear(field);
  await userEvent.type(field, text);
}

function lastBody(url: string): Record<string, string> {
  return server.requests.filter((r) => r.url === url).at(-1)?.body as Record<string, string>;
}

// Spec 0048: a typed "10.000" is ten thousand, and the page shows what it read.
describe('Para girişi: binlik nokta ve okunan değer (spec 0048)', () => {
  it('Borçlanma: "10.000" goes out as 10000 and the reading says 10.000,00 TRY', async () => {
    renderApp('/borrowing');
    await replace(/Anapara/, '10.000');

    expect(screen.getByText('Okunan değer: 10.000,00 TRY')).toBeTruthy();
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');
    expect(lastBody('/api/loan/schedule')['principalTry']).toBe('10000');
  });

  it('Borçlanma: the reading follows what is typed and is empty when the text is not a number', async () => {
    renderApp('/borrowing');
    await replace(/Anapara/, '1.234.567,5');
    expect(screen.getByText('Okunan değer: 1.234.567,50 TRY')).toBeTruthy();

    await replace(/Anapara/, 'abc');
    expect(screen.queryByText(/Okunan değer/)).toBeNull();

    await replace(/Anapara/, '12,5');
    expect(screen.getByText('Okunan değer: 12,50 TRY')).toBeTruthy();
  });

  it('Borçlanma: the reading sits in a polite live region tied to nothing else, and the hint names the dot rule', async () => {
    renderApp('/borrowing');
    await replace(/Anapara/, '10.000');
    const reading = screen.getByText('Okunan değer: 10.000,00 TRY');
    expect(reading.getAttribute('aria-live')).toBe('polite');
    expect(
      screen.getAllByText(/Binlik ayırıcı nokta kullanabilirsiniz; ondalık için virgül\./).length,
    ).toBeGreaterThan(0);
  });

  it('Borçlanma: rate, term and the other non-money fields still read as before (no reading line)', async () => {
    renderApp('/borrowing');
    await replace(/Faiz oranı/, '2,5');
    await replace(/Vade/, '12');
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');
    const body = lastBody('/api/loan/schedule');
    expect(body['rate']).toBe('0.025');
    expect(body['termMonths']).toBe('12');
    // a reading line exists only on the two money fields on screen (principal, paid so far), never on rate or term
    expect(screen.getAllByText(/Okunan değer/)).toHaveLength(2);
    expect(screen.getByLabelText(/Faiz oranı/).parentElement?.textContent).not.toMatch(
      /Okunan değer/,
    );
    expect(screen.getByLabelText(/Vade/).parentElement?.textContent).not.toMatch(/Okunan değer/);
  });

  it('Yaşlandırma: "Bugüne dek ödenen" reads a dotted amount and shows the reading', async () => {
    renderApp('/borrowing');
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');

    await replace('Bugüne dek ödenen (TRY)', '2.500');
    expect(screen.getByText('Okunan değer: 2.500,00 TRY')).toBeTruthy();
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findAllByRole('table');
    expect(lastBody('/api/loan/aging')['paidTry']).toBe('2500');
  });

  it('Simülasyon: initial fund and monthly dues read dotted amounts; the member count stays as typed', async () => {
    renderApp('/');
    await screen.findByRole('heading', { name: 'Finansal Simülasyon' });
    await replace('Başlangıç sandık gelir büyüklüğü (TRY)', '100.000.000');
    await replace('Aylık aidat (TRY)', '1.250,75');
    await replace('Üye sayısı', '50000');

    expect(screen.getByText('Okunan değer: 100.000.000,00 TRY')).toBeTruthy();
    expect(screen.getByText('Okunan değer: 1.250,75 TRY')).toBeTruthy();
    await userEvent.click(screen.getByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');
    expect(lastBody('/api/simulate')).toMatchObject({
      initialFundTry: '100000000',
      monthlyDuesTry: '1250.75',
      memberCount: '50000',
    });
  });
});
