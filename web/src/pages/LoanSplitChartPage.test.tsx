import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import { installFakeServer } from '../test/fakeServer';

// Spec 0079 on the Borçlanma screen: the interest and principal shares chart sits under the remaining-debt chart of spec 0045, both from the
// rows of the plan on screen, and goes when that plan goes.
beforeEach(() => {
  installFakeServer().signedIn = true;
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

async function replace(label: RegExp, text: string) {
  const field = await screen.findByLabelText(label);
  await userEvent.clear(field);
  await userEvent.type(field, text);
}

async function calculate() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
}

describe('Faiz ve anapara payı grafiği, Borçlanma ekranında (spec 0079)', () => {
  it('shows no chart before a plan is calculated', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Hesapla' });

    expect(screen.queryByRole('img', { name: /faiz ve anapara payı/ })).toBeNull();
  });

  it('draws both charts from the plan on screen, the remaining-debt chart unchanged', async () => {
    renderApp();
    await replace(/Vade/, '12');
    await calculate();

    const split = await screen.findByRole('img', { name: /faiz ve anapara payı/ });
    const balance = await screen.findByRole('img', { name: /Kalan borç/ });
    expect(split).not.toBe(balance);
    // the remaining-debt chart is the one of spec 0045: one line point per month
    expect(balance.querySelector('polyline[data-series="balance"]')).not.toBeNull();
    // the shares chart: the interest area has a point per month between its two base-line points
    const interest = split.querySelector('polygon[data-area="interest"]');
    expect(interest?.getAttribute('points')?.trim().split(/\s+/)).toHaveLength(12 + 2);
    expect(screen.getByText('Aylık ödemenin dağılımı (TRY)')).toBeTruthy();
  });

  it('draws a one-month plan as a single stacked column', async () => {
    renderApp();
    await replace(/Vade/, '1');
    await calculate();

    const split = await screen.findByRole('img', { name: /faiz ve anapara payı/ });
    expect(split.querySelector('rect[data-bar="interest"]')).not.toBeNull();
    expect(split.querySelector('polygon')).toBeNull();
  });

  it('goes away with the plan when an input is changed', async () => {
    renderApp();
    await calculate();
    await screen.findByRole('img', { name: /faiz ve anapara payı/ });

    await userEvent.type(await screen.findByLabelText('Anapara (TRY)'), '1');

    await waitFor(() => {
      expect(screen.queryByRole('img', { name: /faiz ve anapara payı/ })).toBeNull();
    });
  });
});
