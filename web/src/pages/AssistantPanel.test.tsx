import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import { App } from '../App';
import type { AssistantAnswer, Scenario } from '../lib/api';
import {
  ASSISTANT_ANSWER,
  REFERENCE_POINTS,
  installFakeServer,
  type FakeServer,
} from '../test/fakeServer';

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

async function openScenario(user: User, name = 'Referans') {
  await user.click(await screen.findByRole('button', { name: `${name} senaryosunu aç` }));
  await screen.findByText(new RegExp(`Açılan senaryo: ${name}`));
}

async function openPanel(user: User, name = 'Referans') {
  renderApp();
  await openScenario(user, name);
  return screen.getByRole('heading', { name: 'Asistana sor' }).closest('section') as HTMLElement;
}

const box = () => screen.getByRole('textbox', { name: 'Sorunuz' });
const ask = () => screen.getByRole('button', { name: 'Sor' });

async function typeQuestion(user: User, text: string) {
  await user.clear(box());
  await user.type(box(), text);
}

async function pasteQuestion(user: User, text: string) {
  await user.click(box());
  await user.paste(text);
}

function answerWith(patch: Partial<AssistantAnswer>) {
  server.assistantAnswer = { ...ASSISTANT_ANSWER, ...patch };
}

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

describe('when the section is shown (AC-1)', () => {
  it('is absent on first load, before any calculation and after an unsaved calculation', async () => {
    const user = userEvent.setup();
    renderApp();
    await screen.findByRole('heading', { name: 'Finansal Simülasyon' });
    expect(screen.queryByRole('heading', { name: 'Asistana sor' })).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');
    expect(screen.queryByRole('heading', { name: 'Asistana sor' })).not.toBeInTheDocument();
  });

  it('appears after opening a saved scenario with the box, the "0 / 500" counter and the button', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user);

    expect(within(section).getByRole('textbox', { name: 'Sorunuz' })).toHaveValue('');
    expect(within(section).getByText('0 / 500')).toBeInTheDocument();
    expect(within(section).getByRole('button', { name: 'Sor' })).toBeEnabled();
  });

  it('disappears when the inputs are edited so the result is hidden', async () => {
    const user = userEvent.setup();
    await openPanel(user);

    await user.type(screen.getByLabelText('Üye sayısı'), '1');

    expect(screen.queryByRole('heading', { name: 'Asistana sor' })).not.toBeInTheDocument();
  });
});

describe('the question and the answer card (AC-2, AC-3)', () => {
  it('sends the trimmed question for the opened scenario with the CSRF token and shows the answer unchanged', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user);

    await typeQuestion(user, '  Üçüncü yıl fon büyüklüğü ne?  ');
    await user.click(ask());

    const card = await within(section).findByRole('status');
    const [call] = assistantCalls();
    expect(call?.method).toBe('POST');
    expect(call?.url).toBe('/api/scenarios/a/assistant');
    expect(call?.body).toEqual({ question: 'Üçüncü yıl fon büyüklüğü ne?' });
    expect(call?.csrf).toBe('test-token');
    expect(card).toHaveTextContent('Üçüncü yıl fon büyüklüğü ne?');
    expect(card).toHaveTextContent(ASSISTANT_ANSWER.text);
    expect(
      within(card).getByText('3. yıl · Aidat artışlı (TRY): 532.000.000,00'),
    ).toBeInTheDocument();
    expect(card).toHaveTextContent('Sentetik');
    expect(card).not.toHaveTextContent('ÖRNEK VERİ');
    expect(card).toHaveTextContent('Örnek yanıt (sahte sağlayıcı)');
  });

  it('names a provider that is not the fake one and never shows the sample label for it', async () => {
    const user = userEvent.setup();
    answerWith({ provider: 'acme' });
    const section = await openPanel(user);

    await typeQuestion(user, 'Soru');
    await user.click(ask());

    const card = await within(section).findByRole('status');
    expect(card).toHaveTextContent('Sağlayıcı: acme');
    expect(card).not.toHaveTextContent('Örnek yanıt');
    expect(card).toHaveTextContent('Sentetik');
    expect(card).not.toHaveTextContent('ÖRNEK VERİ');
  });

  it('shows "Gerçek" for a real source and the raw name for a figure it does not know, without crashing', async () => {
    const user = userEvent.setup();
    answerWith({
      source: 'Real',
      references: [{ years: 5, figure: 'weird', valueTry: '1234.5' }],
    });
    const section = await openPanel(user);

    await typeQuestion(user, 'Soru');
    await user.click(ask());

    const card = await within(section).findByRole('status');
    expect(card).toHaveTextContent('Gerçek');
    expect(card).not.toHaveTextContent('Sentetik');
    expect(within(card).getByText('5. yıl · weird: 1.234,50')).toBeInTheDocument();
  });

  // Review round 1, I-2: a figure name that is also a property of every object is a raw name, never a function from the prototype.
  it.each(['constructor', 'toString', '__proto__'])(
    'shows the raw name for a figure called %s',
    async (figure) => {
      const user = userEvent.setup();
      answerWith({ references: [{ years: 3, figure, valueTry: '1234.5' }] });
      const section = await openPanel(user);

      await typeQuestion(user, 'Soru');
      await user.click(ask());

      const card = await within(section).findByRole('status');
      expect(within(card).getByText(`3. yıl · ${figure}: 1.234,50`)).toBeInTheDocument();
    },
  );

  it('shows the fixed no-data text as it is: no references, labels still there, no error', async () => {
    const user = userEvent.setup();
    answerWith({ text: 'Bu soruyu yanıtlayacak veri yok.', references: [], hasData: false });
    const section = await openPanel(user);

    await typeQuestion(user, 'Bir sonraki yıl ne olur?');
    await user.click(ask());

    const card = await within(section).findByRole('status');
    expect(card).toHaveTextContent('Bu soruyu yanıtlayacak veri yok.');
    expect(within(card).queryByRole('list')).not.toBeInTheDocument();
    expect(card).toHaveTextContent('Sentetik');
    expect(card).not.toHaveTextContent('ÖRNEK VERİ');
    expect(card).toHaveTextContent('Örnek yanıt (sahte sağlayıcı)');
    expect(within(section).queryByRole('alert')).not.toBeInTheDocument();
  });
});

