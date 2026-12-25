import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import { installFakeServer, type FakeServer } from '../test/fakeServer';

// Spec 0060: the aging CSV carries the late interest the server sent when a late rate was typed, and is what it was without one.
let server: FakeServer;
let blobs: Blob[];

beforeEach(() => {
  server = installFakeServer();
  server.signedIn = true;
  blobs = [];
  URL.createObjectURL = vi.fn((blob: Blob) => {
    blobs.push(blob);
    return `blob:test/${String(blobs.length)}`;
  });
  URL.revokeObjectURL = vi.fn();
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
});

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

async function agingCsvText(lateRate?: string): Promise<string> {
  render(
    <MemoryRouter initialEntries={['/borrowing']}>
      <App />
    </MemoryRouter>,
  );
  await userEvent.click(await screen.findByRole('button', { name: 'Hesapla' }));
  await screen.findByRole('table');
  if (lateRate !== undefined) {
    const field = await screen.findByLabelText('Gecikme faizi oranı (%, isteğe bağlı)');
    await userEvent.clear(field);
    await userEvent.type(field, lateRate);
  }
  await userEvent.click(await screen.findByRole('button', { name: 'Yaşlandırmayı hesapla' }));
  await screen.findByRole('region', { name: 'Gecikme dilimleri tablosu (kaydırılabilir)' });
  await userEvent.click(screen.getByRole('button', { name: 'Yaşlandırmayı CSV olarak indir' }));
  const blob = blobs.at(-1);
  if (!blob) throw new Error('no file was offered');
  return new TextDecoder('utf-8', { ignoreBOM: true }).decode(await blob.arrayBuffer());
}

describe('Yaşlandırma CSV gecikme faizi (spec 0060)', () => {
  it('has the late-interest column and totals when a late rate was typed', async () => {
    const text = await agingCsvText('3');
    expect(text).toContain('Dilim;Tutar (TRY);Taksit sayısı;Gecikme faizi (TRY)\r\n');
    expect(text).toContain('1–30 gün;1000,50;1;30,00\r\n');
    expect(text).toContain('90+ gün;12345678901234567,89;3;270,50\r\n');
    expect(text).toContain('Toplam gecikme faizi (TRY);360,50\r\n');
    expect(text.endsWith('Gecikme faizi dahil toplam (TRY);20361,00\r\n')).toBe(true);
  });

  it('is unchanged when no late rate was typed', async () => {
    const text = await agingCsvText();
    expect(text).toContain('Dilim;Tutar (TRY);Taksit sayısı\r\n');
    expect(text).not.toContain('Gecikme faizi');
    expect(text.endsWith('Plana göre kalan anapara (TRY);5000,00\r\n')).toBe(true);
  });
});
