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
type Settled = Outcome & { key: string };
type State = Settled | { status: 'loading' };

/** Read-only comparison of the saved scenarios named in the address (`?ids=a,b&reference=a`); every number comes from the server. */
export function ComparisonPage() {
  const [params, setParams] = useSearchParams();
  const idsText = params.get('ids') ?? '';
  const reference = params.get('reference') ?? undefined;
  const [settled, setSettled] = useState<Settled | null>(null);
  const [attempt, setAttempt] = useState(0);
  const key = `${idsText}|${reference ?? ''}|${String(attempt)}`;
  const state: State = settled?.key === key ? settled : { status: 'loading' };

  useEffect(() => {
    let active = true;
    const ids = idsText.split(',').filter((id) => id !== '');
    api.compare(ids, reference).then(
      (data) => {
        if (active) setSettled({ key, status: 'ok', data });
      },
      (error: unknown) => {
        if (!active) return;
        if (error instanceof ApiError && error.status === 400) {
          setSettled({ key, status: 'invalid', messages: Object.values(error.fieldErrors).flat() });
        } else if (error instanceof NetworkError) {
          setSettled({ key, status: 'network' });
        } else {
          setSettled({ key, status: 'error' });
        }
      },
    );
    return () => {
      active = false;
    };
  }, [idsText, reference, attempt, key]);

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

      {state.status === 'loading' && (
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

      {state.status === 'ok' && (
        <>
          <div className="flex items-center gap-3">
            <label htmlFor="reference" className="font-medium">
              {tr.compare.referenceLabel}
            </label>
            <select
              id="reference"
              value={state.data.referenceId}
              onChange={(event) => {
                setParams({ ids: idsText, reference: event.target.value });
              }}
              className="rounded border border-slate-600 bg-white px-2 py-1 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
            >
              {state.data.scenarios.map((c) => (
                <option key={c.scenario.id} value={c.scenario.id}>
                  {c.scenario.name}
                </option>
              ))}
            </select>
          </div>
          <ComparisonTable scenarios={state.data.scenarios} referenceId={state.data.referenceId} />
        </>
      )}
    </div>
  );
}