describe('the counter and the server rules (AC-4, AC-5)', () => {
  it('counts the trimmed question: 500 is normal, 501 warns, a trailing space is not counted', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user);

    await pasteQuestion(user, 'a'.repeat(500));
    expect(within(section).getByText('500 / 500')).toBeInTheDocument();
    expect(within(section).queryByText(/kısaltın/)).not.toBeInTheDocument();

    await user.paste(' ');
    expect(within(section).getByText('500 / 500')).toBeInTheDocument();

    await user.clear(box());
    await pasteQuestion(user, 'a'.repeat(501));
    expect(within(section).getByText('501 / 500')).toBeInTheDocument();
    expect(within(section).getByText(/kısaltın/)).toBeInTheDocument();
  });

  it('still sends 501 characters and shows the server message under the box, keeping the question', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user);
    const long = 'a'.repeat(501);

    await pasteQuestion(user, long);
    await user.click(ask());

    const message = await within(section).findByText('Soru en çok 500 karakter olabilir.');
    expect(message).toHaveAttribute('role', 'alert');
    expect(assistantCalls()).toHaveLength(1);
    expect(box()).toHaveValue(long);
    expect(within(section).queryByRole('status')).not.toBeInTheDocument();
  });

  it.each([[''], ['   ']])(
    'sends an empty question (%j) and shows the server message',
    async (text) => {
      const user = userEvent.setup();
      const section = await openPanel(user);

      if (text) await user.type(box(), text);
      await user.click(ask());

      expect(await within(section).findByText('Soru boş bırakılamaz.')).toBeInTheDocument();
      expect(assistantCalls()).toHaveLength(1);
      expect(within(section).queryByRole('status')).not.toBeInTheDocument();
    },
  );
});

