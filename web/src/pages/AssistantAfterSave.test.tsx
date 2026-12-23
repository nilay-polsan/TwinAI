import { act, cleanup, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { App } from '../App';
import type { Scenario } from '../lib/api';
import {
  ASSISTANT_ANSWER,
  REFERENCE_POINTS,
  installFakeServer,
  type FakeServer,
} from '../test/fakeServer';

// Spec 0013: right after "Kaydet" succeeds, the assistant section is shown for the saved scenario.

let server: FakeServer;
type User = ReturnType<typeof userEvent.setup>;

beforeEach(() => {
  server = installFakeServer();
  server.signedIn = true;
  server.scenarios.push(saved('a', 'Referans'), saved('b', 'İkinci'));
});

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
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

function Address() {
  const location = useLocation();
  return <output data-testid="address">{location.pathname + location.search}</output>;
}

function renderApp() {
  return render(
    <MemoryRouter initialEntries={['/']}>
      <Address />
      <App />
    </MemoryRouter>,
  );
}

async function calculate(user: User) {
  renderApp();
  await user.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table');
}

async function saveAs(user: User, name: string) {
  const field = screen.getByLabelText('Senaryo adı');
  await user.clear(field);
  await user.type(field, name);
  await user.click(screen.getByRole('button', { name: 'Kaydet' }));
}

async function calculateAndSave(user: User, name = 'Yeni') {
  await calculate(user);
  await saveAs(user, name);
  await screen.findByText(`“${name}” kaydedildi.`);
}

const heading = () => screen.queryByRole('heading', { name: 'Asistana sor' });
const box = () => screen.getByRole('textbox', { name: 'Sorunuz' });
const ask = () => screen.getByRole('button', { name: 'Sor' });
const section = () => heading()?.closest('section') as HTMLElement;

function assistantCalls() {
  return server.requests.filter((r) => /\/assistant$/.test(r.url));
}

function gate() {
  let release = () => {};
  const promise = new Promise<void>((resolve) => {
    release = resolve;
  });
  return { promise, release };
}

async function settle() {
  await act(async () => {
    await new Promise((resolve) => setTimeout(resolve, 20));
  });
}

describe('after a successful save (AC-1)', () => {
  it('shows the assistant section next to the unchanged result, the message and the save form', async () => {
    const user = userEvent.setup();
    await calculate(user);
    const table = screen.getByRole('table').textContent;
    expect(heading()).not.toBeInTheDocument();

    await saveAs(user, 'Yeni');

    expect(await screen.findByRole('heading', { name: 'Asistana sor' })).toBeInTheDocument();
    expect(within(section()).getByText('0 / 500')).toBeInTheDocument();
    expect(within(section()).getByRole('button', { name: 'Sor' })).toBeInTheDocument();
    expect(screen.getByRole('table').textContent).toBe(table);
    expect(screen.getByLabelText('Senaryo adı')).toHaveValue('');
    expect(screen.getByText('“Yeni” kaydedildi.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Kaydet' })).toBeInTheDocument();
    expect(screen.queryByText(/Açılan senaryo/)).not.toBeInTheDocument();
  });
});

describe('asking after a save (AC-2)', () => {
  it('sends the question with the id the save returned and shows the labelled answer', async () => {
    const user = userEvent.setup();
    await calculateAndSave(user, 'Yeni');
    const newId = server.scenarios.find((s) => s.name === 'Yeni')?.id;

    await user.type(box(), '  Üçüncü yıl fon büyüklüğü ne?  ');
    await user.click(ask());

    const card = await within(section()).findByText(ASSISTANT_ANSWER.text);
    expect(card).toBeInTheDocument();
    const calls = assistantCalls();
    expect(calls).toHaveLength(1);
    expect(calls[0]?.url).toBe(`/api/scenarios/${newId ?? ''}/assistant`);
    expect(calls[0]?.body).toEqual({ question: 'Üçüncü yıl fon büyüklüğü ne?' });
    expect(calls[0]?.csrf).toBe('test-token');
    expect(section()).toHaveTextContent('Sentetik');
    expect(section()).not.toHaveTextContent('ÖRNEK VERİ');
    expect(section()).toHaveTextContent('Örnek yanıt (sahte sağlayıcı)');
    expect(section()).toHaveTextContent('Üçüncü yıl fon büyüklüğü ne?');
  });
});

