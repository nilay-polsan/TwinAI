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
    <main className="relative isolate min-h-screen overflow-hidden bg-slate-950 text-white">
      {/* Decoration only: a mesh of blurred colour blobs drawn with CSS, hidden from assistive technology. */}
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10">
        <div className="absolute -top-40 -left-32 size-130 rounded-full bg-indigo-600/70 blur-3xl" />
        <div className="absolute top-1/3 -right-40 size-140 rounded-full bg-fuchsia-600/50 blur-3xl" />
        <div className="absolute -bottom-48 left-1/4 size-120 rounded-full bg-cyan-500/40 blur-3xl" />
        <div className="absolute bottom-10 -left-24 size-80 rounded-full bg-violet-600/60 blur-3xl" />
      </div>
      <div className="mx-auto grid min-h-screen w-full max-w-6xl items-center gap-10 p-5 sm:p-8 lg:grid-cols-2 lg:gap-16">
        <section className="flex flex-col gap-6">
          <div className="flex items-center gap-3">
            <span
              aria-hidden="true"
              className="flex size-11 items-center justify-center rounded-2xl bg-linear-to-br from-cyan-400 via-indigo-500 to-fuchsia-500 text-lg font-bold text-white shadow-lg shadow-fuchsia-900/40"
            >
              P
            </span>
            <h1 className="text-xl font-semibold tracking-tight sm:text-2xl">{tr.appName}</h1>
          </div>
          <p className="text-3xl font-bold tracking-tight text-balance sm:text-4xl lg:text-5xl">
            <span className="bg-linear-to-r from-cyan-200 via-white to-fuchsia-200 bg-clip-text text-transparent">
              {tr.login.tagline}
            </span>
          </p>
          <p className="max-w-md text-base leading-relaxed text-indigo-100">{tr.login.pitch}</p>
          <p className="w-fit rounded-full border border-white/25 bg-white/10 px-3 py-1 text-xs font-medium text-indigo-50 backdrop-blur">
            {tr.projectionNote}
          </p>
          <Illustration />
        </section>
        <form
          onSubmit={submit}
          className="flex w-full max-w-md flex-col gap-4 justify-self-center rounded-3xl border border-white/40 bg-white/90 p-6 text-slate-900 shadow-2xl shadow-indigo-950/50 backdrop-blur-xl sm:p-8 lg:justify-self-end"
          aria-labelledby="login-title"
        >
          <h2 id="login-title" className="text-xl font-semibold tracking-tight">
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
            className="rounded-xl bg-linear-to-r from-indigo-600 via-violet-600 to-fuchsia-600 px-4 py-3 font-semibold text-white shadow-lg shadow-fuchsia-600/30 hover:from-indigo-700 hover:via-violet-700 hover:to-fuchsia-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-fuchsia-700 active:from-indigo-800 active:via-violet-800 active:to-fuchsia-800 disabled:cursor-wait disabled:opacity-75 motion-safe:transition motion-safe:duration-200 motion-safe:hover:-translate-y-0.5"
          >
            {submitting ? tr.login.submitting : tr.login.submit}
          </button>
        </form>
      </div>
    </main>
  );
}

/** Decoration only: abstract rising bars and a line, no numbers, hidden from assistive technology. */
function Illustration() {
  return (
    <div
      aria-hidden="true"
      className="hidden max-w-md rounded-3xl border border-white/20 bg-white/10 p-5 shadow-xl backdrop-blur lg:block"
    >
      <svg viewBox="0 0 320 140" className="h-auto w-full" role="presentation" focusable="false">
        <defs>
          <linearGradient id="login-bar" x1="0" y1="1" x2="0" y2="0">
            <stop offset="0" stopColor="#6366f1" />
            <stop offset="0.6" stopColor="#c026d3" />
            <stop offset="1" stopColor="#22d3ee" />
          </linearGradient>
          <linearGradient id="login-line" x1="0" y1="0" x2="1" y2="0">
            <stop offset="0" stopColor="#67e8f9" />
            <stop offset="1" stopColor="#f0abfc" />
          </linearGradient>
        </defs>
        {[28, 46, 62, 84, 104, 126].map((h, i) => (
          <rect
            key={h}
            x={16 + i * 50}
            y={136 - h}
            width="30"
            height={h}
            rx="8"
            fill="url(#login-bar)"
            opacity={0.55 + i * 0.09}
          />
        ))}
        <polyline
          points="30,108 80,92 130,84 180,62 230,48 280,22"
          fill="none"
          stroke="url(#login-line)"
          strokeWidth="4"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
        {[
          [30, 108],
          [80, 92],
          [130, 84],
          [180, 62],
          [230, 48],
          [280, 22],
        ].map(([x, y]) => (
          <circle key={`${x}-${y}`} cx={x} cy={y} r="5" fill="#fff" />
        ))}
      </svg>
    </div>
  );
}
