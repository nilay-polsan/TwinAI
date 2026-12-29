import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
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

async function retype(label: RegExp | string, value: string) {
  const field = await screen.findByLabelText(label);
  await userEvent.clear(field);
  await userEvent.type(field, value);
}

/** The summary blocks of the page, by their group name; each one is a `dl` of label and value pairs. */
function summaries() {
  return screen.queryAllByRole('group', { name: 'Girdi özeti' });
}

function pairs(group: HTMLElement): Record<string, string> {
  const result: Record<string, string> = {};
  for (const row of group.querySelectorAll('dl > div')) {
    result[row.querySelector('dt')?.textContent ?? ''] = row.querySelector('dd')?.textContent ?? '';
  }
  return result;
}

// CB-1 (spec 0080): the printout says what the plan was computed for; on screen the block is not there to see.
describe('Yazdırmada girdi özeti (spec 0080)', () => {
  it('has no summary until a plan is on screen', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Hesapla' });
    expect(summaries()).toHaveLength(0);
  });

  it('prints the reference loan: principal, rate, period, term, method and kind', async () => {
    renderApp();
    await calculatePlan();

    const [group, ...others] = summaries();
    expect(others).toHaveLength(0);
    expect(group).toHaveClass('hidden', 'print:block');
    expect(pairs(group as HTMLElement)).toEqual({
      'Anapara (TRY)': '10.000,00',
      'Faiz oranı': '%2,00',
      'Faiz dönemi': 'Aylık',
      'Vade (ay)': '12',
      'Geri ödeme yöntemi': 'Eşit taksit',
      'Faiz türü': 'Bileşik',
    });
  });

  it('is a labelled group of a definition list, in text no lighter than slate-700', async () => {
    renderApp();
    await calculatePlan();

    const [group] = summaries();
    expect(group?.querySelector('dl')).not.toBeNull();
    expect(group?.className).toMatch(/\btext-slate-(700|800|900)\b/);
    expect(group?.className).not.toMatch(/\btext-slate-[1-6]00\b/);
    expect(document.querySelectorAll('style')).toHaveLength(0);
  });

  it('prints what was sent, not what was typed first: another loan, simple interest, annual rate, start date', async () => {
    renderApp();
    await retype('Anapara (TRY)', '25000,5');
    await retype('Faiz oranı (%)', '12,5');
    await retype('Vade (ay)', '24');
    await userEvent.click(screen.getByRole('radio', { name: 'Yıllık' }));
    await userEvent.click(screen.getByRole('radio', { name: 'Eşit anapara' }));
    await userEvent.click(screen.getByRole('radio', { name: 'Basit' }));
    fireEvent.change(screen.getByLabelText('Başlangıç tarihi (isteğe bağlı)'), {
      target: { value: '2026-03-15' },
    });
    await calculatePlan();

    const body = server.requests.filter((r) => r.url === '/api/loan/schedule').at(-1)
      ?.body as Record<string, string>;
    expect(body.principalTry).toBe('25000.5');
    const [group] = summaries();
    expect(pairs(group as HTMLElement)).toEqual({
      'Anapara (TRY)': '25.000,50',
      'Faiz oranı': '%12,50',
      'Faiz dönemi': 'Yıllık (nominal)',
      'Vade (ay)': '24',
      'Geri ödeme yöntemi': 'Eşit anapara',
      'Faiz türü': 'Basit',
      'Başlangıç tarihi': '15.03.2026',
    });
  });

  it('drops the summary again when the form changes and the plan is gone', async () => {
    renderApp();
    await calculatePlan();
    expect(summaries()).toHaveLength(1);

    await userEvent.type(await screen.findByLabelText('Anapara (TRY)'), '1');

    await waitFor(() => {
      expect(summaries()).toHaveLength(0);
    });
  });
});

