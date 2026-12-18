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
    <div className="relative isolate mx-auto flex max-w-6xl flex-col gap-6">
      {/* A colourful backdrop for this page only: decorative, fixed to the window, clipped (no scrolling, no clicks). */}
      <div
        aria-hidden="true"
        className="pointer-events-none fixed inset-y-0 right-0 left-0 -z-10 overflow-hidden md:left-64"
      >
        <div className="absolute -top-24 -left-24 size-[34rem] rounded-full bg-indigo-400/45 blur-3xl" />
        <div className="absolute top-1/4 -right-32 size-[36rem] rounded-full bg-fuchsia-400/40 blur-3xl" />
        <div className="absolute -bottom-32 left-1/4 size-[34rem] rounded-full bg-cyan-400/40 blur-3xl" />
        <div className="absolute top-2/3 -right-24 size-[26rem] rounded-full bg-violet-500/30 blur-3xl" />
      </div>
      <header className="relative isolate flex flex-col gap-3 overflow-hidden rounded-3xl bg-linear-to-br from-indigo-600 via-violet-600 to-fuchsia-700 p-6 text-white shadow-xl shadow-violet-500/30 ring-1 ring-white/20 md:p-8">
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -top-20 -right-12 -z-10 size-64 rounded-full bg-white/10 blur-3xl"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -bottom-24 left-1/3 -z-10 size-56 rounded-full bg-cyan-300/15 blur-3xl"
        />
        <div className="flex flex-wrap items-center gap-3">
          <span
            aria-hidden="true"
            className="grid size-11 shrink-0 place-items-center rounded-2xl bg-white/20 ring-1 ring-white/30"
          >
            <svg viewBox="0 0 24 24" className="size-6 fill-none stroke-white" strokeWidth="1.8">
              <path d="M4 6h7v12H4zM13 10h7v8h-7zM13 4h7v3h-7z" strokeLinejoin="round" />
            </svg>
          </span>
          <h1 className="text-3xl font-bold tracking-tight">{tr.compare.title}</h1>
          <SampleDataBadge />
          <span className="rounded-full bg-white/90 px-3 py-0.5">
            <ProjectionNote />
          </span>
        </div>
        <p className="max-w-3xl text-white">{tr.compare.intro}</p>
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
          className="flex items-center gap-3 rounded-2xl border border-white/70 bg-white/90 p-4 text-slate-800 shadow-lg ring-1 shadow-violet-500/10 ring-violet-200/60 backdrop-blur-xl"
        >
          <span
            aria-hidden="true"
            className="size-4 shrink-0 rounded-full border-2 border-indigo-200 border-t-indigo-600 motion-safe:animate-spin"
          />
          {tr.compare.loading}
        </p>
      )}
      {state.status === 'loading' && !refreshing && (
        <div
          aria-hidden="true"
          className="flex flex-col gap-3 rounded-3xl border border-white/70 bg-white/80 p-5 shadow-xl ring-1 shadow-violet-500/10 ring-violet-200/60 backdrop-blur-xl motion-safe:animate-pulse"
        >
          <div className="h-10 rounded-xl bg-linear-to-r from-indigo-200 via-violet-200 to-fuchsia-200" />
          <div className="h-6 rounded-lg bg-slate-200/80" />
          <div className="h-6 w-5/6 rounded-lg bg-slate-200/80" />
          <div className="h-6 w-2/3 rounded-lg bg-slate-200/80" />
        </div>
      )}

      {state.status === 'invalid' && (
        <div
          role="alert"
          className="rounded-2xl border border-l-4 border-rose-200 border-l-rose-600 bg-rose-50 p-4 font-medium text-rose-900 shadow-lg shadow-rose-500/10"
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
        <div className="flex flex-col items-start gap-3 rounded-2xl border border-l-4 border-rose-200 border-l-rose-600 bg-rose-50 p-4 shadow-lg shadow-rose-500/10">
          <p role="alert" className="font-medium text-rose-900">
            {state.status === 'network' ? tr.networkError : tr.unexpectedError}
          </p>
          <button
            type="button"
            onClick={() => {
              setAttempt((n) => n + 1);
            }}
            className="rounded-xl bg-linear-to-r from-indigo-600 to-violet-700 px-5 py-2 font-medium text-white shadow-md shadow-violet-500/30 transition hover:from-indigo-700 hover:to-violet-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-700 motion-safe:active:scale-95"
          >
            {tr.compare.retry}
          </button>
        </div>
      )}

      {shown && (
        <>
          <div className="flex flex-wrap items-center gap-3 rounded-2xl border border-white/70 bg-white/85 px-4 py-3 shadow-lg ring-1 shadow-violet-500/10 ring-violet-200/60 backdrop-blur-xl">
            <label htmlFor="reference" className="font-semibold text-violet-950">
              {tr.compare.referenceLabel}
            </label>
            <select
              id="reference"
              value={reference ?? shown.data.referenceId}
              onChange={(event) => {
                setParams({ ids: idsText, reference: event.target.value });
              }}
              className="max-w-full min-w-0 rounded-xl border-2 border-violet-200 bg-white px-3 py-2 text-slate-900 shadow-sm transition hover:border-violet-400 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-600"
            >
              {shown.data.scenarios.map((c) => (
                <option key={c.scenario.id} value={c.scenario.id}>
                  {c.scenario.name}
                </option>
              ))}
            </select>
          </div>
          {refreshing && (
            <p role="status" aria-live="polite" className="text-sm text-slate-700">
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
