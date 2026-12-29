import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import { installFakeServer } from '../test/fakeServer';

beforeEach(() => {
  const server = installFakeServer();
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

async function retype(label: RegExp | string, value: string) {
  const field = await screen.findByLabelText(label);
  await userEvent.clear(field);
  await userEvent.type(field, value);
}

function pairs(group: HTMLElement): Record<string, string> {
  const result: Record<string, string> = {};
  for (const row of group.querySelectorAll('dl > div')) {
    result[row.querySelector('dt')?.textContent ?? ''] = row.querySelector('dd')?.textContent ?? '';
  }
  return result;
}

// Spec 0081: the printed summary says the rate as it was typed, not rounded to two decimals.
describe('Yazdırma özetinde oran yazıldığı gibi (spec 0081)', () => {
  it('prints a loan rate typed with three decimals in full', async () => {
    renderApp();
    await retype('Faiz oranı (%)', '12,345');
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table', { name: 'Ay ay ödeme planı' });

    const [group] = screen.getAllByRole('group', { name: 'Girdi özeti' });
    expect(pairs(group as HTMLElement)['Faiz oranı']).toBe('%12,345');
  });

  it('prints a late rate typed with three decimals in full', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table', { name: 'Ay ay ödeme planı' });
    await retype('Kaçıncı ay (bugün)', '4');
    await retype('Bugüne dek ödenen (TRY)', '250,75');
    await retype(/Gecikme faizi oranı/, '30,125');
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    const aging = screen.getByRole('heading', { name: 'Alacak yaşlandırması' }).closest('section');
    const group = within(aging as HTMLElement).getByRole('group', { name: 'Girdi özeti' });
    expect(pairs(group)['Gecikme faizi oranı']).toBe('%30,125');
  });
});