describe('Yaşlandırma girdi özeti (spec 0080, CB-2)', () => {
  it('prints the month and the amount paid, and no late rate when none was sent', async () => {
    renderApp();
    await calculatePlan();
    await retype('Kaçıncı ay (bugün)', '3');
    await retype('Bugüne dek ödenen (TRY)', '100');
    expect(summaries()).toHaveLength(1);

    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    expect(summaries()).toHaveLength(2);
    const aging = within(
      screen
        .getByRole('heading', { name: 'Alacak yaşlandırması' })
        .closest('section') as HTMLElement,
    ).getByRole('group', { name: 'Girdi özeti' });
    expect(aging).toHaveClass('hidden', 'print:block');
    expect(pairs(aging)).toEqual({
      'Kaçıncı ay (bugün)': '3',
      'Bugüne dek ödenen (TRY)': '100,00',
    });
  });

  it('prints the late rate and its period when one was sent', async () => {
    renderApp();
    await calculatePlan();
    await retype('Kaçıncı ay (bugün)', '4');
    await retype('Bugüne dek ödenen (TRY)', '250,75');
    await retype(/Gecikme faizi oranı/, '30');
    const aging = screen.getByRole('heading', { name: 'Alacak yaşlandırması' }).closest('section');
    await userEvent.click(within(aging as HTMLElement).getByRole('radio', { name: 'Yıllık' }));
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    const group = within(aging as HTMLElement).getByRole('group', { name: 'Girdi özeti' });
    expect(pairs(group)).toEqual({
      'Kaçıncı ay (bugün)': '4',
      'Bugüne dek ödenen (TRY)': '250,75',
      'Gecikme faizi oranı': '%30,00',
      'Gecikme faizi dönemi': 'Yıllık',
    });
  });

  it('asks for the date, not the month, when the loan has a start date', async () => {
    renderApp();
    fireEvent.change(await screen.findByLabelText('Başlangıç tarihi (isteğe bağlı)'), {
      target: { value: '2026-01-31' },
    });
    await calculatePlan();
    fireEvent.change(await screen.findByLabelText('Bugünün tarihi'), {
      target: { value: '2026-04-10' },
    });
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    const aging = screen.getByRole('heading', { name: 'Alacak yaşlandırması' }).closest('section');
    const group = within(aging as HTMLElement).getByRole('group', { name: 'Girdi özeti' });
    expect(pairs(group)).toEqual({
      'Bugünün tarihi': '10.04.2026',
      'Bugüne dek ödenen (TRY)': '0,00',
    });
  });

  it('drops the aging summary when the amount paid is edited and the aging is gone', async () => {
    renderApp();
    await calculatePlan();
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });
    expect(summaries()).toHaveLength(2);

    await userEvent.type(screen.getByLabelText('Bugüne dek ödenen (TRY)'), '5');

    await waitFor(() => {
      expect(summaries()).toHaveLength(1);
    });
  });
});

describe('Ek ödeme girdi özeti (spec 0080, CB-3)', () => {
  it('prints the month, the amount and the effect that were asked', async () => {
    renderApp();
    await calculatePlan();
    await retype('Ek ödeme ayı (ay sonu)', '6');
    await retype('Ek ödeme tutarı (TRY)', '2000,5');
    await userEvent.click(screen.getByRole('radio', { name: 'Taksiti düşür' }));
    await userEvent.click(screen.getByRole('button', { name: 'Ek ödemeyi hesapla' }));
    await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });

    const section = screen
      .getByRole('heading', { name: 'Ek ödeme simülasyonu' })
      .closest('section');
    const group = within(section as HTMLElement).getByRole('group', { name: 'Girdi özeti' });
    expect(group).toHaveClass('hidden', 'print:block');
    expect(pairs(group)).toEqual({
      'Ek ödeme ayı (ay sonu)': '6',
      'Ek ödeme tutarı (TRY)': '2.000,50',
      'Ek ödemenin etkisi': 'Taksiti düşür',
    });
  });

  it('has no prepayment summary before an extra payment is calculated', async () => {
    renderApp();
    await calculatePlan();
    const section = screen
      .getByRole('heading', { name: 'Ek ödeme simülasyonu' })
      .closest('section');
    expect(within(section as HTMLElement).queryByRole('group', { name: 'Girdi özeti' })).toBeNull();
  });
});
