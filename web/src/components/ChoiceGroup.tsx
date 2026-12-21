interface ChoiceGroupProps<T extends string> {
  legend: string;
  value: T;
  options: readonly { value: T; label: string }[];
  onChange: (value: T) => void;
  /** The id of a note that explains the choices; read out with the group (review D-4). */
  describedBy?: string;
}

/** A visibly labelled set of radio choices (one native radio each); the legend is the group's accessible name. */
export function ChoiceGroup<T extends string>({
  legend,
  value,
  options,
  onChange,
  describedBy,
}: ChoiceGroupProps<T>) {
  return (
    <fieldset aria-describedby={describedBy} className="flex min-w-0 flex-col gap-1.5">
      <legend className="mb-1.5 text-sm font-medium text-slate-800">{legend}</legend>
      <div className="flex flex-wrap gap-2">
        {options.map((option) => {
          const checked = option.value === value;
          return (
            <label
              key={option.value}
              className={`flex cursor-pointer items-center gap-2 rounded-xl border px-3.5 py-2 text-sm font-medium shadow-sm motion-safe:transition motion-safe:duration-150 has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-indigo-600 ${
                checked
                  ? 'border-violet-600 bg-linear-to-r from-indigo-50 to-fuchsia-50 text-violet-950 ring-2 ring-violet-500/30'
                  : 'border-slate-400 bg-white text-slate-800 hover:border-slate-500'
              }`}
            >
              <input
                type="radio"
                name={legend}
                value={option.value}
                checked={checked}
                onChange={() => {
                  onChange(option.value);
                }}
                className="size-4 accent-violet-600"
              />
              {option.label}
            </label>
          );
        })}
      </div>
    </fieldset>
  );
}