describe('when the server cannot answer (AC-6)', () => {
  it.each([
    [404, 'Senaryo bulunamadı.'],
    [409, 'Asistan gerçek veri için henüz kullanılamaz.'],
    [503, 'Asistan şu an yanıt veremiyor; daha sonra tekrar deneyin.'],
    [500, 'Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.'],
  ])(
    'shows a fixed Turkish message for %i and never the server detail',
    async (status, message) => {
      const user = userEvent.setup();
      server.assistantStatus = status;
      const section = await openPanel(user);

      await typeQuestion(user, 'Soru');
      await user.click(ask());

      const alert = await within(section).findByRole('alert');
      expect(alert).toHaveTextContent(message);
      expect(document.body).not.toHaveTextContent('DAHILI-AYRINTI');
      expect(document.body).not.toHaveTextContent('hunter2');
      expect(box()).toHaveValue('Soru');
      expect(within(section).queryByRole('status')).not.toBeInTheDocument();
    },
  );

  it.each([
    [
      'an error on another field',
      { title: 'Girdi geçersiz.', errors: { baska: ['SECRET-FIELD hunter2'] } },
    ],
    ['an empty list for the question', { title: 'Girdi geçersiz.', errors: { question: [] } }],
    ['only a title', { title: 'SECRET-TITLE hunter2' }],
  ])('shows the fixed message for a 400 with %s and leaks nothing', async (_name, body) => {
    const user = userEvent.setup();
    server.assistantBadRequest = body;
    const section = await openPanel(user);

    await typeQuestion(user, 'Soru');
    await user.click(ask());

    expect(await within(section).findByRole('alert')).toHaveTextContent(
      'Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.',
    );
    expect(document.body).not.toHaveTextContent('SECRET');
    expect(document.body).not.toHaveTextContent('hunter2');
    expect(box()).toHaveValue('Soru');
  });

  it('shows the network message when the server cannot be reached, keeping the question', async () => {
    const user = userEvent.setup();
    server.failAssistantOnce = true;
    const section = await openPanel(user);

    await typeQuestion(user, 'Soru');
    await user.click(ask());

    expect(await within(section).findByRole('alert')).toHaveTextContent('Sunucuya ulaşılamadı.');
    expect(box()).toHaveValue('Soru');
  });

  it('returns to the login screen when the session has ended (401)', async () => {
    const user = userEvent.setup();
    server.assistantStatus = 401;
    await openPanel(user);

    await typeQuestion(user, 'Soru');
    await user.click(ask());

    expect(await screen.findByRole('heading', { name: 'Giriş' })).toBeInTheDocument();
  });
});

describe('asking, one request at a time (AC-7)', () => {
  it('shows "Soruluyor…" with the button off and sends a single request', async () => {
    const user = userEvent.setup();
    const { promise, release } = gate();
    server.assistantGate = promise;
    const section = await openPanel(user);

    await typeQuestion(user, 'Soru');
    await user.click(ask());
    fireEvent.click(screen.getByRole('button', { name: 'Soruluyor…' }));

    expect(within(section).getByRole('status')).toHaveTextContent('Soruluyor…');
    expect(screen.getByRole('button', { name: 'Soruluyor…' })).toBeDisabled();
    expect(assistantCalls()).toHaveLength(1);

    release();
    expect(await within(section).findByText(ASSISTANT_ANSWER.text)).toBeInTheDocument();
    expect(ask()).toBeEnabled();
  });

  // Review round 1, I-1: a click on a disabled button never reaches the handler, so only two submits of the form itself
  // in one act (before React draws the disabled button) prove the in-flight guard.
  it('sends a single request when the form is submitted twice before the screen updates', async () => {
    const user = userEvent.setup();
    const { promise, release } = gate();
    server.assistantGate = promise;
    const section = await openPanel(user);
    await typeQuestion(user, 'Soru');
    const form = ask().closest('form') as HTMLFormElement;

    act(() => {
      fireEvent.submit(form);
      fireEvent.submit(form);
    });

    await waitFor(() => {
      expect(assistantCalls()).toHaveLength(1);
    });
    release();
    expect(await within(section).findByText(ASSISTANT_ANSWER.text)).toBeInTheDocument();
    expect(assistantCalls()).toHaveLength(1);
  });

  it('takes the previous answer away as soon as a new question is sent', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user);
    await typeQuestion(user, 'Birinci');
    await user.click(ask());
    await within(section).findByText(ASSISTANT_ANSWER.text);

    const { promise, release } = gate();
    server.assistantGate = promise;
    await typeQuestion(user, 'İkinci');
    await user.click(ask());

    expect(within(section).queryByText(ASSISTANT_ANSWER.text)).not.toBeInTheDocument();
    expect(within(section).queryByText('Birinci', { exact: false })).not.toBeInTheDocument();
    release();
    expect(await within(section).findByText(ASSISTANT_ANSWER.text)).toBeInTheDocument();
  });

  it('takes the previous error away as soon as a new question is sent', async () => {
    const user = userEvent.setup();
    server.assistantStatus = 503;
    const section = await openPanel(user);
    await typeQuestion(user, 'Soru');
    await user.click(ask());
    await within(section).findByRole('alert');

    const { promise, release } = gate();
    server.assistantStatus = null;
    server.assistantGate = promise;
    await user.click(ask());

    expect(within(section).queryByRole('alert')).not.toBeInTheDocument();
    release();
    await within(section).findByText(ASSISTANT_ANSWER.text);
  });

  it('does not write a late reply onto another scenario that was opened meanwhile', async () => {
    const user = userEvent.setup();
    const { promise, release } = gate();
    server.assistantGate = promise;
    await openPanel(user, 'Referans');
    await typeQuestion(user, 'Soru');
    await user.click(ask());

    await openScenario(user, 'İkinci');
    release();
    await settle();

    expect(screen.queryByText(ASSISTANT_ANSWER.text)).not.toBeInTheDocument();
    expect(box()).toHaveValue('');
    expect(ask()).toBeEnabled();
  });
});

