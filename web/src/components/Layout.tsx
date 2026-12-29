import { useState } from 'react';
import { NavLink, Navigate, Outlet } from 'react-router-dom';
import { useAuth } from '../lib/auth';
import { tr } from '../lib/tr';

/** Signed-in shell: sidebar with the one working menu item, user and sign-out. Anonymous visitors are redirected. */
export function Layout() {
  const { state, logout } = useAuth();
  const [logoutFailed, setLogoutFailed] = useState(false);

  if (state.status === 'loading') {
    return (
      <p role="status" className="p-6">
        {tr.loading}
      </p>
    );
  }
  if (state.status === 'anonymous') {
    return <Navigate to="/login" replace />;
  }

  const initial = (Array.from(state.username.trim())[0] ?? '').toLocaleUpperCase('tr-TR');

  return (
    <div className="relative isolate flex min-h-screen flex-col text-slate-900 md:flex-row print:block print:min-h-0">
      {/* Aurora: sabit (kaymayan) renkli zemin ve üç bulanık leke; yalnızca dekoratif, hareket yalnızca hareket tercihine saygılı. */}
      <div
        aria-hidden="true"
        className="pointer-events-none fixed inset-0 -z-10 overflow-hidden bg-aurora print:hidden"
      >
        <span className="absolute -top-40 -left-40 size-176 rounded-full bg-indigo-400/24 blur-3xl motion-safe:will-change-transform motion-safe:animate-aurora-a" />
        <span className="absolute top-1/4 -right-48 size-160 rounded-full bg-fuchsia-400/28 blur-3xl motion-safe:will-change-transform motion-safe:animate-aurora-b" />
        <span className="absolute -bottom-48 left-1/4 size-184 rounded-full bg-cyan-300/40 blur-3xl motion-safe:will-change-transform motion-safe:animate-aurora-c" />
      </div>
      {/* Below 768 px a strip across the top (name + the one menu item); from 768 px the sidebar. */}
      <aside className="glass-dark relative isolate z-20 print:hidden flex flex-wrap items-center gap-x-6 gap-y-2 overflow-hidden border-b px-4 py-3 text-white md:sticky md:top-0 md:block md:h-screen md:w-64 md:shrink-0 md:border-r md:border-b-0 md:px-4 md:py-6">
        <span
          aria-hidden="true"
          className="pointer-events-none absolute -top-16 -left-16 -z-10 size-56 rounded-full bg-indigo-500/40 blur-3xl"
        />
        <span
          aria-hidden="true"
          className="pointer-events-none absolute -right-20 bottom-0 -z-10 hidden size-64 rounded-full bg-fuchsia-500/30 blur-3xl md:block"
        />
        <div className="flex items-center gap-3 md:mb-8 md:px-2">
          <span
            aria-hidden="true"
            className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-linear-to-br from-cyan-400 via-indigo-500 to-fuchsia-500 shadow-lg shadow-fuchsia-950/50"
          >
            <svg viewBox="0 0 24 24" className="size-5 fill-none stroke-white stroke-2">
              <path
                d="M4 19V5m0 14h16M8 15l4-4 3 3 5-6"
                strokeLinecap="round"
                strokeLinejoin="round"
              />
            </svg>
          </span>
          <p className="gradient-text text-lg font-semibold tracking-tight">{tr.appName}</p>
        </div>
        <nav aria-label={tr.nav.label}>
          <NavLink
            to="/"
            end
            className="flex items-center gap-3 rounded-xl px-3 py-2.5 text-indigo-100 hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white motion-safe:transition-colors aria-[current=page]:bg-linear-to-r aria-[current=page]:from-indigo-600 aria-[current=page]:to-fuchsia-700 aria-[current=page]:text-white aria-[current=page]:shadow-lg aria-[current=page]:shadow-fuchsia-950/40"
          >
            <span
              aria-hidden="true"
              className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-linear-to-br from-cyan-400 to-indigo-500 shadow-md shadow-indigo-950/40"
            >
              <svg viewBox="0 0 24 24" className="size-4 fill-none stroke-white stroke-2">
                <path
                  d="M4 20V10m6 10V4m6 16v-7m4 7H2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              </svg>
            </span>
            <span>{tr.nav.simulation}</span>
          </NavLink>
          <NavLink
            to="/borrowing"
            className="mt-1 flex items-center gap-3 rounded-xl px-3 py-2.5 text-indigo-100 hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white motion-safe:transition-colors aria-[current=page]:bg-linear-to-r aria-[current=page]:from-indigo-600 aria-[current=page]:to-fuchsia-700 aria-[current=page]:text-white aria-[current=page]:shadow-lg aria-[current=page]:shadow-fuchsia-950/40"
          >
            <span
              aria-hidden="true"
              className="flex size-8 shrink-0 items-center justify-center rounded-lg bg-linear-to-br from-fuchsia-400 to-orange-400 shadow-md shadow-fuchsia-950/40"
            >
              <svg viewBox="0 0 24 24" className="size-4 fill-none stroke-white stroke-2">
                <path
                  d="M3 8h18M3 8l2-3h14l2 3M5 8v10h14V8M9 12h6M9 15h4"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              </svg>
            </span>
            <span>{tr.nav.borrowing}</span>
          </NavLink>
        </nav>
      </aside>
      <div className="min-w-0 flex-1">
        <header className="glass-bar sticky top-0 z-10 print:hidden flex flex-wrap items-center justify-end gap-x-4 gap-y-2 border-b px-4 py-3 shadow-sm shadow-indigo-900/5 md:px-8">
          <span className="flex min-w-0 items-center gap-2.5">
            <span
              aria-hidden="true"
              className="flex size-8 shrink-0 items-center justify-center rounded-full bg-linear-to-br from-indigo-500 to-fuchsia-600 text-sm font-semibold text-white shadow-md shadow-fuchsia-500/30"
            >
              {initial}
            </span>
            <span className="min-w-0 font-medium [overflow-wrap:anywhere]">{state.username}</span>
          </span>
          <button
            type="button"
            onClick={() => {
              setLogoutFailed(false);
              logout().catch(() => {
                setLogoutFailed(true);
              });
            }}
            className="rounded-xl border border-indigo-200 bg-white px-3.5 py-1.5 font-medium text-indigo-800 shadow-sm hover:border-fuchsia-300 hover:bg-fuchsia-50 hover:text-fuchsia-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 motion-safe:transition-colors"
          >
            {tr.logout}
          </button>
          <span
            aria-hidden="true"
            className="pointer-events-none absolute inset-x-0 bottom-0 h-0.5 bg-linear-to-r from-indigo-500 via-fuchsia-500 to-cyan-400"
          />
        </header>
        {logoutFailed && (
          <p role="alert" className="px-4 pt-2 font-medium text-rose-900 md:px-8 print:hidden">
            {tr.logoutFailed}
          </p>
        )}
        <main className="p-4 md:p-8 print:p-0">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
