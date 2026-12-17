import { useState, type SubmitEvent } from 'react';
import { Navigate, useNavigate } from 'react-router-dom';
import { Field } from '../components/Field';
import { ApiError, NetworkError } from '../lib/api';
import { useAuth } from '../lib/auth';
import { tr } from '../lib/tr';

export function LoginPage() {
  const { state, login } = useAuth();
  const navigate = useNavigate();
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (state.status === 'authenticated') {
    return <Navigate to="/" replace />;
  }

  function submit(event: SubmitEvent) {
    event.preventDefault();
    setSubmitting(true);
    setError(null);
    login(username, password).then(
      () => {
        void navigate('/', { replace: true });
      },
      (err: unknown) => {
        setSubmitting(false);
        setError(
          err instanceof ApiError && err.status === 401
            ? tr.login.invalid
            : err instanceof NetworkError
              ? tr.networkError
              : tr.unexpectedError,
        );
      },
    );
  }

  return (
    <main className="relative isolate flex min-h-screen items-center justify-center overflow-hidden bg-linear-to-br from-indigo-50 via-slate-50 to-sky-100 p-4 text-slate-900 sm:p-6">
      {/* Decoration only: soft colour blobs drawn with CSS, hidden from assistive technology. */}
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10">
        <div className="absolute -top-24 -left-24 size-80 rounded-full bg-indigo-300/40 blur-3xl" />
        <div className="absolute -right-24 -bottom-24 size-96 rounded-full bg-sky-300/40 blur-3xl" />
      </div>
      <div className="flex w-full max-w-sm flex-col gap-6">
        <div className="flex items-center gap-3">
          <span
            aria-hidden="true"
            className="flex size-10 items-center justify-center rounded-xl bg-indigo-600 text-lg font-bold text-white shadow-sm"
          >
            P
          </span>
          <h1 className="text-2xl font-semibold tracking-tight text-slate-900">{tr.appName}</h1>
        </div>
        <form
          onSubmit={submit}
          className="flex flex-col gap-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-xl shadow-indigo-900/5 sm:p-8"
          aria-labelledby="login-title"
        >
          <h2 id="login-title" className="text-lg font-semibold tracking-tight">
            {tr.login.title}
          </h2>
          <Field
            label={tr.login.username}
            value={username}
            onChange={setUsername}
            autoComplete="username"
          />
          <Field
            label={tr.login.password}
            value={password}
            onChange={setPassword}
            type="password"
            autoComplete="current-password"
          />
          {error && (
            <p
              role="alert"
              className="rounded-xl border border-rose-200 bg-rose-50 px-3 py-2 text-sm font-medium text-rose-900"
            >
              {error}
            </p>
          )}
          <button
            type="submit"
            disabled={submitting}
            className="rounded-xl bg-indigo-600 px-4 py-2.5 font-semibold text-white shadow-sm hover:bg-indigo-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-700 active:bg-indigo-800 disabled:cursor-wait disabled:bg-indigo-400 motion-safe:transition-colors motion-safe:duration-150"
          >
            {submitting ? tr.login.submitting : tr.login.submit}
          </button>
        </form>
      </div>
    </main>
  );
}