describe('a save that fails, and a calculation that was not saved (AC-3)', () => {
  it('shows no section for a calculation that was not saved', async () => {
    const user = userEvent.setup();
    await calculate(user);

    expect(heading()).not.toBeInTheDocument();
  });

  it('shows no section and the same message for a name the server refuses', async () => {
    const user = userEvent.setup();
    await calculate(user);

    await saveAs(user, 'Referans');

    expect(
      await screen.findByText('Bu ada sahip bir senaryo zaten kayıtlı; başka bir ad girin.'),
    ).toBeInTheDocument();
    expect(heading()).not.toBeInTheDocument();
  });

  it('shows no section and the same message for an empty name', async () => {
    const user = userEvent.setup();
    await calculate(user);

    await user.click(screen.getByRole('button', { name: 'Kaydet' }));

    expect(await screen.findByText('Senaryo adı boş olamaz.')).toBeInTheDocument();
    expect(heading()).not.toBeInTheDocument();
  });

  it('shows no section and the network message when the server cannot be reached', async () => {
    const user = userEvent.setup();
    await calculate(user);
    server.offline = true;

    await saveAs(user, 'Yeni');

    expect(await screen.findByRole('alert')).toHaveTextContent('Sunucuya ulaşılamadı');
    expect(heading()).not.toBeInTheDocument();
  });

  it('shows no section and the unexpected-error message for a 500', async () => {
    const user = userEvent.setup();
    await calculate(user);
    server.saveStatus = 500;

    await saveAs(user, 'Yeni');

    expect(
      await screen.findByText('Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.'),
    ).toBeInTheDocument();
    expect(heading()).not.toBeInTheDocument();
  });
});

describe('after a save, the section goes with the saved result (AC-4)', () => {
  it('goes away when an input is edited and does not come back when the edit is undone', async () => {
    const user = userEvent.setup();
    await calculateAndSave(user);
    await user.type(box(), 'Eski soru');

    await user.type(screen.getByLabelText('Üye sayısı'), '0');
    expect(heading()).not.toBeInTheDocument();
    await user.type(screen.getByLabelText('Üye sayısı'), '{Backspace}');

    // The figures are on screen again (the form matches them), but this is no saved scenario any more.
    expect(screen.getByRole('table')).toBeInTheDocument();
    expect(heading()).not.toBeInTheDocument();
    expect(screen.queryByDisplayValue('Eski soru')).not.toBeInTheDocument();
  });

  it('goes away when "Hesapla" is pressed again, with the question, the answer and the error', async () => {
    const user = userEvent.setup();
    await calculateAndSave(user);
    await user.type(box(), 'Soru');
    await user.click(ask());
    await within(section()).findByText(ASSISTANT_ANSWER.text);

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');

    expect(heading()).not.toBeInTheDocument();
    expect(screen.queryByText(ASSISTANT_ANSWER.text)).not.toBeInTheDocument();
    expect(screen.queryByDisplayValue('Soru')).not.toBeInTheDocument();
  });
});

describe('while "Hesapla" is pressed again and still waiting (AC-4, review round 1 Low-2)', () => {
  it('takes the section away at once, not only when the new answer lands', async () => {
    const user = userEvent.setup();
    await calculateAndSave(user);
    await user.type(box(), 'Soru');
    const { promise, release } = gate();
    server.gate = promise;

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));

    expect(heading()).not.toBeInTheDocument();
    release();
    await screen.findByRole('table');
    expect(heading()).not.toBeInTheDocument();
  });
});

describe('a second save that fails (review round 1 Info-2)', () => {
  it('leaves the section of the first save, which is still the scenario on screen', async () => {
    const user = userEvent.setup();
    await calculateAndSave(user, 'Bir');
    const first = server.scenarios.find((s) => s.name === 'Bir')?.id;
    server.saveStatus = 500;

    await saveAs(user, 'İki');

    expect(
      await screen.findByText('Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.'),
    ).toBeInTheDocument();
    expect(heading()).toBeInTheDocument();
    await user.type(box(), 'Soru');
    await user.click(ask());
    await within(section()).findByText(ASSISTANT_ANSWER.text);
    expect(assistantCalls().map((c) => c.url)).toEqual([`/api/scenarios/${first ?? ''}/assistant`]);
  });
});

describe('the same result saved under a second name (AC-5)', () => {
  it('starts the section empty and asks about the second save', async () => {
    const user = userEvent.setup();
    await calculateAndSave(user, 'Bir');
    const first = server.scenarios.find((s) => s.name === 'Bir')?.id;
    await user.type(box(), 'Birinci soru');
    await user.click(ask());
    await within(section()).findByText(ASSISTANT_ANSWER.text);

    await saveAs(user, 'İki');
    await screen.findByText('“İki” kaydedildi.');
    const second = server.scenarios.find((s) => s.name === 'İki')?.id;

    expect(second).not.toBe(first);
    expect(box()).toHaveValue('');
    expect(screen.queryByText(ASSISTANT_ANSWER.text)).not.toBeInTheDocument();
    await user.type(box(), 'İkinci soru');
    await user.click(ask());
    await within(section()).findByText(ASSISTANT_ANSWER.text);
    expect(assistantCalls().map((c) => c.url)).toEqual([
      `/api/scenarios/${first ?? ''}/assistant`,
      `/api/scenarios/${second ?? ''}/assistant`,
    ]);
  });
});

