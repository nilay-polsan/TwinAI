import { fireEvent, render, screen, within } from '@testing-library/react';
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

async function setDate(label: RegExp | string, value: string) {
  fireEvent.change(await screen.findByLabelText(label), { target: { value } });
}

async function calculatePlan() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table', { name: 'Ay ay ödeme planı' });
}

function lastBody(url: string): Record<string, string> {
  const call = server.requests.filter((r) => r.url === url).at(-1);
  return call?.body as Record<string, string>;
}

// CB-5 (spec 0054): the start date is optional; without it the screen is what it was.
describe('Takvim tarihleri (spec 0054)', () => {
  it('offers an optional start date, empty at first, and sends none when it is empty', async () => {
    renderApp();
    const field = await screen.findByLabelText('Başlangıç tarihi (isteğe bağlı)');

    expect((field as HTMLInputElement).value).toBe('');
    expect((field as HTMLInputElement).type).toBe('date');
    await calculatePlan();

    expect(Object.keys(lastBody('/api/loan/schedule'))).not.toContain('startDate');
    expect(screen.queryByRole('columnheader', { name: 'Vade tarihi' })).toBeNull();
    // The aging below still asks for a month, as before.
    expect(screen.getByLabelText('Kaçıncı ay (bugün)')).toBeTruthy();
    expect(screen.queryByLabelText('Bugünün tarihi')).toBeNull();
  });

  it('sends the start date as typed and shows a due date column in the plan', async () => {
    renderApp();
    await setDate('Başlangıç tarihi (isteğe bağlı)', '2026-01-31');
    await calculatePlan();

    expect(lastBody('/api/loan/schedule')['startDate']).toBe('2026-01-31');
    const table = screen.getByRole('table', { name: 'Ay ay ödeme planı' });
    const headers = within(table)
      .getAllByRole('columnheader')
      .map((h) => h.textContent);
    expect(headers.slice(0, 3)).toEqual(['Ay', 'Vade tarihi', 'Taksit (TRY)']);
    // The server's "2026-02-28" is shown as "28.02.2026": rearranged text, no date object.
    expect(within(table).getAllByRole('row')[1]?.textContent).toContain('28.02.2026');
  });

  it('keeps the sent figures and the order of the other columns', async () => {
    renderApp();
    await setDate('Başlangıç tarihi (isteğe bağlı)', '2026-01-31');
    await calculatePlan();

    const row = within(screen.getByRole('table', { name: 'Ay ay ödeme planı' })).getAllByRole(
      'row',
    )[1];
    const cells = within(row as HTMLElement)
      .getAllByRole('cell')
      .map((c) => c.textContent);
    expect(cells).toEqual(['28.02.2026', '845,60', '200,00', '645,60', '11.000,00']);
  });

  it('removes the result when the start date changes, like any other field', async () => {
    renderApp();
    await calculatePlan();

    await setDate('Başlangıç tarihi (isteğe bağlı)', '2026-03-31');

    expect(screen.queryByRole('table', { name: 'Ay ay ödeme planı' })).toBeNull();
  });

  // The aging: with a start date the day "today" replaces the month.
  it('asks for the day today, not the month, once a start date is set, and sends the dates', async () => {
    renderApp();
    await setDate('Başlangıç tarihi (isteğe bağlı)', '2026-01-31');
    await calculatePlan();

    expect(screen.queryByLabelText('Kaçıncı ay (bugün)')).toBeNull();
    await setDate('Bugünün tarihi', '2026-04-30');
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    const body = lastBody('/api/loan/aging');
    expect(body['startDate']).toBe('2026-01-31');
    expect(body['asOfDate']).toBe('2026-04-30');
    expect(Object.keys(body)).not.toContain('asOfMonth');
    expect(screen.getByText(/gerçek takvim günüdür/)).toBeTruthy();
  });

  it('keeps the month request exactly as before when there is no start date', async () => {
    renderApp();
    await calculatePlan();
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    const body = lastBody('/api/loan/aging');
    expect(body['asOfMonth']).toBe('6');
    expect(Object.keys(body)).not.toContain('asOfDate');
    expect(Object.keys(body)).not.toContain('startDate');
    expect(screen.getByText(/Her ay 30 gün sayılır/)).toBeTruthy();
  });

  it("shows the server's message under the date it is about", async () => {
    renderApp();
    await setDate('Başlangıç tarihi (isteğe bağlı)', '2026-01-31');
    await calculatePlan();
    await setDate('Bugünün tarihi', '2020-01-01');
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));

    const field = await screen.findByLabelText('Bugünün tarihi');
    expect(field.getAttribute('aria-invalid')).toBe('true');
    expect(await screen.findByText(/başlangıç tarihinden önce olmamalıdır/)).toBeTruthy();
  });

  it('removes the aging when the day today is edited, and frees the button', async () => {
    renderApp();
    await setDate('Başlangıç tarihi (isteğe bağlı)', '2026-01-31');
    await calculatePlan();
    await setDate('Bugünün tarihi', '2026-04-30');
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    await setDate('Bugünün tarihi', '2026-05-31');

    expect(screen.queryByRole('table', { name: 'Gecikme dilimleri' })).toBeNull();
  });
});
