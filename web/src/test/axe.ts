import axe from 'axe-core';

// Spec 0076: the automated accessibility check (axe-core) the screens are scanned with.
//
// jsdom has no layout engine and no rendering, so the rules that need to measure the page cannot give a true answer there. 'color-contrast' is the
// one that matters: it reads the computed colours and the painted background, which jsdom does not paint, so it is switched OFF here and the
// contrast stays with the colour rules the tests already hold (text at least slate-700, error text at least rose-900, opaque cards). Every other
// rule of the WCAG 2.0, 2.1 and 2.2 level A and AA sets and axe's best-practice set runs as it is.
export const AXE_OPTIONS: axe.RunOptions = {
  runOnly: {
    type: 'tag',
    values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa', 'best-practice'],
  },
  rules: { 'color-contrast': { enabled: false } },
};

export interface Violation {
  id: string;
  impact: string;
  help: string;
  targets: string[];
}

/** Scans what is rendered now (the whole document by default) and returns every violation in a form that reads well in a failing test. */
export async function scan(context: axe.ElementContext = document): Promise<Violation[]> {
  const result = await axe.run(context, AXE_OPTIONS);
  return result.violations.map((v) => ({
    id: v.id,
    impact: v.impact ?? 'unknown',
    help: v.help,
    targets: v.nodes.map((n) => n.target.join(' ')),
  }));
}
