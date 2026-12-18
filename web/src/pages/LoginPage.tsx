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
    <main className="relative isolate min-h-screen overflow-hidden bg-linear-to-br from-indigo-950 via-violet-950 to-fuchsia-950 text-white">
      <Aurora />
      <div className="mx-auto grid min-h-screen w-full max-w-6xl items-center gap-10 p-5 sm:p-8 lg:grid-cols-2 lg:gap-16">
        <section className="flex flex-col gap-6">
          <div className="flex items-center gap-3">
            <span
              aria-hidden="true"
              className="flex size-11 items-center justify-center rounded-2xl bg-linear-to-br from-cyan-400 via-indigo-500 to-fuchsia-500 text-lg font-bold text-white shadow-lg shadow-fuchsia-900/40 ring-1 ring-white/30"
            >
              P
            </span>
            <h1 className="text-xl font-semibold tracking-tight sm:text-2xl">{tr.appName}</h1>
          </div>
          <p className="text-4xl font-extrabold tracking-tight text-balance sm:text-5xl lg:text-6xl">
            <span className="bg-linear-to-r from-cyan-200 via-white to-orange-200 bg-clip-text text-transparent">
              {tr.login.tagline}
            </span>
          </p>
          <p className="max-w-md text-base leading-relaxed text-white">{tr.login.pitch}</p>
          <p className="w-fit rounded-full border border-white/30 bg-slate-950/50 px-3 py-1 text-xs font-medium text-white backdrop-blur">
            {tr.projectionNote}
          </p>
          <FloatingCards />
        </section>
        <div className="w-full max-w-md justify-self-center rounded-3xl bg-linear-to-br from-cyan-300/80 via-fuchsia-400/80 to-orange-300/80 p-px shadow-[0_0_90px_-12px_rgba(217,70,239,0.55)] lg:justify-self-end">
          <form
            onSubmit={submit}
            className="flex w-full flex-col gap-4 rounded-[calc(1.5rem-1px)] bg-white/90 p-6 text-slate-900 backdrop-blur-xl sm:p-8"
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
      </div>
    </main>
  );
}

/**
 * Decoration only: the drift of the colour blobs and of the glass cards. It runs only when the visitor has not asked for less motion;
 * otherwise the page is still. Kept here so no shared stylesheet changes.
 */
const MOTION_CSS = `
@media (prefers-reduced-motion: no-preference) {
  .login-drift-a { animation: login-drift-a 24s ease-in-out infinite alternate; }
  .login-drift-b { animation: login-drift-b 30s ease-in-out infinite alternate; }
  .login-float-a { animation: login-float 7s ease-in-out infinite alternate; }
  .login-float-b { animation: login-float 9s ease-in-out -3s infinite alternate; }
  .login-float-c { animation: login-float 8s ease-in-out -5s infinite alternate; }
  @keyframes login-drift-a { from { transform: translate3d(0, 0, 0) scale(1); } to { transform: translate3d(6%, 8%, 0) scale(1.12); } }
  @keyframes login-drift-b { from { transform: translate3d(0, 0, 0) scale(1.05); } to { transform: translate3d(-7%, -6%, 0) scale(0.95); } }
  @keyframes login-float { from { transform: translateY(0); } to { transform: translateY(-12px); } }
}
`;

