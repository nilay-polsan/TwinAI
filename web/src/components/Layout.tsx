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
    <div className="flex min-h-screen flex-col bg-linear-to-br from-slate-50 via-white to-indigo-50/70 text-slate-900 md:flex-row">
      {/* Below 768 px a strip across the top (name + the one menu item); from 768 px the sidebar. */}
      <aside className="flex flex-wrap items-center gap-x-6 gap-y-2 bg-slate-950 px-4 py-3 text-white md:sticky md:top-0 md:block md:h-screen md:w-64 md:shrink-0 md:px-4 md:py-6">
        <div className="flex items-center gap-3 md:mb-8 md:px-2">
          <span
            aria-hidden="true"
            className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-linear-to-br from-indigo-400 to-indigo-600 shadow-lg shadow-indigo-950/50"
          >
            <svg viewBox="0 0 24 24" className="size-5 fill-none stroke-white stroke-2">
              <path
                d="M4 19V5m0 14h16M8 15l4-4 3 3 5-6"
                strokeLinecap="round"
                strokeLinejoin="round"
              />
            </svg>
          </span>
          <p className="text-lg font-semibold tracking-tight">{tr.appName}</p>
        </div>
        <nav aria-label={tr.nav.label}>
          <NavLink
            to="/"
            end
            className="flex items-center gap-3 rounded-xl px-3 py-2.5 text-slate-300 hover:bg-white/10 hover:text-white focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white motion-safe:transition-colors aria-[current=page]:bg-indigo-600 aria-[current=page]:text-white aria-[current=page]:shadow-md aria-[current=page]:shadow-indigo-950/40"
          >
            <svg
              aria-hidden="true"
              viewBox="0 0 24 24"
              className="size-5 shrink-0 fill-none stroke-current stroke-2"
            >
              <path
                d="M4 20V10m6 10V4m6 16v-7m4 7H2"
                strokeLinecap="round"
                strokeLinejoin="round"
              />
            </svg>
            <span>{tr.nav.simulation}</span>
          </NavLink>
        </nav>
      </aside>
      <div className="min-w-0 flex-1">
        <header className="sticky top-0 z-10 flex flex-wrap items-center justify-end gap-x-4 gap-y-2 border-b border-slate-200 bg-white/80 px-4 py-3 backdrop-blur md:px-8">
          <span className="flex min-w-0 items-center gap-2.5">
            <span
              aria-hidden="true"
              className="flex size-8 shrink-0 items-center justify-center rounded-full bg-indigo-100 text-sm font-semibold text-indigo-700"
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
            className="rounded-xl border border-slate-300 bg-white px-3.5 py-1.5 font-medium text-slate-700 shadow-sm hover:bg-slate-100 hover:text-slate-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 motion-safe:transition-colors"
          >
            {tr.logout}
          </button>
        </header>
        {logoutFailed && (
          <p role="alert" className="px-4 pt-2 font-medium text-rose-800 md:px-8">
            {tr.logoutFailed}
          </p>
        )}
        <main className="p-4 md:p-8">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
