import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from './App';
import { installFakeServer, type FakeServer } from './test/fakeServer';

let server: FakeServer;

beforeEach(() => {
  server = installFakeServer();
});

afterEach(() => {
  vi.unstubAllGlobals();
});

function renderApp(path = '/') {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}

async function signIn(user: ReturnType<typeof userEvent.setup>, password = 'secret') {
  await user.type(await screen.findByLabelText('Kullanıcı adı'), 'admin');
  await user.type(screen.getByLabelText('Parola'), password);
  await user.click(screen.getByRole('button', { name: 'Giriş yap' }));
}

async function openSimulation(user: ReturnType<typeof userEvent.setup>) {
  renderApp();
  await signIn(user);
  await screen.findByRole('heading', { name: 'Finansal Simülasyon' });
}

describe('sign-in (AC-1, AC-2, AC-3)', () => {
  it('sends an anonymous visitor to the login screen and shows no data (AC-1)', async () => {
    renderApp('/');

    expect(await screen.findByRole('heading', { name: 'Giriş' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Finansal Simülasyon' })).not.toBeInTheDocument();
    expect(screen.queryByText('Kayıtlı senaryolar')).not.toBeInTheDocument();
  });

  it('opens the simulation screen after a correct sign-in (AC-2)', async () => {
    const user = userEvent.setup();
    renderApp();
    await signIn(user);

    expect(await screen.findByRole('heading', { name: 'Finansal Simülasyon' })).toBeInTheDocument();
  });

  it('rejects wrong credentials without saying which part was wrong (AC-2)', async () => {
    const user = userEvent.setup();
    renderApp();
    await signIn(user, 'wrong');

    expect(await screen.findByRole('alert')).toHaveTextContent('Kullanıcı adı veya parola hatalı.');
    expect(screen.queryByRole('heading', { name: 'Finansal Simülasyon' })).not.toBeInTheDocument();
  });

  it('returns to the login screen after sign-out and keeps protected content away (AC-3)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);

    await user.click(screen.getByRole('button', { name: 'Çıkış' }));

    expect(await screen.findByRole('heading', { name: 'Giriş' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Finansal Simülasyon' })).not.toBeInTheDocument();
  });

  it('returns to the login screen when the session ends while working (AC-1)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);
    server.expireSession = true;

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));

    expect(await screen.findByRole('heading', { name: 'Giriş' })).toBeInTheDocument();
  });

  it('shows the signed-in user and only the working menu item', async () => {
    const user = userEvent.setup();
    await openSimulation(user);

    const nav = screen.getByRole('navigation', { name: 'Ana menü' });
    // Spec 0045 CB-1 adds the Borçlanma entry: the menu holds exactly these two working items and no dead one.
    expect(
      within(nav)
        .getAllByRole('link')
        .map((l) => l.textContent),
    ).toEqual(['Finansal Simülasyon', 'Borçlanma']);
    expect(within(nav).getByRole('link', { name: 'Finansal Simülasyon' })).toHaveAttribute(
      'aria-current',
      'page',
    );
    expect(within(nav).getByRole('link', { name: 'Borçlanma' })).not.toHaveAttribute(
      'aria-current',
    );
    expect(screen.getByText('admin')).toBeInTheDocument();
  });

  it('keeps the menu link before the sign-out button in the tab order, with a visible focus ring (spec 0004 AC-10)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);

    const nav = screen.getByRole('navigation', { name: 'Ana menü' });
    const link = within(nav).getByRole('link', { name: 'Finansal Simülasyon' });
    const signOut = screen.getByRole('button', { name: 'Çıkış' });

    await user.tab();
    expect(link).toHaveFocus();
    // Spec 0045: the Borçlanma entry follows the first one; the sign-out button still comes after every menu link.
    await user.tab();
    expect(within(nav).getByRole('link', { name: 'Borçlanma' })).toHaveFocus();
    await user.tab();
    expect(signOut).toHaveFocus();
    expect(link.className).toContain('focus-visible:outline-2');
    expect(signOut.className).toContain('focus-visible:outline-2');
  });
});

describe('simulation screen (AC-4, AC-7, AC-9, AC-12)', () => {
  it('opens pre-filled with the reference case and the sample-data labels, before any calculation (AC-4, AC-9)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);

    expect(screen.getByLabelText('Başlangıç sandık gelir büyüklüğü (TRY)')).toHaveValue(
      '100000000',
    );
    expect(screen.getByLabelText('Üye sayısı')).toHaveValue('50000');
    expect(screen.getByLabelText('Aylık aidat (TRY)')).toHaveValue('200');
    expect(screen.getByLabelText('Aidat artış oranı (%)')).toHaveValue('20');
    expect(screen.getAllByText('ÖRNEK VERİ').length).toBeGreaterThan(0);
    expect(screen.getAllByText('varsayıma dayalı projeksiyon').length).toBeGreaterThan(0);
    expect(screen.getByText(/Henüz sonuç yok/)).toBeInTheDocument();
  });

  it('shows base, scenario and difference for years 1, 3 and 5 exactly as the server returned them (AC-4)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));

    const table = await screen.findByRole('table');
    const rows = within(table).getAllByRole('row').slice(1);
    const text = rows.map((row) => Array.from(row.children).map((c) => c.textContent));
    expect(text).toEqual([
      ['1. yıl', '220.000.000,00', '244.000.000,00', '24.000.000,00'],
      ['3. yıl', '460.000.000,00', '532.000.000,00', '72.000.000,00'],
      ['5. yıl', '700.000.000,00', '820.000.000,00', '120.000.000,00'],
    ]);
    expect(screen.getAllByText('ÖRNEK VERİ').length).toBeGreaterThanOrEqual(2);
    expect(screen.getAllByText('varsayıma dayalı projeksiyon').length).toBeGreaterThanOrEqual(2);
  });

  it('puts the results table in a named, keyboard-focusable scroll region (spec 0004 AC-4)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));

    const region = await screen.findByRole('region', {
      name: 'Sonuç tablosu (yatay kaydırılabilir)',
    });
    expect(region).toHaveAttribute('tabindex', '0');
    expect(within(region).getByRole('table')).toBeInTheDocument();
    expect(region.className).toContain('overflow-x-auto');
    expect(region.className).toContain('focus-visible:outline-2');
  });

  it('sends the typed values as invariant text with the rate as a ratio', async () => {
    const user = userEvent.setup();
    await openSimulation(user);
    await user.clear(screen.getByLabelText('Aylık aidat (TRY)'));
    await user.type(screen.getByLabelText('Aylık aidat (TRY)'), '199,99');
    await user.clear(screen.getByLabelText('Aidat artış oranı (%)'));
    await user.type(screen.getByLabelText('Aidat artış oranı (%)'), '12,5');

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');

    const call = server.requests.filter((r) => r.url === '/api/simulate').at(-1);
    expect(call?.body).toEqual({
      initialFundTry: '100000000',
      memberCount: '50000',
      monthlyDuesTry: '199.99',
      duesIncreaseRate: '0.125',
    });
  });

  it('shows the server error next to the field, ties it to the input and shows no result (AC-7)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);
    await user.clear(screen.getByLabelText('Üye sayısı'));
    await user.type(screen.getByLabelText('Üye sayısı'), '-1');

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));

    const message = await screen.findByText('Üye sayısı 0 ile 10.000.000 arasında olmalıdır.');
    const input = screen.getByLabelText('Üye sayısı');
    expect(input).toHaveAttribute('aria-invalid', 'true');
    expect(input.getAttribute('aria-describedby')).toContain(message.id);
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('shows "calculating" while waiting for the server (AC-12)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);
    let release: () => void = () => undefined;
    server.gate = new Promise<void>((resolve) => {
      release = resolve;
    });

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Hesaplanıyor…');
    expect(screen.getByRole('button', { name: 'Hesaplanıyor…' })).toBeDisabled();
    release();
    expect(await screen.findByRole('table')).toBeInTheDocument();
  });

  it('reports an unreachable server in Turkish and keeps the typed inputs (AC-12)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);
    await user.clear(screen.getByLabelText('Üye sayısı'));
    await user.type(screen.getByLabelText('Üye sayısı'), '777');
    server.offline = true;

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Sunucuya ulaşılamadı');
    expect(screen.getByLabelText('Üye sayısı')).toHaveValue('777');
  });

  it('hides a result as soon as an input no longer matches it, so nothing stale can be saved', async () => {
    const user = userEvent.setup();
    await openSimulation(user);
    await user.click(screen.getByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');

    await user.type(screen.getByLabelText('Üye sayısı'), '1');

    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Kaydet' })).not.toBeInTheDocument();
  });

  it('can be completed by keyboard alone (AC-12)', async () => {
    const user = userEvent.setup();
    renderApp();
    await user.type(await screen.findByLabelText('Kullanıcı adı'), 'admin');
    await user.tab();
    await user.keyboard('secret{Enter}');
    await screen.findByRole('heading', { name: 'Finansal Simülasyon' });

    screen.getByLabelText('Üye sayısı').focus();
    await user.keyboard('{Enter}');

    expect(await screen.findByRole('table')).toBeInTheDocument();
  });

  it('gives every field a visible label (AC-12)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);

    for (const input of screen.getAllByRole('textbox')) {
      expect(input).toHaveAccessibleName();
    }
  });
});

