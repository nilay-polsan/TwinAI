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

async function compare() {
  await userEvent.click(await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' }));
  await screen.findByRole('table', { name: 'Yöntem karşılaştırması' });
}

const SIMPLE_NOTE =
  /Basit faizde eşit taksit ve eşit anapara aynı planı verir; tablodaki bu iki satır bu yüzden aynıdır/;

describe('Karşılaştırmada faiz türü etiketi ve notu (spec 0061)', () => {
  // CB-1, CB-2: compound names its kind and carries no simple-interest sentence
  it('names the compound kind and has no note about equal methods', async () => {
    renderApp();
    await compare();

    expect(screen.getByText('Faiz türü: Bileşik')).toBeTruthy();
    expect(screen.queryByText(SIMPLE_NOTE)).toBeNull();
  });

  // CB-1, CB-2: simple names its kind and explains why two rows are the same
  it('names the simple kind and explains why equal instalment and equal principal match', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Basit' }));
    await compare();

    expect(screen.getByText('Faiz türü: Basit')).toBeTruthy();
    expect(screen.getByText(SIMPLE_NOTE)).toBeTruthy();
    expect(screen.queryByText(/en iyi|en kötü|önerilen|tavsiye|en ucuz/i)).toBeNull();
  });

  // CB-1: the label belongs to the shown result, so it is not there before a comparison is made
  it('shows no kind label before the comparison is asked for', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' });

    expect(screen.queryByText(/^Faiz türü: /)).toBeNull();
  });

  // CB-1: changing the kind after a comparison removes the result, so a label can never name a kind the table was not computed with
  it('drops the label and the table when the kind is changed after comparing', async () => {
    renderApp();
    await compare();
    expect(screen.getByText('Faiz türü: Bileşik')).toBeTruthy();

    await userEvent.click(screen.getByRole('radio', { name: 'Basit' }));

    expect(screen.queryByText(/^Faiz türü: /)).toBeNull();
    expect(screen.queryByRole('table', { name: 'Yöntem karşılaştırması' })).toBeNull();
  });
});
