import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type { Point } from '../lib/api';
import { formatMoney } from '../lib/format';
import { ProjectionChart } from './ProjectionChart';

const GROWING: Point[] = [
  {
    years: 1,
    baseFundSizeTry: '110000000.00',
    scenarioFundSizeTry: '112000000.00',
    differenceTry: '2000000.00',
  },
  {
    years: 3,
    baseFundSizeTry: '135000000.00',
    scenarioFundSizeTry: '150000000.00',
    differenceTry: '15000000.00',
  },
  {
    years: 5,
    baseFundSizeTry: '160000000.00',
    scenarioFundSizeTry: '195000000.00',
    differenceTry: '35000000.00',
  },
];

function chart() {
  return screen.getByRole('img', { name: /1\. yıl.*5\. yıl/ });
}

function seriesPoints(svg: Element, series: 'base' | 'scenario'): string[] {
  const line = svg.querySelector(`polyline[data-series="${series}"]`);
  return (line?.getAttribute('points') ?? '').trim().split(/\s+/).filter(Boolean);
}

describe('ProjectionChart', () => {
  // CB-1
  it('draws one point per result point for each series, and only those', () => {
    render(<ProjectionChart points={GROWING} />);
    const svg = chart();

    expect(seriesPoints(svg, 'base')).toHaveLength(3);
    expect(seriesPoints(svg, 'scenario')).toHaveLength(3);
    expect(svg.querySelectorAll('[data-marker="base"]')).toHaveLength(3);
    expect(svg.querySelectorAll('[data-marker="scenario"]')).toHaveLength(3);
  });

  // CB-1 (review round 1: the axis must not be cut off)
  it('starts the vertical axis at zero, so a value twice as large is drawn twice as high', () => {
    const one: Point[] = [
      {
        years: 1,
        baseFundSizeTry: '100.00',
        scenarioFundSizeTry: '200.00',
        differenceTry: '100.00',
      },
    ];
    render(<ProjectionChart points={one} />);
    const svg = screen.getByRole('img', { name: /Fon büyüklüğü/ });
    const baseline = 20 + (240 - 20 - 36); // TOP + PLOT_HEIGHT of the component
    const heightOf = (series: 'base' | 'scenario') => {
      const [, py = NaN] = (seriesPoints(svg, series)[0] ?? '').split(',').map(Number);
      return baseline - py;
    };

    expect(heightOf('scenario') / heightOf('base')).toBeCloseTo(2, 1);
  });

  // CB-1
  it('rises to the right: later and larger values sit higher on the screen', () => {
    render(<ProjectionChart points={GROWING} />);
    const pairs = seriesPoints(chart(), 'scenario').map((p) => {
      const [px = NaN, py = NaN] = p.split(',').map(Number);
      return { px, py };
    });

    expect(pairs).toHaveLength(3);
    for (let i = 1; i < pairs.length; i += 1) {
      expect(pairs[i]?.px).toBeGreaterThan(pairs[i - 1]?.px ?? Infinity);
      expect(pairs[i]?.py).toBeLessThan(pairs[i - 1]?.py ?? -Infinity);
    }
  });

  // CB-1
  it('writes the last value of each series with the money format, straight from the given texts', () => {
    render(<ProjectionChart points={GROWING} />);
    const svg = chart();

    expect(within(svg).getByText(formatMoney('195000000.00'))).toBeInTheDocument();
    expect(within(svg).getByText(formatMoney('160000000.00'))).toBeInTheDocument();
    for (const years of [1, 3, 5]) {
      expect(within(svg).getByText(`${String(years)}. yıl`)).toBeInTheDocument();
    }
  });

  // CB-2
  it('is an image with a name that says the year range, and has a visible legend', () => {
    render(<ProjectionChart points={GROWING} />);

    expect(chart()).toHaveAccessibleName(/1\. yıl.*5\. yıl/);
    const legend = screen.getByRole('list', { name: /gösterge/i });
    expect(within(legend).getByText('Baz')).toBeInTheDocument();
    expect(within(legend).getByText('Aidat artışlı')).toBeInTheDocument();
  });

  // CB-2: not by colour alone
  it('tells the series apart by line style and marker shape, not by colour alone', () => {
    render(<ProjectionChart points={GROWING} />);
    const svg = chart();

    const base = svg.querySelector('polyline[data-series="base"]');
    const scenario = svg.querySelector('polyline[data-series="scenario"]');
    expect(base?.getAttribute('stroke-dasharray')).toBeTruthy();
    expect(scenario?.getAttribute('stroke-dasharray')).toBeFalsy();
    expect(svg.querySelector('circle[data-marker="scenario"]')).not.toBeNull();
    expect(svg.querySelector('rect[data-marker="base"]')).not.toBeNull();
  });

  // CB-2
  it.each([
    [
      'flat series',
      [
        {
          years: 1,
          baseFundSizeTry: '100.00',
          scenarioFundSizeTry: '100.00',
          differenceTry: '0.00',
        },
        {
          years: 3,
          baseFundSizeTry: '100.00',
          scenarioFundSizeTry: '100.00',
          differenceTry: '0.00',
        },
      ] satisfies Point[],
    ],
    [
      'a shrinking scenario (negative difference)',
      [
        {
          years: 1,
          baseFundSizeTry: '100.00',
          scenarioFundSizeTry: '90.00',
          differenceTry: '-10.00',
        },
        {
          years: 5,
          baseFundSizeTry: '120.00',
          scenarioFundSizeTry: '60.00',
          differenceTry: '-60.00',
        },
      ] satisfies Point[],
    ],
    [
      'a single point',
      [
        {
          years: 1,
          baseFundSizeTry: '100.00',
          scenarioFundSizeTry: '110.00',
          differenceTry: '10.00',
        },
      ] satisfies Point[],
    ],
  ])('never produces NaN or Infinity for %s', (_name, points) => {
    const { container } = render(<ProjectionChart points={points} />);
    const markup = container.innerHTML;

    expect(markup).not.toMatch(/NaN|Infinity/);
    expect(container.querySelector('svg')).not.toBeNull();
  });

  // CB-1
  it('draws nothing for no points', () => {
    const { container } = render(<ProjectionChart points={[]} />);

    expect(container).toBeEmptyDOMElement();
  });
});

