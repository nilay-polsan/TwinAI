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
      <header className="relative isolate flex flex-col gap-3 overflow-hidden rounded-2xl bg-linear-to-br from-indigo-600 via-violet-600 to-fuchsia-700 p-6 text-white shadow-lg shadow-violet-500/25 md:p-8">
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -top-20 -right-12 -z-10 size-64 rounded-full bg-white/15 blur-3xl"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -bottom-24 left-1/3 -z-10 size-56 rounded-full bg-cyan-300/25 blur-3xl"
        />
        <div className="flex flex-wrap items-center gap-3">
          <h1 className="text-3xl font-bold tracking-tight">{tr.compare.title}</h1>
          <SampleDataBadge />
          <span className="rounded-full bg-white/90 px-3 py-0.5">
            <ProjectionNote />
          </span>
        </div>
        <p className="max-w-3xl text-indigo-50">{tr.compare.intro}</p>
        <Link
          to={backTo}
          className="self-start rounded-xl bg-white px-4 py-2 text-sm font-semibold text-indigo-900 shadow-md transition hover:bg-indigo-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white motion-safe:active:scale-95"
        >
          {tr.compare.back}
        </Link>
      </header>

      {state.status === 'loading' && !refreshing && (
        <p
          role="status"
          aria-live="polite"
          className="flex items-center gap-3 rounded-2xl border border-slate-200 bg-white p-4 text-slate-700 shadow-sm"
        >
          <span
            aria-hidden="true"
            className="size-4 shrink-0 rounded-full border-2 border-indigo-200 border-t-indigo-600 motion-safe:animate-spin"
          />
          {tr.compare.loading}
        </p>
      )}

      {state.status === 'invalid' && (
        <div
          role="alert"
          className="rounded-2xl border border-rose-200 bg-rose-50 p-4 font-medium text-rose-900"
        >
          <p>{tr.compare.invalid}</p>
          <ul className="list-disc pl-6">
            {state.messages.map((m) => (
              <li key={m}>{m}</li>
            ))}
          </ul>
        </div>
      )}

      {(state.status === 'network' || state.status === 'error') && (
        <div className="flex flex-col items-start gap-3 rounded-2xl border border-rose-200 bg-rose-50 p-4">
          <p role="alert" className="font-medium text-rose-900">
            {state.status === 'network' ? tr.networkError : tr.unexpectedError}
          </p>
          <button
            type="button"
            onClick={() => {
              setAttempt((n) => n + 1);
            }}
            className="rounded-xl bg-indigo-600 px-5 py-2 font-medium text-white shadow-sm transition hover:bg-indigo-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-700 motion-safe:active:scale-95"
          >
            {tr.compare.retry}
          </button>
        </div>
      )}

      {shown && (
        <>
          <div className="flex flex-wrap items-center gap-3 rounded-2xl border border-violet-200 bg-violet-50/60 px-4 py-3 shadow-sm">
            <label htmlFor="reference" className="font-semibold text-violet-950">
              {tr.compare.referenceLabel}
            </label>
            <select
              id="reference"
              value={reference ?? shown.data.referenceId}
              onChange={(event) => {
                setParams({ ids: idsText, reference: event.target.value });
              }}
              className="max-w-full min-w-0 rounded-xl border border-violet-300 bg-white px-3 py-2 text-slate-900 shadow-sm focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-600"
            >
              {shown.data.scenarios.map((c) => (
                <option key={c.scenario.id} value={c.scenario.id}>
                  {c.scenario.name}
                </option>
              ))}
            </select>
          </div>
          {refreshing && (
            <p role="status" aria-live="polite" className="text-sm text-slate-600">
              {tr.compare.loading}
            </p>
          )}
          <div
            aria-busy={refreshing ? true : undefined}
            className={refreshing ? 'opacity-50 transition-opacity' : undefined}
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