describe('a save answer that arrives late (AC-6)', () => {
  it('does not open the section when an input was edited while the save was waiting', async () => {
    const user = userEvent.setup();
    await calculate(user);
    const { promise, release } = gate();
    server.saveGate = promise;

    await saveAs(user, 'Yeni');
    await user.type(screen.getByLabelText('Üye sayısı'), '0');
    release();
    await settle();

    expect(heading()).not.toBeInTheDocument();
    await user.type(screen.getByLabelText('Üye sayısı'), '{Backspace}');
    expect(heading()).not.toBeInTheDocument();
  });

  it('does not open the section when an edit was made and undone while the save was waiting', async () => {
    // VERIFY round 1, G-1: the key is the same again after the undo, so only the epoch counter stops this.
    const user = userEvent.setup();
    await calculate(user);
    const { promise, release } = gate();
    server.saveGate = promise;

    await saveAs(user, 'Yeni');
    await user.type(screen.getByLabelText('Üye sayısı'), '0');
    await user.type(screen.getByLabelText('Üye sayısı'), '{Backspace}');
    release();
    await settle();

    expect(heading()).not.toBeInTheDocument();
  });

  it('does not open the section when "Hesapla" was pressed while the save was waiting', async () => {
    const user = userEvent.setup();
    await calculate(user);
    const { promise, release } = gate();
    server.saveGate = promise;

    await saveAs(user, 'Yeni');
    await user.click(screen.getByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');
    release();
    await settle();

    expect(heading()).not.toBeInTheDocument();
  });

  it('does not take the section over from a scenario opened while the save was waiting', async () => {
    const user = userEvent.setup();
    await calculate(user);
    const { promise, release } = gate();
    server.saveGate = promise;

    await saveAs(user, 'Yeni');
    await user.click(await screen.findByRole('button', { name: 'Referans senaryosunu aç' }));
    await screen.findByText(/Açılan senaryo: Referans/);
    release();
    await settle();

    await user.type(box(), 'Soru');
    await user.click(ask());
    await within(section()).findByText(ASSISTANT_ANSWER.text);
    expect(assistantCalls().map((c) => c.url)).toEqual(['/api/scenarios/a/assistant']);
  });
});

describe('while the first save is still waiting (AC-1, VERIFY round 1 G-2)', () => {
  it('shows no section until the save has succeeded, then the message and the section', async () => {
    const user = userEvent.setup();
    await calculate(user);
    const { promise, release } = gate();
    server.saveGate = promise;

    await saveAs(user, 'Yeni');
    await settle();
    expect(heading()).not.toBeInTheDocument();
    expect(screen.queryByText('“Yeni” kaydedildi.')).not.toBeInTheDocument();

    release();
    await screen.findByText('“Yeni” kaydedildi.');
    expect(heading()).toBeInTheDocument();
  });
});

describe('a save made while an open is still waiting (AC-6, review round 1 Low-1)', () => {
  it('keeps the section bound to the opened scenario when the save answer lands after the open', async () => {
    const user = userEvent.setup();
    await calculate(user);
    const open = gate();
    const save = gate();
    server.openGate = open.promise;
    server.saveGate = save.promise;

    await user.click(await screen.findByRole('button', { name: 'Referans senaryosunu aç' }));
    // The save form is still on screen while the open waits, so a save can be made now.
    await saveAs(user, 'Yeni');
    open.release();
    await screen.findByText(/Açılan senaryo: Referans/);
    save.release();
    await settle();

    await user.type(box(), 'Soru');
    await user.click(ask());
    await within(section()).findByText(ASSISTANT_ANSWER.text);
    expect(assistantCalls().map((c) => c.url)).toEqual(['/api/scenarios/a/assistant']);
  });
});

describe('what does not change (AC-7)', () => {
  it('still shows the section and the "Açıldı" line for an opened saved scenario', async () => {
    const user = userEvent.setup();
    renderApp();
    await user.click(await screen.findByRole('button', { name: 'Referans senaryosunu aç' }));

    expect(await screen.findByText(/Açılan senaryo: Referans/)).toBeInTheDocument();
    expect(heading()).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Kaydet' })).not.toBeInTheDocument();
  });

  it('writes neither the question nor the answer to the address or the browser storage after a save', async () => {
    const user = userEvent.setup();
    const setItem = vi.spyOn(Storage.prototype, 'setItem');
    await calculateAndSave(user);
    const before = screen.getByTestId('address').textContent;

    await user.type(box(), 'Soru');
    await user.click(ask());
    await within(section()).findByText(ASSISTANT_ANSWER.text);

    expect(setItem).not.toHaveBeenCalled();
    expect(localStorage).toHaveLength(0);
    expect(sessionStorage).toHaveLength(0);
    expect(window.location.search).toBe('');
    expect(window.location.hash).toBe('');
    expect(screen.getByTestId('address').textContent).toBe(before);

    cleanup();
  });
});
