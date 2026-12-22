import { formatRatioAsPercent } from '../lib/format';
import { tr } from '../lib/tr';

/** The effective yearly rate (spec 0053): the server's ratio text moved to a percentage, with what it means. It computes nothing. */
export function LoanEffectiveRate({ rate }: { rate: string }) {
  const t = tr.loan.effective;
  return (
    <div className="flex flex-col gap-1">
      <p className="text-lg font-semibold text-slate-900 tabular-nums">{`${t.label}: ${formatRatioAsPercent(rate)}`}</p>
      <p className="text-sm text-slate-700">{t.note}</p>
    </div>
  );
}
