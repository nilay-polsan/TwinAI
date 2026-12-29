import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type { LoanRow } from '../lib/api';
import { LoanSplitChart } from './LoanSplitChart';

// Spec 0079: the monthly instalment as a stacked area, the interest share below and the principal share above it. The chart draws the figures
// of the plan rows; the expected coordinates below are worked out here from the same viewBox numbers, not read back from the component.
const WIDTH = 360;
const HEIGHT = 240;
const LEFT = 20;
const RIGHT = 20;
const TOP = 28;
const BOTTOM = 36;
const PLOT_WIDTH = WIDTH - LEFT - RIGHT;
const PLOT_HEIGHT = HEIGHT - TOP - BOTTOM;
const BASE = TOP + PLOT_HEIGHT;

function row(month: number, installment: string, interest: string, principal: string): LoanRow {
  return {
    month,
    installmentTry: installment,
    interestTry: interest,
    principalTry: principal,
    remainingTry: '0',
  };
}

const THREE: LoanRow[] = [
  row(1, '1000', '120', '880'),
  row(2, '1000', '100', '900'),
  row(3, '1000', '80', '920'),
];

function points(element: Element | null): [number, number][] {
  const text = element?.getAttribute('points') ?? '';
  return text
    .trim()
    .split(/\s+/)
    .filter((p) => p.length > 0)
    .map((p) => {
      const [x, y] = p.split(',');
      return [Number(x), Number(y)];
    });
}

function chartOf(rows: LoanRow[]) {
  const { container } = render(<LoanSplitChart rows={rows} />);
  const svg = container.querySelector('svg[role="img"]');
  if (!svg) throw new Error('no chart');
  return { container, svg };
}

