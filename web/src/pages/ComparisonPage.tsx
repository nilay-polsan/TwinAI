import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ProjectionNote, SampleDataBadge } from '../components/Badges';
import { ComparisonTable } from '../components/ComparisonTable';
import { ApiError, NetworkError, api, type Comparison } from '../lib/api';
import { tr } from '../lib/tr';

type Outcome =
  | { status: 'ok'; data: Comparison }
  | { status: 'invalid'; messages: string[] }
  | { status: 'network' }
  | { status: 'error' };

/** An outcome belongs to the request it answered; any other request key means "still loading". */
type Settled = Outcome & { key: string; ids: string };
type State = Settled | { status: 'loading' };

/** Read-only comparison of the saved scenarios named in the address (`?ids=a,b&reference=a`); every number comes from the server. */
export function ComparisonPage() {
  const [params, setParams] = useSearchParams();
  const idsText = params.get('ids') ?? '';
  const reference = params.get('reference') ?? undefined;
  const [settled, setSettled] = useState<Settled | null>(null);
  const [attempt, setAttempt] = useState(0);
  const key = `${idsText}|${reference ?? ''}|${String(attempt)}`;
  const current = settled?.key === key;
  const state: State = current ? settled : { status: 'loading' };
  // Changing only the reference keeps the last answer on screen while the new one loads, so the selector (and the
  // keyboard focus on it) is not torn down; the numbers dim and a status line says they are being refreshed.
  const refreshing =
    !current && settled?.status === 'ok' && settled.ids === idsText ? settled : null;

  useEffect(() => {
    let active = true;
    const ids = idsText.split(',').filter((id) => id !== '');
    api.compare(ids, reference).then(
      (data) => {
        if (active) setSettled({ key, ids: idsText, status: 'ok', data });
      },
      (error: unknown) => {
        if (!active) return;
        if (error instanceof ApiError && error.status === 400) {
          setSettled({
            key,
            ids: idsText,
            status: 'invalid',
            messages: Object.values(error.fieldErrors).flat(),
          });
        } else if (error instanceof NetworkError) {
          setSettled({ key, ids: idsText, status: 'network' });
        } else {
          setSettled({ key, ids: idsText, status: 'error' });
        }
      },
    );
    return () => {
      active = false;
    };
  }, [idsText, reference, attempt, key]);

  const shown = state.status === 'ok' ? state : refreshing;
  const backTo = state.status === 'invalid' ? '/' : `/?select=${idsText}`;

  return (
    <div className="mx-auto flex max-w-6xl flex-col gap-6">
      <header className="flex flex-col gap-2">
        <div className="flex flex-wrap items-center gap-3">
          <h1 className="text-2xl font-semibold">{tr.compare.title}</h1>
          <SampleDataBadge />
          <ProjectionNote />
        </div>
        <p>{tr.compare.intro}</p>
        <Link
          to={backTo}
          className="self-start rounded border border-slate-600 px-3 py-1 hover:bg-slate-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
        >
          {tr.compare.back}
        </Link>
      </header>

      {state.status === 'loading' && !refreshing && (
        <p role="status" aria-live="polite">
          {tr.compare.loading}
        </p>
      )}

      {state.status === 'invalid' && (
        <div role="alert" className="font-medium text-red-800">
          <p>{tr.compare.invalid}</p>
          <ul className="list-disc pl-6">
            {state.messages.map((m) => (
              <li key={m}>{m}</li>
            ))}
          </ul>
        </div>
      )}

      {(state.status === 'network' || state.status === 'error') && (
        <div className="flex flex-col items-start gap-2">
          <p role="alert" className="font-medium text-red-800">
            {state.status === 'network' ? tr.networkError : tr.unexpectedError}
          </p>
          <button
            type="button"
            onClick={() => {
              setAttempt((n) => n + 1);
            }}
            className="rounded bg-blue-700 px-4 py-2 font-medium text-white hover:bg-blue-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-900"
          >
            {tr.compare.retry}
          </button>
        </div>
      )}

      {shown && (
        <>
          <div className="flex items-center gap-3">
            <label htmlFor="reference" className="font-medium">
              {tr.compare.referenceLabel}
            </label>
            <select
              id="reference"
              value={reference ?? shown.data.referenceId}
              onChange={(event) => {
                setParams({ ids: idsText, reference: event.target.value });
              }}
              className="min-w-0 max-w-full rounded border border-slate-600 bg-white px-2 py-1 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
            >
              {shown.data.scenarios.map((c) => (
                <option key={c.scenario.id} value={c.scenario.id}>
                  {c.scenario.name}
                </option>
              ))}
            </select>
          </div>
          {refreshing && (
            <p role="status" aria-live="polite">
              {tr.compare.loading}
            </p>
          )}
          <div
            aria-busy={refreshing ? true : undefined}
            className={refreshing ? 'opacity-50' : undefined}
          >
            <ComparisonTable
              scenarios={shown.data.scenarios}
              referenceId={shown.data.referenceId}
            />
          </div>
        </>
      )}
    </div>
  );
}
