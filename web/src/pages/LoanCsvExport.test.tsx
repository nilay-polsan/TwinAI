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

async function calculatePlan() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table');
}

async function calculateAging() {
  await userEvent.click(await screen.findByRole('button', { name: 'Yaşlandırmayı hesapla' }));
  await screen.findByRole('region', { name: 'Gecikme dilimleri tablosu (kaydırılabilir)' });
}

/** The bytes of the last offered file, decoded as UTF-8 with the byte order mark kept. */
async function lastFile(): Promise<{ bytes: Uint8Array; text: string }> {
  const blob = blobs.at(-1);
  if (!blob) throw new Error('no file was offered');
  const bytes = new Uint8Array(await blob.arrayBuffer());
  return { bytes, text: new TextDecoder('utf-8', { ignoreBOM: true }).decode(bytes) };
}

describe('Ödeme planı CSV (spec 0050, CB-1, CB-3, CB-4, CB-6)', () => {
  it('offers no download before a plan is on screen', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Hesapla' });
    expect(screen.queryByRole('button', { name: /CSV olarak indir/ })).toBeNull();
  });

  it('downloads odeme-plani.csv with the plan the server sent, in the Excel (tr-TR) form', async () => {
    renderApp();
    await calculatePlan();
    await userEvent.click(screen.getByRole('button', { name: 'Ödeme planını CSV olarak indir' }));

    expect(downloads).toHaveLength(1);
    expect(downloads[0]).toMatch(/^odeme-plani\.csv\|blob:test\/1$/);
    const { bytes, text } = await lastFile();
    expect([...bytes.slice(0, 3)]).toEqual([0xef, 0xbb, 0xbf]);
    expect(text).not.toContain('ÖRNEK VERİ');
    expect(text.startsWith('﻿varsayıma dayalı projeksiyon\r\n')).toBe(true);
    expect(text).toContain('Ay;Taksit (TRY);Faiz (TRY);Anapara (TRY);Kalan borç (TRY)\r\n');
    expect(text).toContain('1;845,60;200,00;645,60;');
    expect(text).toContain('Toplam faiz (TRY);1347,10\r\n');
    expect(text.endsWith('Toplam ödeme (TRY);11347,10\r\n')).toBe(true);
  });

  it('writes one line per month of the plan on screen', async () => {
    renderApp();
    await calculatePlan();
    const months = screen.getAllByRole('row').length - 1;
    await userEvent.click(screen.getByRole('button', { name: 'Ödeme planını CSV olarak indir' }));
    const { text } = await lastFile();
    const lines = text.split('\r\n');
    const header = lines.findIndex((l) => l.startsWith('Ay;'));
    const body = lines.slice(header + 1).filter((l) => /^\d+;/.test(l));
    expect(body).toHaveLength(months);
  });

  it('sends no request to make the file (the screen holds what it needs)', async () => {
    renderApp();
    await calculatePlan();
    const before = server.requests.length;
    await userEvent.click(screen.getByRole('button', { name: 'Ödeme planını CSV olarak indir' }));
    expect(server.requests).toHaveLength(before);
  });

  it('is reachable and works with the keyboard, and says the file was downloaded', async () => {
    renderApp();
    await calculatePlan();
    const button = screen.getByRole('button', { name: 'Ödeme planını CSV olarak indir' });
    button.focus();
    await userEvent.keyboard('{Enter}');
    expect(downloads).toHaveLength(1);
    const status = await screen.findByText('Dosya indirildi.');
    expect(status.closest('[aria-live="polite"]')).not.toBeNull();
  });

  it('does not keep saying "downloaded" once the plan on screen is a different one', async () => {
    renderApp();
    await calculatePlan();
    await userEvent.click(screen.getByRole('button', { name: 'Ödeme planını CSV olarak indir' }));
    await screen.findByText('Dosya indirildi.');
    const term = screen.getByLabelText(/Vade/);
    await userEvent.clear(term);
    await userEvent.type(term, '3');
    await userEvent.click(screen.getByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table');
    expect(screen.queryByText('Dosya indirildi.')).toBeNull();
  });
});

describe('Yaşlandırma CSV (CB-2, CB-3, CB-4, CB-6)', () => {
  it('offers no download before an aging result is on screen', async () => {
    renderApp();
    await calculatePlan();
    expect(screen.queryByRole('button', { name: 'Yaşlandırmayı CSV olarak indir' })).toBeNull();
  });

  it('downloads yaslandirma.csv with the bands the server sent', async () => {
    renderApp();
    await calculatePlan();
    await calculateAging();
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı CSV olarak indir' }));

    expect(downloads).toHaveLength(1);
    expect(downloads[0]).toMatch(/^yaslandirma\.csv\|blob:test\/1$/);
    const { text } = await lastFile();
    expect(text).not.toContain('ÖRNEK VERİ');
    expect(text.startsWith('﻿varsayıma dayalı projeksiyon\r\n')).toBe(true);
    expect(text).toContain('Dilim;Tutar (TRY);Taksit sayısı\r\n');
    expect(text).toContain('Güncel;1000,00;1\r\n');
    expect(text).toContain('1–30 gün;1000,50;1\r\n');
    expect(text).toContain('90+ gün;12345678901234567,89;3\r\n');
    expect(text).toContain('Vadesi gelmiş, ödenmemiş (TRY);20000,50\r\n');
    expect(text.endsWith('Plana göre kalan anapara (TRY);5000,00\r\n')).toBe(true);
  });

  it('keeps the plan download and the aging download apart', async () => {
    renderApp();
    await calculatePlan();
    await calculateAging();
    await userEvent.click(screen.getByRole('button', { name: 'Ödeme planını CSV olarak indir' }));
    await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı CSV olarak indir' }));
    expect(downloads.map((d) => d.split('|')[0])).toEqual(['odeme-plani.csv', 'yaslandirma.csv']);
  });
});
