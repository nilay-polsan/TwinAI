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
    <main className="mx-auto flex min-h-screen max-w-sm flex-col justify-center gap-6 p-6 text-slate-900">
      <h1 className="text-2xl font-semibold">{tr.appName}</h1>
      <form onSubmit={submit} className="flex flex-col gap-4" aria-labelledby="login-title">
        <h2 id="login-title" className="text-lg font-medium">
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
          <p role="alert" className="font-medium text-red-800">
            {error}
          </p>
        )}
        <button
          type="submit"
          disabled={submitting}
          className="rounded bg-blue-700 px-4 py-2 font-medium text-white hover:bg-blue-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-900 disabled:opacity-70"
        >
          {submitting ? tr.login.submitting : tr.login.submit}
        </button>
      </form>
    </main>
  );
}
