import { useId, type ChangeEvent, type ReactNode } from 'react';

const ACCENTS = {
  indigo: 'bg-indigo-100 text-indigo-700',
  sky: 'bg-sky-100 text-sky-800',
  teal: 'bg-teal-100 text-teal-800',
  fuchsia: 'bg-fuchsia-100 text-fuchsia-800',
} as const;

interface FieldProps {
  label: string;
  value: string;
  onChange: (value: string) => void;
  error?: string | undefined;
  hint?: string;
  type?: 'text' | 'password';
  autoComplete?: string;
  inputMode?: 'decimal' | 'numeric' | 'text';
  /** Decorative icon shown in a coloured badge next to the label; it never changes the label's name. */
  icon?: ReactNode;
  accent?: keyof typeof ACCENTS;
}

/** A visibly labelled input; the error and hint are tied to it for assistive technology. */
export function Field({
  label,
  value,
  onChange,
  error,
  hint,
  type = 'text',
  autoComplete,
  inputMode,
  icon,
  accent = 'indigo',
}: FieldProps) {
  const id = useId();
  const errorId = `${id}-error`;
  const hintId = `${id}-hint`;
  const describedBy = [error ? errorId : null, hint ? hintId : null].filter(Boolean).join(' ');

  return (
    <div className="flex flex-col gap-1.5">
      <label htmlFor={id} className="flex items-center gap-2 text-sm font-medium text-slate-800">
        {icon && (
          <span
            aria-hidden="true"
            className={`inline-flex size-6 shrink-0 items-center justify-center rounded-lg ${ACCENTS[accent]}`}
          >
            {icon}
          </span>
        )}
        {label}
      </label>
      <input
        id={id}
        type={type}
        value={value}
        autoComplete={autoComplete}
        inputMode={inputMode}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy || undefined}
        onChange={(e: ChangeEvent<HTMLInputElement>) => {
          onChange(e.target.value);
        }}
        className={`rounded-xl border bg-white px-3.5 py-2.5 text-slate-900 shadow-sm tabular-nums motion-safe:transition motion-safe:duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 ${
          error ? 'border-rose-700' : 'border-slate-400 hover:border-slate-500'
        }`}
      />
      {hint && (
        <p id={hintId} className="text-xs text-slate-600">
          {hint}
        </p>
      )}
      {error && (
        <p id={errorId} role="alert" className="text-sm font-medium text-rose-800">
          {error}
        </p>
      )}
    </div>
  );
}
