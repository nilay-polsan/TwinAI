import { useId, type ChangeEvent, type ReactNode } from 'react';

const ACCENTS = {
  indigo: 'bg-linear-to-br from-indigo-600 to-violet-600 shadow-indigo-500/30',
  sky: 'bg-linear-to-br from-sky-600 to-cyan-600 shadow-sky-500/30',
  teal: 'bg-linear-to-br from-teal-600 to-cyan-600 shadow-teal-500/30',
  fuchsia: 'bg-linear-to-br from-fuchsia-600 to-pink-600 shadow-fuchsia-500/30',
} as const;

interface FieldProps {
  label: string;
  value: string;
  onChange: (value: string) => void;
  error?: string | undefined;
  hint?: string;
  /** What the app read from a money field (spec 0048); '' keeps the polite live region mounted but empty. Leave undefined for fields without one. */
  reading?: string;
  type?: 'text' | 'password' | 'date';
  autoComplete?: string;
  inputMode?: 'decimal' | 'numeric' | 'text';
  /** Decorative icon shown in a coloured badge next to the label; it never changes the label's name. */
  icon?: ReactNode;
  accent?: keyof typeof ACCENTS;
  /** Extra classes for the field's root, e.g. to put several fields on shared grid rows (spec 0065). */
  className?: string;
}

/** A visibly labelled input; the error and hint are tied to it for assistive technology. */
export function Field({
  label,
  value,
  onChange,
  error,
  hint,
  reading,
  type = 'text',
  autoComplete,
  inputMode,
  icon,
  accent = 'indigo',
  className,
}: FieldProps) {
  const id = useId();
  const errorId = `${id}-error`;
  const hintId = `${id}-hint`;
  const readingId = `${id}-reading`;
  const describedBy = [error ? errorId : null, hint ? hintId : null].filter(Boolean).join(' ');

  return (
    <div className={`flex flex-col gap-1.5${className ? ` ${className}` : ''}`}>
      <label htmlFor={id} className="flex items-center gap-2 text-sm font-medium text-slate-800">
        {icon && (
          <span
            aria-hidden="true"
            className={`inline-flex size-7 shrink-0 items-center justify-center rounded-lg text-white shadow-md ${ACCENTS[accent]}`}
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
        className={`rounded-xl border bg-white px-3.5 py-2.5 text-slate-900 shadow-sm tabular-nums motion-safe:transition motion-safe:duration-150 focus-visible:ring-4 focus-visible:ring-indigo-500/25 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600 ${
          error ? 'border-rose-700' : 'border-slate-400 hover:border-slate-500'
        }`}
      />
      {(hint || reading !== undefined || error) && (
        <div className="flex flex-col gap-1.5">
          {hint && (
            <p id={hintId} className="text-xs text-slate-600">
              {hint}
            </p>
          )}
          {reading !== undefined && (
            <p
              id={readingId}
              aria-live="polite"
              className="min-h-4 text-xs font-medium text-slate-700 tabular-nums"
            >
              {reading}
            </p>
          )}
          {error && (
            <p id={errorId} role="alert" className="text-sm font-medium text-rose-800">
              {error}
            </p>
          )}
        </div>
      )}
    </div>
  );
}