/** Decoration only: a saturated aurora of blurred colour blobs over the whole page, hidden from assistive technology. */
function Aurora() {
  return (
    <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 overflow-hidden">
      <style>{MOTION_CSS}</style>
      <div className="login-drift-a absolute -top-40 -left-40 size-150 rounded-full bg-indigo-500/60 blur-3xl" />
      <div className="login-drift-b absolute -top-32 right-0 size-140 rounded-full bg-fuchsia-500/50 blur-3xl" />
      <div className="login-drift-b absolute top-1/3 left-1/3 size-120 rounded-full bg-violet-500/40 blur-3xl" />
      <div className="login-drift-a absolute -right-32 bottom-0 size-140 rounded-full bg-orange-400/35 blur-3xl" />
      <div className="login-drift-b absolute -bottom-40 left-1/4 size-140 rounded-full bg-cyan-400/40 blur-3xl" />
      <div className="login-drift-a absolute bottom-1/4 -left-32 size-110 rounded-full bg-pink-500/40 blur-3xl" />
      {/* A dark veil over the blobs keeps white text readable wherever a bright blob drifts under it. */}
      <div className="absolute inset-0 bg-slate-950/40 md:bg-slate-950/10" />
      <div
        className="absolute inset-0 opacity-60"
        style={{
          backgroundImage: 'radial-gradient(rgba(255,255,255,0.14) 1px, transparent 1px)',
          backgroundSize: '28px 28px',
          maskImage: 'radial-gradient(ellipse at center, black 30%, transparent 75%)',
        }}
      />
    </div>
  );
}

const GLASS =
  'rounded-3xl border border-white/25 bg-slate-950/30 shadow-xl shadow-indigo-950/40 backdrop-blur-md';

/** Decoration only: floating glass cards with abstract shapes, no numbers, hidden from assistive technology. */
function FloatingCards() {
  return (
    <div aria-hidden="true" className="relative hidden h-72 max-w-lg lg:block">
      <div className={`login-float-a absolute top-0 left-0 w-80 p-5 ${GLASS}`}>
        <svg viewBox="0 0 320 130" className="h-auto w-full" role="presentation" focusable="false">
          <defs>
            <linearGradient id="login-bar" x1="0" y1="1" x2="0" y2="0">
              <stop offset="0" stopColor="#6366f1" />
              <stop offset="0.6" stopColor="#c026d3" />
              <stop offset="1" stopColor="#22d3ee" />
            </linearGradient>
            <linearGradient id="login-line" x1="0" y1="0" x2="1" y2="0">
              <stop offset="0" stopColor="#67e8f9" />
              <stop offset="1" stopColor="#fdba74" />
            </linearGradient>
          </defs>
          {[26, 42, 58, 80, 100, 120].map((h, i) => (
            <rect
              key={h}
              x={16 + i * 50}
              y={126 - h}
              width="30"
              height={h}
              rx="8"
              fill="url(#login-bar)"
              opacity={0.55 + i * 0.09}
            />
          ))}
          <polyline
            points="30,100 80,86 130,78 180,58 230,44 280,20"
            fill="none"
            stroke="url(#login-line)"
            strokeWidth="4"
            strokeLinecap="round"
            strokeLinejoin="round"
          />
        </svg>
        <p className="mt-2 text-sm font-semibold text-white">{tr.login.cardFund}</p>
      </div>
      <div className={`login-float-b absolute top-24 right-0 w-48 p-4 ${GLASS}`}>
        <div className="flex -space-x-2">
          {[
            'from-cyan-300 to-indigo-500',
            'from-pink-300 to-fuchsia-500',
            'from-orange-300 to-pink-500',
            'from-violet-300 to-indigo-500',
          ].map((tone) => (
            <span
              key={tone}
              className={`size-8 rounded-full bg-linear-to-br ${tone} ring-2 ring-white/60`}
            />
          ))}
        </div>
        <p className="mt-3 text-sm font-semibold text-white">{tr.login.cardMembers}</p>
      </div>
      <div className={`login-float-c absolute bottom-0 left-24 w-52 p-4 ${GLASS}`}>
        <div className="h-2.5 w-full overflow-hidden rounded-full bg-white/20">
          <div className="h-full w-2/3 rounded-full bg-linear-to-r from-cyan-300 via-fuchsia-400 to-orange-300" />
        </div>
        <p className="mt-3 text-sm font-semibold text-white">{tr.login.cardDues}</p>
      </div>
    </div>
  );
}
