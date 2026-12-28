import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import { LOAN_FORM_KEY } from '../lib/loanFormMemory';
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

function renderApp(path = '/borrowing') {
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

async function goTo(link: string) {
  const nav = await screen.findByRole('navigation', { name: 'Ana menü' });
  await userEvent.click(within(nav).getByRole('link', { name: link }));
}

describe('Borçlanma girdileri oturum boyunca hatırlanır (spec 0063)', () => {
  // CB-2: the confirmed gap: values were lost when leaving the screen and coming back.
  it('keeps what was typed when the user visits another screen and comes back', async () => {
    renderApp();
    await replace('Anapara (TRY)', '25000');
    await replace('Faiz oranı (%)', '3');
    await replace('Vade (ay)', '24');
    await userEvent.click(screen.getByRole('radio', { name: 'Basit' }));

    await goTo('Finansal Simülasyon');
    await screen.findByRole('heading', { level: 1, name: /Finansal Simülasyon|Aidat|Sandık/i });
    await goTo('Borçlanma');

    expect(await screen.findByLabelText('Anapara (TRY)')).toHaveValue('25000');
    expect(screen.getByLabelText('Faiz oranı (%)')).toHaveValue('3');
    expect(screen.getByLabelText('Vade (ay)')).toHaveValue('24');
    expect(screen.getByRole('radio', { name: 'Basit' })).toBeChecked();
  });

  it('restores the form after a fresh start of the screen in the same tab', async () => {
    const first = renderApp();
    await replace('Anapara (TRY)', '31000');
    first.unmount();

    renderApp();

    expect(await screen.findByLabelText('Anapara (TRY)')).toHaveValue('31000');
  });

  it('shows the reference values when nothing was saved', async () => {
    renderApp();

    expect(await screen.findByLabelText('Anapara (TRY)')).toHaveValue('10000');
    expect(screen.getByLabelText('Faiz oranı (%)')).toHaveValue('2');
    expect(screen.getByLabelText('Vade (ay)')).toHaveValue('12');
  });

  // CB-2: only the fields; the answer is never kept.
  it('does not bring back a result, only the fields', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');

    await goTo('Finansal Simülasyon');
    await goTo('Borçlanma');

    await screen.findByLabelText('Anapara (TRY)');
    expect(screen.queryByRole('table')).toBeNull();
  });

  // CB-3
  it('starts from the reference values when the stored data is damaged', async () => {
    sessionStorage.setItem(LOAN_FORM_KEY, '{oops');

    renderApp();

    expect(await screen.findByLabelText('Anapara (TRY)')).toHaveValue('10000');
  });

  it('keeps working when the browser refuses any storage', async () => {
    const boom = () => {
      throw new DOMException('denied', 'SecurityError');
    };
    vi.spyOn(Storage.prototype, 'getItem').mockImplementation(boom);
    vi.spyOn(Storage.prototype, 'setItem').mockImplementation(boom);

    renderApp();
    await replace('Anapara (TRY)', '12345');
    await userEvent.click(screen.getByRole('button', { name: 'Hesapla' }));

    expect(await screen.findByRole('table')).toBeTruthy();
  });

  // CB-4: the saved form is cleared on sign-out, and nothing is sent to the server because of it
  it('forgets the form when the user signs out', async () => {
    renderApp();
    await replace('Anapara (TRY)', '77777');
    expect(sessionStorage.getItem(LOAN_FORM_KEY)).not.toBeNull();

    await userEvent.click(await screen.findByRole('button', { name: 'Çıkış' }));

    await screen.findByRole('button', { name: /Giriş/i });
    expect(sessionStorage.getItem(LOAN_FORM_KEY)).toBeNull();
  });

  it('sends nothing extra to the server for the memory', async () => {
    renderApp();
    await replace('Anapara (TRY)', '55555');

    expect(server.requests.filter((r) => r.url.includes('form'))).toEqual([]);
    expect(
      server.requests.every((r) => !JSON.stringify(r.body ?? '').includes('twin.loan.form')),
    ).toBe(true);
  });
});

describe('Kayıtlı form oturumla birlikte gider (spec 0067)', () => {
  // CB-1: the session ends on the server side (401), not by the Çıkış button.
  it('clears the remembered form when a request is answered with 401', async () => {
    renderApp();
    await replace('Anapara (TRY)', '88888');
    expect(sessionStorage.getItem(LOAN_FORM_KEY)).not.toBeNull();

    server.signedIn = false;
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));

    expect(await screen.findByRole('heading', { name: 'Giriş' })).toBeInTheDocument();
    expect(sessionStorage.getItem(LOAN_FORM_KEY)).toBeNull();
  });

  // CB-2: someone else signs in on the same tab.
  it('clears a remembered form when a sign-in succeeds', async () => {
    server.signedIn = false;
    renderApp('/');
    const username = await screen.findByLabelText('Kullanıcı adı');
    // The start-up check (/api/auth/me) answers 401 and clears; the form is put back afterwards.
    sessionStorage.setItem(
      LOAN_FORM_KEY,
      JSON.stringify({
        v: 1,
        form: {
          principal: '99999',
          rate: '2',
          period: 'monthly',
          term: '12',
          method: 'annuity',
          interestKind: 'compound',
          startDate: '',
        },
      }),
    );

    await userEvent.type(username, 'admin');
    await userEvent.type(screen.getByLabelText('Parola'), 'secret{Enter}');

    await waitFor(() => {
      expect(sessionStorage.getItem(LOAN_FORM_KEY)).toBeNull();
    });
  });

  // CB-3: a wrong password does not destroy the form.
  it('keeps the remembered form when the sign-in fails', async () => {
    server.signedIn = false;
    renderApp('/');
    const username = await screen.findByLabelText('Kullanıcı adı');
    sessionStorage.setItem(LOAN_FORM_KEY, '{"v":1,"form":{}}');

    await userEvent.type(username, 'admin');
    await userEvent.type(screen.getByLabelText('Parola'), 'yanlis{Enter}');

    await screen.findByRole('alert');
    expect(sessionStorage.getItem(LOAN_FORM_KEY)).toBe('{"v":1,"form":{}}');
  });

  // CB-2: the page refresh with a live session is not a sign-in.
  it('keeps the form when the page is reopened with a live session', async () => {
    const first = renderApp();
    await replace('Anapara (TRY)', '44444');
    first.unmount();

    renderApp();

    expect(await screen.findByLabelText('Anapara (TRY)')).toHaveValue('44444');
  });
});
