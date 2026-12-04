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

  return (
    <div className="flex min-h-screen flex-col bg-slate-50 text-slate-900 md:flex-row">
      {/* Below 768 px a strip across the top (name + the one menu item); from 768 px the sidebar. */}
      <aside className="flex flex-wrap items-center gap-x-6 gap-y-2 bg-slate-900 px-4 py-3 text-white md:block md:w-56 md:shrink-0 md:p-4">
        <p className="text-lg font-semibold md:mb-6">{tr.appName}</p>
        <nav aria-label={tr.nav.label}>
          <NavLink
            to="/"
            end
            className="block rounded px-3 py-2 hover:bg-slate-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white aria-[current=page]:bg-blue-700"
          >
            {tr.nav.simulation}
          </NavLink>
        </nav>
      </aside>
      <div className="min-w-0 flex-1">
        <header className="flex flex-wrap items-center justify-end gap-x-4 gap-y-2 border-b border-slate-300 bg-white px-4 py-3 md:px-6">
          <span className="min-w-0 [overflow-wrap:anywhere]">{state.username}</span>
          <button
            type="button"
            onClick={() => {
              setLogoutFailed(false);
              logout().catch(() => {
                setLogoutFailed(true);
              });
            }}
            className="rounded border border-slate-600 px-3 py-1 hover:bg-slate-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700"
          >
            {tr.logout}
          </button>
        </header>
        {logoutFailed && (
          <p role="alert" className="px-4 pt-2 font-medium text-red-800 md:px-6">
            {tr.logoutFailed}
          </p>
        )}
        <main className="p-4 md:p-6">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
