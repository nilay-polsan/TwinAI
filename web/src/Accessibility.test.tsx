import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from './App';
import indexHtml from '../index.html?raw';
import type { Scenario } from './lib/api';
import { REFERENCE_POINTS, installFakeServer, type FakeServer } from './test/fakeServer';
import { scan } from './test/axe';

// Spec 0076: every main screen is scanned with axe-core in the states a user reaches. The page code is not touched by this spec; a violation
// found here is a finding, not something this file works around (no rule is switched off except the one jsdom cannot measure, see test/axe.ts).

let server: FakeServer;
type User = ReturnType<typeof userEvent.setup>;

// The tests render the app into jsdom's empty document, so the document-level rules (title, language) would judge jsdom, not the product. The
// shell of the page is therefore taken from the real web/index.html: the same <html lang> and <head> the browser gets, with the script removed.
function useIndexHtmlShell() {
  const shell = new DOMParser().parseFromString(indexHtml, 'text/html');
  document.documentElement.lang = shell.documentElement.lang;
  document.head.replaceChildren(
    ...Array.from(shell.head.children).map((node) => document.importNode(node, true)),
  );
}

beforeEach(() => {
  server = installFakeServer();
  useIndexHtmlShell();
});

afterEach(() => {
  vi.unstubAllGlobals();
  document.documentElement.removeAttribute('lang');
  document.head.replaceChildren();
});

function saved(id: string, name: string): Scenario {
  return {
    id,
    name,
    createdUtc: '2026-12-01T09:00:00Z',
    source: 'Synthetic',
    input: {
      initialFundTry: '100000000',
      memberCount: 50000,
      monthlyDuesTry: '200',
      duesIncreaseRate: '0.20',
    },
    points: REFERENCE_POINTS,
  };
}

function signedInWithScenarios() {
  server.signedIn = true;
  server.scenarios.push(saved('a', 'Referans'), saved('b', 'İkinci'));
}

function renderApp(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  );
}

async function replace(label: string, text: string) {
  const field = await screen.findByLabelText(label);
  await userEvent.clear(field);
  await userEvent.type(field, text);
}

async function calculatePlan(term = '36') {
  await replace('Vade (ay)', term);
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table', { name: 'Yıllık özet' });
}

describe('the check can fail (negative control)', () => {
  // Without this, a scan that silently finds nothing (a broken setup) would look the same as a clean screen.
  it('reports an input without a label, a button without a name and an image without text', async () => {
    render(
      <main>
        <h1>Deneme</h1>
        <input type="text" />
        <button type="button"></button>
        <img src="x.png" />
      </main>,
    );

    const ids = (await scan()).map((v) => v.id);

    expect(ids).toEqual(expect.arrayContaining(['label', 'button-name', 'image-alt']));
  });

  it('reports nothing for the same elements when they are named', async () => {
    render(
      <main>
        <h1>Deneme</h1>
        <label>
          Ad
          <input type="text" />
        </label>
        <button type="button">Kaydet</button>
        <img src="x.png" alt="Logo" />
      </main>,
    );

    expect(await scan()).toEqual([]);
  });
});

describe('sign-in screen', () => {
  it('has no violation', async () => {
    renderApp('/');
    await screen.findByRole('heading', { name: 'Giriş' });

    expect(await scan()).toEqual([]);
  });
});

describe('simulation screen', () => {
  it('has no violation with the saved scenarios listed and no result yet', async () => {
    signedInWithScenarios();
    renderApp('/');
    await screen.findByRole('heading', { name: 'Finansal Simülasyon' });
    await screen.findByRole('button', { name: 'Referans senaryosunu aç' });

    expect(await scan()).toEqual([]);
  });

  it('has no violation with a result table and the save form', async () => {
    signedInWithScenarios();
    renderApp('/');
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');

    expect(await scan()).toEqual([]);
  });

  it('has no violation with a saved scenario open and the assistant answered', async () => {
    signedInWithScenarios();
    const user: User = userEvent.setup();
    renderApp('/');
    await user.click(await screen.findByRole('button', { name: 'Referans senaryosunu aç' }));
    await screen.findByRole('heading', { name: 'Asistana sor' });
    await user.type(screen.getByRole('textbox', { name: 'Sorunuz' }), 'Üçüncü yıl nedir?');
    await user.click(screen.getByRole('button', { name: 'Sor' }));
    await screen.findByText(/Üçüncü yıl sonunda/);

    expect(await scan()).toEqual([]);
  });
});

describe('comparison screen', () => {
  it('has no violation for the list with two scenarios selected', async () => {
    signedInWithScenarios();
    renderApp('/?select=a,b');
    await screen.findByRole('button', { name: 'Karşılaştır' });

    expect(await scan()).toEqual([]);
  });

  it('has no violation for the comparison table', async () => {
    signedInWithScenarios();
    renderApp('/compare?ids=a,b');
    await screen.findByRole('table');

    expect(await scan()).toEqual([]);
  });
});

describe('borrowing screen', () => {
  it('has no violation for the form before a plan is calculated', async () => {
    server.signedIn = true;
    renderApp('/borrowing');
    await screen.findByRole('button', { name: 'Hesapla' });

    expect(await scan()).toEqual([]);
  });

  it('has no violation for the payment plan, the summary, the effective rate and the yearly table', async () => {
    server.signedIn = true;
    renderApp('/borrowing');
    await calculatePlan();

    expect(await scan()).toEqual([]);
  });

  it('has no violation for the payment plan with both charts (the remaining debt and the interest and principal shares)', async () => {
    server.signedIn = true;
    renderApp('/borrowing');
    await calculatePlan();
    expect(screen.getByRole('img', { name: /Kalan borç/ })).toBeTruthy();
    expect(screen.getByRole('img', { name: /faiz ve anapara payı/ })).toBeTruthy();

    expect(await scan()).toEqual([]);
  });

  it('has no violation for the method comparison', async () => {
    server.signedIn = true;
    renderApp('/borrowing');
    await calculatePlan();
    await userEvent.click(await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' }));
    await screen.findByRole('table', { name: 'Yöntem karşılaştırması' });

    expect(await scan()).toEqual([]);
  });

  it('has no violation for the aging table and its chart', async () => {
    server.signedIn = true;
    renderApp('/borrowing');
    await calculatePlan();
    await userEvent.click(await screen.findByRole('button', { name: 'Yaşlandırmayı hesapla' }));
    await screen.findByRole('table', { name: 'Gecikme dilimleri' });

    expect(await scan()).toEqual([]);
  });

  it('has no violation for the prepayment plan', async () => {
    server.signedIn = true;
    renderApp('/borrowing');
    await calculatePlan();
    await userEvent.click(await screen.findByRole('button', { name: 'Ek ödemeyi hesapla' }));
    await screen.findByRole('heading', { level: 2, name: 'Ek ödeme simülasyonu' });
    await screen.findAllByRole('table');

    expect(await scan()).toEqual([]);
  });
});
