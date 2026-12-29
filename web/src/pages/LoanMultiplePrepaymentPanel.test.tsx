import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import { installFakeServer, type FakeServer } from '../test/fakeServer';
import { scan } from '../test/axe';
import indexHtml from '../../index.html?raw';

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

async function replace(label: RegExp | string, text: string) {
  const field = await screen.findByLabelText(label);
  await userEvent.clear(field);
  await userEvent.type(field, text);
}

async function calculatePlan() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table');
}

async function calculatePrepayment() {
  await userEvent.click(await screen.findByRole('button', { name: 'Ek ödemeyi hesapla' }));
}

function lastBody(): Record<string, unknown> {
  const call = server.requests.filter((r) => r.url === '/api/loan/prepayment').at(-1);
  return call?.body as Record<string, unknown>;
}

async function addPayment() {
  await userEvent.click(screen.getByRole('button', { name: 'Ek ödeme ekle' }));
}

describe('Birden fazla ek ödeme (spec 0083, CB-5)', () => {
  it('starts with one row whose labels are the ones it always had, plus the add button', async () => {
    renderApp();
    await calculatePlan();

    expect(screen.getByLabelText('Ek ödeme ayı (ay sonu)')).toBeTruthy();
    expect(screen.getByLabelText('Ek ödeme tutarı (TRY)')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Ek ödeme ekle' })).toBeTruthy();
    expect(screen.queryByRole('button', { name: /ek ödemeyi sil/ })).toBeNull();
    expect(screen.queryByLabelText(/2\. ek ödeme/)).toBeNull();
  });

  it('sends one row as the single month and amount, and several as a list with no single fields', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme ayı (ay sonu)', '3');
    await replace('Ek ödeme tutarı (TRY)', '2.000,5');
    await calculatePrepayment();
    await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });
    expect(lastBody()).toMatchObject({ extraMonth: '3', extraTry: '2000.5' });
    expect(lastBody()).not.toHaveProperty('prepayments');

    await addPayment();
    await replace('2. ek ödeme ayı (ay sonu)', '6');
    await replace('2. ek ödeme tutarı (TRY)', '1500');
    await calculatePrepayment();
    await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });

    expect(lastBody()).toMatchObject({
      prepayments: [
        { month: '3', amount: '2000.5' },
        { month: '6', amount: '1500' },
      ],
      effect: 'shortenTerm',
    });
    expect(lastBody()).not.toHaveProperty('extraMonth');
    expect(lastBody()).not.toHaveProperty('extraTry');
  });

  it('numbers the later rows, removes any row and keeps what was typed in the others', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme ayı (ay sonu)', '3');
    await addPayment();
    await replace('2. ek ödeme ayı (ay sonu)', '6');
    await addPayment();
    await replace('3. ek ödeme ayı (ay sonu)', '9');
    expect(screen.getByLabelText('3. ek ödeme tutarı (TRY)')).toBeTruthy();

    await userEvent.click(screen.getByRole('button', { name: '2. ek ödemeyi sil' }));

    expect(screen.getByLabelText<HTMLInputElement>('Ek ödeme ayı (ay sonu)').value).toBe('3');
    expect(screen.getByLabelText<HTMLInputElement>('2. ek ödeme ayı (ay sonu)').value).toBe('9');
    expect(screen.queryByLabelText('3. ek ödeme ayı (ay sonu)')).toBeNull();

    await userEvent.click(screen.getByRole('button', { name: '2. ek ödemeyi sil' }));
    expect(screen.queryByRole('button', { name: /ek ödemeyi sil/ })).toBeNull();
  });

  it('writes a server error on the row it names and leaves the other rows alone', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme tutarı (TRY)', '100');
    await addPayment();
    await replace('2. ek ödeme ayı (ay sonu)', '99');
    await replace('2. ek ödeme tutarı (TRY)', '50');

    await calculatePrepayment();

    const field = await screen.findByLabelText('2. ek ödeme ayı (ay sonu)');
    expect(field.getAttribute('aria-invalid')).toBe('true');
    expect(screen.getByText(/bir öncekinden büyük olmalıdır/)).toBeTruthy();
    expect(screen.getByLabelText('Ek ödeme ayı (ay sonu)').getAttribute('aria-invalid')).not.toBe(
      'true',
    );
    expect(screen.queryByRole('table', { name: 'Ek ödemeli ödeme planı' })).toBeNull();
  });

  it('drops the old result as soon as a row is added, removed or edited', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme tutarı (TRY)', '100');
    await calculatePrepayment();
    await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });

    await addPayment();
    expect(screen.queryByRole('table', { name: 'Ek ödemeli ödeme planı' })).toBeNull();

    await replace('2. ek ödeme ayı (ay sonu)', '7');
    await replace('2. ek ödeme tutarı (TRY)', '50');
    await calculatePrepayment();
    await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });
    await replace('2. ek ödeme tutarı (TRY)', '60');
    expect(screen.queryByRole('table', { name: 'Ek ödemeli ödeme planı' })).toBeNull();
  });

  it('stops offering rows at sixty', async () => {
    renderApp();
    await calculatePlan();
    for (let i = 1; i < 60; i += 1) await addPayment();

    expect(screen.getByLabelText('60. ek ödeme tutarı (TRY)')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Ek ödeme ekle' })).toBeDisabled();
  });

  it('writes the pair of every row in the print summary once the result is shown, with the CSV button beside it', async () => {
    renderApp();
    await calculatePlan();
    await replace('Ek ödeme ayı (ay sonu)', '3');
    await replace('Ek ödeme tutarı (TRY)', '2000');
    await addPayment();
    await replace('2. ek ödeme ayı (ay sonu)', '6');
    await replace('2. ek ödeme tutarı (TRY)', '1500');
    await calculatePrepayment();
    await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });

    const section = screen
      .getByRole('heading', { level: 2, name: 'Ek ödeme simülasyonu' })
      .closest('section') as HTMLElement;
    const printed = within(section).getByRole('group', { name: 'Girdi özeti' });
    expect(printed.textContent).toBe(
      'Girdi özeti' +
        'Ek ödeme ayı (ay sonu)3' +
        'Ek ödeme tutarı (TRY)2.000,00' +
        '2. ek ödeme ayı (ay sonu)6' +
        '2. ek ödeme tutarı (TRY)1.500,00' +
        'Ek ödemenin etkisiSüreyi kısalt',
    );
    expect(within(section).getByRole('button', { name: /CSV/ })).toBeTruthy();
  });

  it('has no accessibility violation with several rows', async () => {
    // The document-level rules (title, language) would judge jsdom's empty document, so the shell of the real index.html is used (as in Accessibility.test.tsx).
    const shell = new DOMParser().parseFromString(indexHtml, 'text/html');
    document.documentElement.lang = shell.documentElement.lang;
    document.head.replaceChildren(
      ...Array.from(shell.head.children).map((node) => document.importNode(node, true)),
    );
    try {
      renderApp();
      await calculatePlan();
      await addPayment();
      await addPayment();

      expect(await scan()).toEqual([]);
    } finally {
      document.documentElement.removeAttribute('lang');
      document.head.replaceChildren();
    }
  });
});