describe('nothing is kept (AC-8)', () => {
  it('writes nothing to the address or the browser storage, and is empty after a reload', async () => {
    const user = userEvent.setup();
    const setItem = vi.spyOn(Storage.prototype, 'setItem');
    const section = await openPanel(user);
    const before = screen.getByTestId('address').textContent;

    await typeQuestion(user, 'Gizli soru metni');
    await user.click(ask());
    await within(section).findByText(ASSISTANT_ANSWER.text);

    expect(setItem).not.toHaveBeenCalled();
    expect(localStorage).toHaveLength(0);
    expect(sessionStorage).toHaveLength(0);
    expect(window.location.search).toBe('');
    expect(window.location.hash).toBe('');
    expect(screen.getByTestId('address').textContent).toBe(before);

    cleanup();
    renderApp();
    await openScenario(user);
    expect(box()).toHaveValue('');
    expect(screen.queryByText(ASSISTANT_ANSWER.text)).not.toBeInTheDocument();
  });

  it('clears the question, the answer and the error when another scenario is opened', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user, 'Referans');
    await typeQuestion(user, 'Soru');
    await user.click(ask());
    await within(section).findByText(ASSISTANT_ANSWER.text);

    await openScenario(user, 'İkinci');

    expect(box()).toHaveValue('');
    expect(screen.queryByText(ASSISTANT_ANSWER.text)).not.toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('clears everything when the result is hidden by editing the inputs and shown again', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user);
    await typeQuestion(user, 'Soru');
    await user.click(ask());
    await within(section).findByText(ASSISTANT_ANSWER.text);

    await user.type(screen.getByLabelText('Üye sayısı'), '1');
    await user.type(screen.getByLabelText('Üye sayısı'), '{Backspace}');

    expect(screen.getByRole('heading', { name: 'Asistana sor' })).toBeInTheDocument();
    expect(box()).toHaveValue('');
    expect(screen.queryByText(ASSISTANT_ANSWER.text)).not.toBeInTheDocument();
  });
});

describe('the answer text is plain text (AC-9)', () => {
  it('writes markup-like text as it is and keeps the line breaks', async () => {
    const user = userEvent.setup();
    const text = '<b>12</b> & <script>alert(1)</script>\nİkinci satır';
    const question = '<b>soru</b> <img src=x onerror=alert(1)>';
    answerWith({ text });
    const section = await openPanel(user);

    await pasteQuestion(user, question);
    await user.click(ask());

    const card = await within(section).findByRole('status');
    const paragraph = within(card).getByText(/<b>12<\/b>/);
    expect(paragraph.textContent).toBe(text);
    expect(paragraph).toHaveClass('whitespace-pre-line');
    expect(card.querySelector('b, script, img')).toBeNull();
    expect(card).toHaveTextContent(question);
  });
});

describe('for assistive technology and the keyboard (AC-10)', () => {
  it('labels the box, ties the counter to it, announces the answer as status and errors as alert', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user);

    expect(box()).toHaveAccessibleDescription(/0 \/ 500/);
    await typeQuestion(user, 'Soru');
    expect(box()).toHaveAccessibleDescription(/4 \/ 500/);

    await user.click(ask());
    expect(await within(section).findByRole('status')).toHaveTextContent(ASSISTANT_ANSWER.text);

    server.assistantStatus = 503;
    await user.click(ask());
    expect(await within(section).findByRole('alert')).toBeInTheDocument();
  });

  it('reaches "Sor" with Tab and works with Enter and Space', async () => {
    const user = userEvent.setup();
    const section = await openPanel(user);
    await typeQuestion(user, 'Soru');

    await user.tab();
    expect(ask()).toHaveFocus();
    await user.keyboard('{Enter}');
    await waitFor(() => {
      expect(assistantCalls()).toHaveLength(1);
    });
    await within(section).findByText(ASSISTANT_ANSWER.text);

    ask().focus();
    await user.keyboard(' ');
    await waitFor(() => {
      expect(assistantCalls()).toHaveLength(2);
    });
  });
});
