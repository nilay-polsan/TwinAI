import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type { Point } from '../lib/api';
import { formatMoney } from '../lib/format';
import { ResultTiles } from './ResultTiles';

const points: Point[] = [
  {
    years: 1,
    baseFundSizeTry: '110000000.00',
    scenarioFundSizeTry: '120000000.00',
    differenceTry: '10000000.00',
  },
  {
    years: 3,
    baseFundSizeTry: '130000000.00',
    scenarioFundSizeTry: '150000000.00',
    differenceTry: '20000000.00',
  },
  {
    years: 5,
    baseFundSizeTry: '160000000.00',
    scenarioFundSizeTry: '195000000.00',
    differenceTry: '35000000.00',
  },
];

describe('ResultTiles', () => {
  it('writes one tile per point with the year and both amounts from the original text', () => {
    render(<ResultTiles points={points} />);
    const list = screen.getByRole('list', { name: 'Yıllara göre fon büyüklüğü özeti' });
    const tiles = within(list).getAllByRole('listitem');
    expect(tiles).toHaveLength(3);
    for (const [i, p] of points.entries()) {
      const tile = tiles[i];
      expect(tile).toBeDefined();
      if (!tile) continue;
      expect(within(tile).getByText(`${String(p.years)}. yıl`)).toBeInTheDocument();
      expect(within(tile).getByText(formatMoney(p.scenarioFundSizeTry))).toBeInTheDocument();
      expect(within(tile).getByText(formatMoney(p.baseFundSizeTry))).toBeInTheDocument();
      expect(within(tile).getByText('Aidat artışlı')).toBeInTheDocument();
      expect(within(tile).getByText('Baz')).toBeInTheDocument();
    }
  });

  it('colours a tile by its position, never by its value', () => {
    const swapped = points.map((p) => ({
      ...p,
      scenarioFundSizeTry: '1.00',
      baseFundSizeTry: '999999999.00',
    }));
    const a = render(<ResultTiles points={points} />);
    const first = [...a.container.querySelectorAll('li')].map((li) => li.dataset.tone);
    a.unmount();
    const b = render(<ResultTiles points={swapped} />);
    const second = [...b.container.querySelectorAll('li')].map((li) => li.dataset.tone);
    expect(first).toEqual(second);
    expect(new Set(first).size).toBe(3);
  });

  it('renders nothing for no points', () => {
    const { container } = render(<ResultTiles points={[]} />);
    expect(container).toBeEmptyDOMElement();
  });
});
