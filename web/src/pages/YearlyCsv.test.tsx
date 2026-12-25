import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import { installFakeServer, type FakeServer } from '../test/fakeServer';

let server: FakeServer;
let blobs: Blob[];
let downloads: string[];

beforeEach(() => {
  server = installFakeServer();
  server.signedIn = true;
  blobs = [];
  downloads = [];
  // jsdom has no object URLs and does not download: the test plays the browser and keeps what was offered.
  URL.createObjectURL = vi.fn((blob: Blob) => {
    blobs.push(blob);
    return `blob:test/${String(blobs.length)}`;
  });
  URL.revokeObjectURL = vi.fn();
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
    this: HTMLAnchorElement,
  ) {
    downloads.push(`${this.download}|${this.href}`);
  });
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

async function calculate(term: string) {
  const field = await screen.findByLabelText('Vade (ay)');
  await userEvent.clear(field);
  await userEvent.type(field, term);
  await userEvent.click(screen.getByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table', { name: 'Yıllık özet' });
}

async function lastText(): Promise<string> {
  const blob = blobs.at(-1);
  if (!blob) throw new Error('no file was offered');
  return new TextDecoder('utf-8', { ignoreBOM: true }).decode(await blob.arrayBuffer());
}

describe('Yıllık özet CSV (spec 0062, CB-2)', () => {
  it('offers the download only where the yearly summary is on screen', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');
    // 12 months is one block: no summary table, no summary button.
    expect(screen.queryByRole('button', { name: 'Yıllık özeti CSV olarak indir' })).toBeNull();
  });

  it('downloads yillik-ozet.csv with the years the server sent, without a new request', async () => {
    renderApp();
    await calculate('36');
    const before = server.requests.length;
    await userEvent.click(screen.getByRole('button', { name: 'Yıllık özeti CSV olarak indir' }));

    expect(server.requests).toHaveLength(before);
    expect(downloads).toHaveLength(1);
    expect(downloads[0]).toMatch(/^yillik-ozet\.csv\|blob:test\/1$/);
    const text = await lastText();
    expect(text).toContain('Efektif yıllık faiz (oran);0,268241794562545318301696');
    expect(text).toContain('Yıl;Ay sayısı;Faiz (TRY);Anapara (TRY);Ödeme (TRY);');
    expect(text).toContain('1;12;100,50;1000,00;1100,50;');
    expect(text.split('\r\n').filter((l) => /^\d+;/.test(l))).toHaveLength(3);
  });

  it('says it is a simple-interest summary and writes no effective rate', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('radio', { name: 'Basit' }));
    await calculate('36');
    await userEvent.click(screen.getByRole('button', { name: 'Yıllık özeti CSV olarak indir' }));

    const text = await lastText();
    expect(text).toContain('Faiz türü;Basit');
    expect(text).not.toContain('Efektif');
  });

  it('is reachable with the keyboard and says the file was downloaded', async () => {
    renderApp();
    await calculate('36');
    const button = screen.getByRole('button', { name: 'Yıllık özeti CSV olarak indir' });
    button.focus();
    await userEvent.keyboard('{Enter}');
    expect(downloads).toHaveLength(1);
    expect(await screen.findByText('Dosya indirildi.')).toBeInTheDocument();
  });
});
