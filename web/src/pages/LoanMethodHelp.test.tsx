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

function renderApp() {
  return render(
    <MemoryRouter initialEntries={['/borrowing']}>
      <App />
    </MemoryRouter>,
  );
}

// Spec 0056: the chosen repayment method is explained in one sentence under the choice.
describe('Borrowing: repayment method explained (spec 0056)', () => {
  it('describes the chosen method and follows the choice', async () => {
    renderApp();

    const group = await screen.findByRole('group', { name: 'Geri ödeme yöntemi' });
    expect(group).toHaveAccessibleDescription(/Her ay aynı tutar ödenir/);

    await userEvent.click(screen.getByLabelText('Eşit anapara'));
    expect(group).toHaveAccessibleDescription(/Anapara her ay eşit bölünür/);
    expect(group).not.toHaveAccessibleDescription(/Her ay aynı tutar ödenir/);

    await userEvent.click(screen.getByLabelText('Tek ödemeli'));
    expect(group).toHaveAccessibleDescription(
      /Faiz her ay ödenir; anapara vade sonunda tek seferde/,
    );
  });

  it('keeps the option names as they were', async () => {
    renderApp();

    await screen.findByRole('group', { name: 'Geri ödeme yöntemi' });
    expect(screen.getByLabelText('Eşit taksit')).toBeInTheDocument();
    expect(screen.getByLabelText('Eşit anapara')).toBeInTheDocument();
    expect(screen.getByLabelText('Tek ödemeli')).toBeInTheDocument();
  });

  it('does not rank the methods (spec 0002)', async () => {
    renderApp();

    const group = await screen.findByRole('group', { name: 'Geri ödeme yöntemi' });
    for (const label of ['Eşit taksit', 'Eşit anapara', 'Tek ödemeli']) {
      await userEvent.click(screen.getByLabelText(label));
      expect(group.getAttribute('aria-describedby')).toBeTruthy();
      const text =
        document.getElementById(group.getAttribute('aria-describedby') ?? '')?.textContent ?? '';
      expect(text).not.toMatch(/en (ucuz|iyi|kârlı|avantajlı)|tasarruf|kazanç/i);
    }
  });
});