describe('ProjectionChart area fill (spec 0036)', () => {
  it('draws a finite filled area under the scenario line and keeps the dashed base line', () => {
    const { container } = render(
      <ProjectionChart
        points={[
          {
            years: 1,
            baseFundSizeTry: '110.00',
            scenarioFundSizeTry: '120.00',
            differenceTry: '10.00',
          },
          {
            years: 3,
            baseFundSizeTry: '110.00',
            scenarioFundSizeTry: '100.00',
            differenceTry: '-10.00',
          },
          {
            years: 5,
            baseFundSizeTry: '110.00',
            scenarioFundSizeTry: '110.00',
            differenceTry: '0.00',
          },
        ]}
      />,
    );
    const area = container.querySelector('polygon[data-area="scenario"]');
    expect(area).not.toBeNull();
    expect(area?.getAttribute('points')).not.toMatch(/NaN|Infinity/);
    expect(
      container.querySelector('polyline[data-series="base"]')?.getAttribute('stroke-dasharray'),
    ).toBeTruthy();
  });
});

describe('ProjectionChart flat line gradient (spec 0036 review O-3)', () => {
  it('paints the scenario line with a gradient that works even when every value is equal', () => {
    const flat = [1, 3, 5].map((years) => ({
      years,
      baseFundSizeTry: '100.00',
      scenarioFundSizeTry: '100.00',
      differenceTry: '0.00',
    })) satisfies Point[];
    const { container } = render(<ProjectionChart points={flat} />);

    const line = container.querySelector('polyline[data-series="scenario"]');
    const gradientId = /url\(#(.+)\)/.exec(line?.getAttribute('stroke') ?? '')?.[1];
    const gradient = container.querySelector(`linearGradient[id="${gradientId ?? ''}"]`);

    // A bounding-box gradient is not drawn on a zero-height horizontal line.
    expect(gradient?.getAttribute('gradientUnits')).toBe('userSpaceOnUse');
  });
});

describe('ProjectionChart glow (spec 0041)', () => {
  const flat = [1, 3, 5].map((years) => ({
    years,
    baseFundSizeTry: '100.00',
    scenarioFundSizeTry: '100.00',
    differenceTry: '0.00',
  })) satisfies Point[];

  it('draws a decorative glow line under the scenario line, without adding a second data series', () => {
    const { container } = render(<ProjectionChart points={GROWING} />);

    const glow = container.querySelector('polyline[data-glow="scenario"]');
    const line = container.querySelector('polyline[data-series="scenario"]');
    expect(glow).not.toBeNull();
    expect(glow?.getAttribute('aria-hidden')).toBe('true');
    expect(glow?.getAttribute('points')).toBe(line?.getAttribute('points'));
    expect(container.querySelectorAll('polyline[data-series]')).toHaveLength(2);
  });

  it('measures the gradients and the glow filter in the drawing, not in the line box, so a flat line is still painted', () => {
    const { container } = render(<ProjectionChart points={flat} />);

    for (const gradient of container.querySelectorAll('linearGradient')) {
      expect(gradient.getAttribute('gradientUnits')).toBe('userSpaceOnUse');
    }
    // A filter on a box with no height (every value equal) draws nothing unless its area is given in drawing units.
    expect(container.querySelector('filter')?.getAttribute('filterUnits')).toBe('userSpaceOnUse');
    const glow = container.querySelector('polyline[data-glow="scenario"]');
    expect(glow?.getAttribute('filter')).toMatch(/^url\(#.+\)$/);
  });
});
