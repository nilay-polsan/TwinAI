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

async function lastText(): Promise<string> {
  const blob = blobs.at(-1);
  if (!blob) throw new Error('no file was offered');
  const bytes = new Uint8Array(await blob.arrayBuffer());
  return new TextDecoder('utf-8', { ignoreBOM: true }).decode(bytes);
}

async function compare() {
  await userEvent.click(await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' }));
  await screen.findByRole('table', { name: 'Yöntem karşılaştırması' });
}

async function prepay() {
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table', { name: 'Ay ay ödeme planı' });
  await userEvent.click(await screen.findByRole('button', { name: 'Ek ödemeyi hesapla' }));
  await screen.findByRole('table', { name: 'Ek ödemeli ödeme planı' });
}

describe('Yöntem karşılaştırması CSV (spec 0074, CB-1, CB-3, CB-4)', () => {
  it('offers no download before the comparison is on screen', async () => {
    renderApp();
    await screen.findByRole('button', { name: 'Yöntemleri karşılaştır' });
    expect(
      screen.queryByRole('button', { name: 'Yöntem karşılaştırmasını CSV olarak indir' }),
    ).toBeNull();
  });

  it('downloads yontem-karsilastirma.csv with the three rows of the table, in the order on screen', async () => {
    renderApp();
    await compare();
    await userEvent.click(
      screen.getByRole('button', { name: 'Yöntem karşılaştırmasını CSV olarak indir' }),
    );

    expect(downloads).toHaveLength(1);
    expect(downloads[0]).toMatch(/^yontem-karsilastirma\.csv\|blob:test\/1$/);
    const text = await lastText();
    expect(text.startsWith('﻿varsayıma dayalı projeksiyon\r\n')).toBe(true);
    expect(text).toContain('Faiz türü;Bileşik\r\n');
    const lines = text.split('\r\n');
    const header = lines.findIndex((l) => l.startsWith('Yöntem;'));
    expect(lines.slice(header + 1, header + 4)).toEqual([
      'Eşit taksit;845,60;845,60;1347,10;11347,10',
      'Eşit anapara;1000,00;850,00;1300,00;11300,00',
      'Tek ödemeli;200,00;10200,00;2400,00;12400,00',
    ]);
    expect(text).not.toContain('ÖRNEK VERİ');
  });

  it('sends no request to make the file, and does not keep saying "downloaded" once the comparison is gone', async () => {
    renderApp();
    await compare();
    const before = server.requests.length;
    await userEvent.click(
      screen.getByRole('button', { name: 'Yöntem karşılaştırmasını CSV olarak indir' }),
    );
    expect(server.requests).toHaveLength(before);
    expect(await screen.findByText('Dosya indirildi.')).toBeTruthy();

    const term = screen.getByLabelText(/Vade/);
    await userEvent.clear(term);
    await userEvent.type(term, '3');
    expect(screen.queryByText('Dosya indirildi.')).toBeNull();
    expect(
      screen.queryByRole('button', { name: 'Yöntem karşılaştırmasını CSV olarak indir' }),
    ).toBeNull();
  });
});

describe('Ek ödemeli plan CSV (spec 0074, CB-2, CB-3)', () => {
  it('offers no download before an extra payment is calculated', async () => {
    renderApp();
    await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
    await screen.findByRole('table', { name: 'Ay ay ödeme planı' });
    expect(screen.queryByRole('button', { name: 'Ek ödemeli planı CSV olarak indir' })).toBeNull();
  });

  it('downloads ek-odemeli-plan.csv with the plan, what was asked and the four totals the server sent', async () => {
    renderApp();
    await prepay();
    await userEvent.click(
      screen.getByRole('button', { name: 'Ek ödemeli planı CSV olarak indir' }),
    );

    expect(downloads).toHaveLength(1);
    expect(downloads[0]).toMatch(/^ek-odemeli-plan\.csv\|blob:test\/1$/);
    const text = await lastText();
    expect(text.startsWith('﻿varsayıma dayalı projeksiyon\r\n')).toBe(true);
    expect(text).toContain('Yöntem;Eşit taksit\r\n');
    expect(text).toContain('Ek ödemenin etkisi;Süreyi kısalt\r\n');
    expect(text).toContain('Ek ödeme ayı (ay sonu);6\r\n');
    expect(text).toContain('1;1000,00;120,00;880,00;;9120,00\r\n');
    expect(text).toContain('3;1000,00;80,00;920,00;2000,50;5299,50\r\n');
    expect(text).toContain('Kısalan ay sayısı;2\r\n');
    expect(text).toContain('Toplam faiz farkı (özgün − yeni) (TRY);12345678901234567,89\r\n');
    expect(text.endsWith('Yeni toplam ödeme (ek ödeme dahil) (TRY);13000,00\r\n')).toBe(true);
  });

  it('sends no request to make the file', async () => {
    renderApp();
    await prepay();
    const before = server.requests.length;
    await userEvent.click(
      screen.getByRole('button', { name: 'Ek ödemeli planı CSV olarak indir' }),
    );
    expect(server.requests).toHaveLength(before);
  });

  it('keeps no download of the old plan once the loan it was made for is changed', async () => {
    renderApp();
    await prepay();
    await userEvent.click(
      screen.getByRole('button', { name: 'Ek ödemeli planı CSV olarak indir' }),
    );
    expect(await screen.findByText('Dosya indirildi.')).toBeTruthy();

    const term = screen.getByLabelText(/Vade/);
    await userEvent.clear(term);
    await userEvent.type(term, '3');
    expect(screen.queryByText('Dosya indirildi.')).toBeNull();
    expect(screen.queryByRole('button', { name: 'Ek ödemeli planı CSV olarak indir' })).toBeNull();
  });
});