describe('saving and reopening (AC-10, AC-12, AC-15)', () => {
  async function calculateAndSave(user: ReturnType<typeof userEvent.setup>, name: string) {
    await user.click(screen.getByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');
    await user.clear(screen.getByLabelText('Senaryo adı'));
    if (name) await user.type(screen.getByLabelText('Senaryo adı'), name);
    await user.click(screen.getByRole('button', { name: 'Kaydet' }));
  }

  it('shows the empty-list message when nothing is saved (AC-12)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);

    expect(await screen.findByText(/Kayıtlı senaryo yok/)).toBeInTheDocument();
  });

  it('saves under a name, lists it, and reopens inputs and result unchanged (AC-10)', async () => {
    const user = userEvent.setup();
    await openSimulation(user);
    await user.clear(screen.getByLabelText('Aidat artış oranı (%)'));
    await user.type(screen.getByLabelText('Aidat artış oranı (%)'), '12,5');

    await calculateAndSave(user, 'Referans');

    expect(await screen.findByText('“Referans” kaydedildi.')).toBeInTheDocument();
    const open = await screen.findByRole('button', { name: 'Referans senaryosunu aç' });

    // Change the form, then reopen the saved scenario.
    await user.clear(screen.getByLabelText('Üye sayısı'));
    await user.type(screen.getByLabelText('Üye sayısı'), '1');
    await user.click(open);

    expect(await screen.findByText(/Açılan senaryo: Referans/)).toBeInTheDocument();
    expect(screen.getByLabelText('Üye sayısı')).toHaveValue('50000');
    expect(screen.getByLabelText('Aidat artış oranı (%)')).toHaveValue('12,5');
    expect(screen.getByRole('table')).toHaveTextContent('820.000.000,00');
  });

  it.each([
    ['', 'Senaryo adı boş olamaz.'],
    ['Aynı', 'Bu ada sahip bir senaryo zaten kayıtlı; başka bir ad girin.'],
  ])(
    'shows the name error in Turkish next to the field for "%s" (AC-15)',
    async (name, message) => {
      const user = userEvent.setup();
      server.signedIn = false;
      await openSimulation(user);
      if (name) {
        await calculateAndSave(user, name); // first save succeeds
        await screen.findByText(`“${name}” kaydedildi.`);
        await user.click(screen.getByRole('button', { name: 'Hesapla' }));
        await screen.findByRole('table');
        await user.type(screen.getByLabelText('Senaryo adı'), name);
        await user.click(screen.getByRole('button', { name: 'Kaydet' }));
      } else {
        await calculateAndSave(user, name);
      }

      expect(await screen.findByText(message)).toBeInTheDocument();
      expect(screen.getByLabelText('Senaryo adı')).toHaveAttribute('aria-invalid', 'true');
    },
  );

  it('reports a saved-scenario list that cannot be loaded (AC-12)', async () => {
    const user = userEvent.setup();
    server.failList = true;
    await openSimulation(user);

    expect(await screen.findByText('Kayıtlı senaryolar yüklenemedi.')).toBeInTheDocument();
    expect(screen.queryByText(/Kayıtlı senaryo yok/)).not.toBeInTheDocument();
  });
});