describe('Aylık ödemenin dağılımı grafiği (spec 0079)', () => {
  // CB-1: the rows become two stacked areas
  it('draws the interest share from the base line up and the principal share between it and the instalment', () => {
    const { svg } = chartOf(THREE);
    const ceiling = 1000 * 1.08;
    const y = (value: number) => TOP + PLOT_HEIGHT - (value / ceiling) * PLOT_HEIGHT;
    const x = (month: number) => LEFT + ((month - 1) / 2) * PLOT_WIDTH;

    const interest = points(svg.querySelector('polygon[data-area="interest"]'));
    const principal = points(svg.querySelector('polygon[data-area="principal"]'));

    // interest area: the base line, then the interest of each month, then back down to the base line
    expect(interest).toHaveLength(5);
    expect(interest[0]).toEqual([x(1), BASE]);
    expect(interest.at(-1)).toEqual([x(3), BASE]);
    [120, 100, 80].forEach((value, i) => {
      expect(interest[i + 1]?.[0]).toBeCloseTo(x(i + 1), 1);
      expect(interest[i + 1]?.[1]).toBeCloseTo(y(value), 1);
    });

    // principal area: the instalment of each month along the top, the interest of each month back along the bottom
    expect(principal).toHaveLength(6);
    [1000, 1000, 1000].forEach((value, i) => {
      expect(principal[i]?.[0]).toBeCloseTo(x(i + 1), 1);
      expect(principal[i]?.[1]).toBeCloseTo(y(value), 1);
    });
    [80, 100, 120].forEach((value, i) => {
      expect(principal[i + 3]?.[0]).toBeCloseTo(x(3 - i), 1);
      expect(principal[i + 3]?.[1]).toBeCloseTo(y(value), 1);
    });
  });

  it('puts the top of the stack at the instalment of each row, not at a sum made here', () => {
    // The instalment text differs from interest + principal on purpose: what is drawn is the server's instalment.
    const rows = [row(1, '500', '100', '300'), row(2, '500', '50', '300')];
    const { svg } = chartOf(rows);
    const ceiling = 500 * 1.08;
    const topY = TOP + PLOT_HEIGHT - (500 / ceiling) * PLOT_HEIGHT;
    const principal = points(svg.querySelector('polygon[data-area="principal"]'));
    expect(principal[0]?.[1]).toBeCloseTo(topY, 1);
    expect(principal[1]?.[1]).toBeCloseTo(topY, 1);
  });

  it('keeps the interest line flat for a simple-interest plan (the same interest every month)', () => {
    const rows = [
      row(1, '300', '100', '200'),
      row(2, '300', '100', '200'),
      row(3, '300', '100', '200'),
    ];
    const { svg } = chartOf(rows);
    const interest = points(svg.querySelector('polygon[data-area="interest"]'));
    const ys = interest.slice(1, -1).map((p) => p[1]);
    expect(new Set(ys).size).toBe(1);
  });

  it('shows a smaller interest share and a larger principal share as an annuity goes on', () => {
    const { svg } = chartOf(THREE);
    const interest = points(svg.querySelector('polygon[data-area="interest"]'));
    // the interest edge sinks towards the base line (larger y) month after month
    expect(interest[1]?.[1]).toBeLessThan(interest[2]?.[1] ?? 0);
    expect(interest[2]?.[1]).toBeLessThan(interest[3]?.[1] ?? 0);
  });

  // CB-2: every amount written is the server's text through formatMoney
  it('writes the highest instalment and the months from the rows, and nothing computed', () => {
    const { svg } = chartOf([
      row(1, '1234.5', '100', '1134.5'),
      row(2, '1234.5', '90', '1144.5'),
      row(12, '1234.5', '10', '1224.5'),
    ]);
    const texts = Array.from(svg.querySelectorAll('text')).map((t) => t.textContent);
    expect(texts).toEqual(['En yüksek taksit: 1.234,50', '1. ay', '12. ay']);
  });

  it('names the chart with the first and the last month shares as the server wrote them', () => {
    const { svg } = chartOf(THREE);
    expect(svg.getAttribute('aria-label')).toBe(
      'Aylık ödemenin faiz ve anapara payı: 1. ay faiz 120,00 TRY, anapara 880,00 TRY; 3. ay faiz 80,00 TRY, anapara 920,00 TRY',
    );
  });

  it('writes no NaN and draws no broken point for a figure that is not a number', () => {
    const { container } = chartOf([row(1, 'abc', 'x', 'y'), row(2, '1000', '50', '950')]);
    expect(container.innerHTML).not.toContain('NaN');
    expect(container.innerHTML).not.toContain('Infinity');
  });

  // CB-3: accessibility and the look rules
  it('is an image with a name, and the name does not collide with the remaining-debt chart', () => {
    chartOf(THREE);
    expect(screen.getByRole('img', { name: /faiz ve anapara payı/ })).toBeTruthy();
    expect(screen.queryByRole('img', { name: /Kalan borç/ })).toBeNull();
  });

  it('has a title and a legend naming both series, so colour is not the only carrier', () => {
    const { container } = chartOf(THREE);
    expect(screen.getByText('Aylık ödemenin dağılımı (TRY)')).toBeTruthy();
    expect(screen.getByText('Faiz payı')).toBeTruthy();
    expect(screen.getByText('Anapara payı')).toBeTruthy();
    // the interest area is hatched, the principal area is solid: a pattern, not only a hue
    const interest = container.querySelector('polygon[data-area="interest"]');
    const principal = container.querySelector('polygon[data-area="principal"]');
    expect(interest?.getAttribute('fill')).toMatch(/^url\(#.+\)$/);
    expect(principal?.getAttribute('fill')).toMatch(/^#[0-9a-f]{6}$/i);
    for (const swatch of container.querySelectorAll('li svg')) {
      expect(swatch.getAttribute('aria-hidden')).toBe('true');
    }
  });

  it('uses user-space patterns, no inline style, and text no lighter than slate-700', () => {
    const { container } = chartOf(THREE);
    expect(container.querySelector('[style]')).toBeNull();
    expect(container.querySelector('style')).toBeNull();
    for (const pattern of container.querySelectorAll('pattern')) {
      expect(pattern.getAttribute('patternUnits')).toBe('userSpaceOnUse');
    }
    for (const text of container.querySelectorAll('svg text')) {
      expect(['#334155', '#1e293b']).toContain(text.getAttribute('fill'));
    }
    // the colour class of the legend sits on the list that holds the items, the caption carries its own
    const colourClass = /text-slate-(700|800|900)|text-violet-900/;
    expect(container.querySelector('figcaption')?.className).toMatch(colourClass);
    expect(container.querySelector('ul')?.className).toMatch(colourClass);
  });

  it('says nothing that ranks the months or the series', () => {
    const { container } = chartOf(THREE);
    expect(container.textContent).not.toMatch(/en iyi|en kötü|en ucuz|önerilen|tavsiye/i);
  });

  // CB-4: print, narrow screens and the edges
  it('scales with its box and keeps together on a printed page', () => {
    const { container, svg } = chartOf(THREE);
    expect(svg.getAttribute('viewBox')).toBe(`0 0 ${String(WIDTH)} ${String(HEIGHT)}`);
    expect(svg.getAttribute('class')).toContain('w-full');
    expect(container.querySelector('figure')?.className).toContain('print:break-inside-avoid');
  });

  it('draws one stacked column for a one-row plan (a single-payment loan), no areas', () => {
    const { svg } = chartOf([row(1, '10500', '500', '10000')]);
    expect(svg.querySelector('polygon')).toBeNull();
    // one month is named once, not as the start and the end of a range
    expect(Array.from(svg.querySelectorAll('text')).map((t) => t.textContent)).toEqual([
      'En yüksek taksit: 10.500,00',
      '1. ay',
    ]);
    const interest = svg.querySelector('rect[data-bar="interest"]');
    const principal = svg.querySelector('rect[data-bar="principal"]');
    expect(interest).not.toBeNull();
    expect(principal).not.toBeNull();
    const ceiling = 10500 * 1.08;
    const unit = PLOT_HEIGHT / ceiling;
    expect(Number(interest?.getAttribute('height'))).toBeCloseTo(500 * unit, 1);
    expect(Number(principal?.getAttribute('height'))).toBeCloseTo(10000 * unit, 1);
    // the principal block sits on top of the interest block
    expect(
      Number(principal?.getAttribute('y')) + Number(principal?.getAttribute('height')),
    ).toBeCloseTo(Number(interest?.getAttribute('y')), 1);
    expect(svg.getAttribute('aria-label')).toBe(
      'Aylık ödemenin faiz ve anapara payı: 1. ay faiz 500,00 TRY, anapara 10.000,00 TRY',
    );
  });

  it('draws a valid 360-month plan inside its box', () => {
    const rows = Array.from({ length: 360 }, (_, i) =>
      row(i + 1, '1000', String(900 - i), String(100 + i)),
    );
    const { svg } = chartOf(rows);
    const interest = points(svg.querySelector('polygon[data-area="interest"]'));
    const principal = points(svg.querySelector('polygon[data-area="principal"]'));
    expect(interest).toHaveLength(362);
    expect(principal).toHaveLength(720);
    for (const [px, py] of [...interest, ...principal]) {
      expect(px).toBeGreaterThanOrEqual(LEFT - 0.1);
      expect(px).toBeLessThanOrEqual(LEFT + PLOT_WIDTH + 0.1);
      expect(py).toBeGreaterThanOrEqual(TOP - 0.1);
      expect(py).toBeLessThanOrEqual(BASE + 0.1);
    }
  });

  it('renders nothing for a plan without rows', () => {
    const { container } = render(<LoanSplitChart rows={[]} />);
    expect(container.firstChild).toBeNull();
  });
});
