import { useEffect, useRef, useState, type SubmitEvent } from 'react';
import { useNavigate, useSearchParams } from 'react-router-dom';
import { ProjectionNote, SampleDataBadge } from '../components/Badges';
import { AssistantPanel } from '../components/AssistantPanel';
import { ProjectionChart } from '../components/ProjectionChart';
import { Field } from '../components/Field';
import { ResultsTable } from '../components/ResultsTable';
import { ResultTiles } from '../components/ResultTiles';
import {
  ApiError,
  NetworkError,
  api,
  type FieldErrors,
  type Point,
  type Scenario,
  type ScenarioSummary,
  type SimulationInput,
} from '../lib/api';
import { normalizeNumber, percentToRatio, ratioToPercent, toFieldText } from '../lib/inputs';
import { tr } from '../lib/tr';

// The reference case of spec 0001: the form opens pre-filled so the first calculation is checkable by hand.
const REFERENCE = {
  initialFund: '100000000',
  memberCount: '50000',
  monthlyDues: '200',
  ratePercent: '20',
};

// Decorative icons for the form fields (aria-hidden by Field); the label stays the accessible name.
const iconProps = {
  width: 14,
  height: 14,
  viewBox: '0 0 24 24',
  fill: 'none',
  stroke: 'currentColor',
  strokeWidth: 2,
  strokeLinecap: 'round',
  strokeLinejoin: 'round',
} as const;
const ICON_FUND = (
  <svg {...iconProps}>
    <path d="M3 10h18M5 10v8M9 10v8M15 10v8M19 10v8M3 20h18M12 3 3 8h18z" />
  </svg>
);
const ICON_MEMBERS = (
  <svg {...iconProps}>
    <circle cx="9" cy="8" r="3.5" />
    <path d="M2.5 20c.6-3.6 3.2-5.5 6.5-5.5s5.9 1.9 6.5 5.5M16 4.8a3.5 3.5 0 0 1 0 6.4M18 14.8c2 .6 3.2 2.3 3.5 5.2" />
  </svg>
);
const ICON_DUES = (
  <svg {...iconProps}>
    <rect x="3" y="6" width="18" height="12" rx="2.5" />
    <circle cx="12" cy="12" r="2.5" />
  </svg>
);
const ICON_RATE = (
  <svg {...iconProps}>
    <path d="m4 17 6-6 4 4 6-8M15 7h5v5" />
  </svg>
);

// A saved scenario's identity dot: the colour comes from its id, so it stays the same across reloads and carries no
// meaning about the figures (spec 0002).
const DOT_COLORS = [
  'bg-indigo-500',
  'bg-violet-500',
  'bg-fuchsia-500',
  'bg-pink-500',
  'bg-orange-500',
  'bg-amber-500',
  'bg-teal-500',
  'bg-sky-500',
] as const;

function dotColor(id: string): string {
  let sum = 0;
  for (const ch of id) sum += ch.codePointAt(0) ?? 0;
  return DOT_COLORS[sum % DOT_COLORS.length] ?? DOT_COLORS[0];
}

const PRIMARY_BUTTON =
  'rounded-xl bg-linear-to-r from-indigo-600 via-violet-600 to-fuchsia-600 px-5 py-2.5 font-semibold text-white shadow-md shadow-violet-500/30 motion-safe:transition motion-safe:duration-150 hover:from-indigo-700 hover:via-violet-700 hover:to-fuchsia-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700';

// The glass card every block of the page sits on (spec 0041): at least 80 % white with a blur, so the colour behind it shows
// at the edges while the text inside keeps its WCAG AA contrast whatever is behind the card.
const CARD =
  'relative overflow-hidden rounded-3xl border border-white/70 bg-white/85 p-5 shadow-xl shadow-indigo-900/10 ring-1 ring-slate-900/5 backdrop-blur-xl md:p-6';

/** A thin gradient line along the top edge of a card; decorative. The classes are written out in full so Tailwind finds them. */
function CardAccent({ from, via, to }: { from: string; via: string; to: string }) {
  return (
    <span
      aria-hidden="true"
      className={`pointer-events-none absolute inset-x-0 top-0 h-1 bg-linear-to-r ${from} ${via} ${to}`}
    />
  );
}

/** Colour behind the page (decorative blurred blobs); everything readable sits on a glass card in front of it. */
function PageGlow() {
  return (
    <div
      aria-hidden="true"
      className="pointer-events-none absolute -inset-x-4 inset-y-0 -z-10 overflow-hidden md:-inset-x-8"
    >
      <span className="absolute top-20 -left-20 size-[28rem] rounded-full bg-indigo-500/55 blur-3xl" />
      <span className="absolute top-[22rem] -right-16 size-[30rem] rounded-full bg-fuchsia-500/50 blur-3xl" />
      <span className="absolute top-[52rem] left-1/4 size-[26rem] rounded-full bg-cyan-400/55 blur-3xl" />
      <span className="absolute top-[78rem] -right-16 size-96 rounded-full bg-amber-400/45 blur-3xl" />
      <span className="absolute top-[100rem] -left-10 size-96 rounded-full bg-violet-500/50 blur-3xl" />
    </div>
  );
}

const MIN_COMPARED = 2;
const MAX_COMPARED = 5;

type FormState = typeof REFERENCE;
type FieldKey = keyof FormState | 'name';

const SERVER_FIELD: Record<string, FieldKey> = {
  initialFund: 'initialFund',
  memberCount: 'memberCount',
  monthlyDues: 'monthlyDues',
  duesIncreaseRate: 'ratePercent',
  name: 'name',
};

type Errors = Partial<Record<FieldKey | 'form', string>>;

/** What the server receives: invariant text; judging it (range, decimals, number or not) is the server's job. */
function toWire(form: FormState): SimulationInput {
  return {
    initialFundTry: normalizeNumber(form.initialFund),
    memberCount: normalizeNumber(form.memberCount),
    monthlyDuesTry: normalizeNumber(form.monthlyDues),
    duesIncreaseRate: percentToRatio(form.ratePercent),
  };
}

function mapErrors(fieldErrors: FieldErrors): Errors {
  const errors: Errors = {};
  for (const [field, messages] of Object.entries(fieldErrors)) {
    errors[SERVER_FIELD[field] ?? 'form'] = messages.join(' ');
  }
  return errors;
}

function errorMessage(error: unknown): Errors {
  if (error instanceof ApiError && error.status === 400 && Object.keys(error.fieldErrors).length) {
    return mapErrors(error.fieldErrors);
  }
  return { form: error instanceof NetworkError ? tr.networkError : tr.unexpectedError };
}

interface Shown {
  /** The wire input the figures were computed for: the result is shown only while the form still matches. */
  key: string;
  points: Point[];
  /** Set only for a saved scenario that was opened: the assistant is asked about that one. */
  openedId?: string;
  openedName?: string;
  openedAt?: string;
  /** Set only when this result was just saved: the assistant is asked about the scenario the save returned (spec 0013). */
  savedId?: string;
}

export function SimulationPage() {
  const [form, setForm] = useState<FormState>(REFERENCE);
  const [errors, setErrors] = useState<Errors>({});
  const [calculating, setCalculating] = useState(false);
  const [shown, setShown] = useState<Shown | null>(null);
  // Bumped by every edit, calculation and "Aç": a save answer that finds it changed arrives late and is not used (spec 0013, R-5).
  const epoch = useRef(0);

  const [name, setName] = useState('');
  const [saving, setSaving] = useState(false);
  const [savedMessage, setSavedMessage] = useState<string | null>(null);

  const [list, setList] = useState<ScenarioSummary[] | null>(null);
  const [listFailed, setListFailed] = useState(false);
  const [openingId, setOpeningId] = useState<string | null>(null);

  // The comparison selection lives in the address (?select=a,b), so it survives a reload and a return from the comparison.
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();
  const [limitReached, setLimitReached] = useState(false);
  // An edited address cannot select more than five or the same scenario twice.
  const picked = [
    ...new Set((params.get('select') ?? '').split(',').filter((id) => id !== '')),
  ].slice(0, MAX_COMPARED);
  const selected = list ? picked.filter((id) => list.some((s) => s.id === id)) : picked;

  function toggle(id: string, checked: boolean) {
    if (checked && selected.length >= MAX_COMPARED) {
      setLimitReached(true);
      return;
    }
    setLimitReached(false);
    const next = checked ? [...selected, id] : selected.filter((s) => s !== id);
    setParams(next.length ? { select: next.join(',') } : {}, { replace: true });
  }

  useEffect(() => {
    let active = true;
    api.listScenarios().then(
      (items) => {
        if (active) setList(items);
      },
      () => {
        if (active) setListFailed(true);
      },
    );
    return () => {
      active = false;
    };
  }, []);

  const key = JSON.stringify(toWire(form));
  const result = shown?.key === key ? shown : null;
  // The assistant is asked about the scenario that is open, or else the one the last save of these figures returned.
  const askedId = result?.openedId ?? result?.savedId;

  function change(field: keyof FormState, value: string) {
    epoch.current += 1;
    setForm((current) => ({ ...current, [field]: value }));
    // An edit ends the link to the saved scenario for good: undoing the edit brings the figures back, not the section.
    setShown((current) => (current?.savedId ? { ...current, savedId: undefined } : current));
    setSavedMessage(null);
  }

  function calculate(event: SubmitEvent) {
    event.preventDefault();
    epoch.current += 1;
    setCalculating(true);
    setErrors({});
    setSavedMessage(null);
    // Pressing "Hesapla" again ends the link to the saved scenario now, not only when the new answer lands.
    setShown((current) => (current?.savedId ? { ...current, savedId: undefined } : current));
    api.simulate(toWire(form)).then(
      (response) => {
        setShown({ key, points: response.points });
        setCalculating(false);
      },
      (error: unknown) => {
        setShown(null);
        setErrors(errorMessage(error));
        setCalculating(false);
      },
    );
  }

  function save(event: SubmitEvent) {
    event.preventDefault();
    setSaving(true);
    setErrors({});
    setSavedMessage(null);
    const startedAt = epoch.current;
    const startedKey = key;
    api.saveScenario(name, toWire(form)).then(
      (saved) => {
        setSaving(false);
        setSavedMessage(tr.sim.saved(saved.name));
        setName('');
        // The assistant section opens only if the screen still shows the figures this save was made for.
        if (epoch.current === startedAt) {
          setShown((current) =>
            current?.key === startedKey && !current.openedId
              ? { ...current, savedId: saved.id }
              : current,
          );
        }
        api.listScenarios().then(setList, () => {
          setListFailed(true);
        });
      },
      (error: unknown) => {
        setSaving(false);
        setErrors(errorMessage(error));
      },
    );
  }

  function open(id: string) {
    epoch.current += 1;
    setOpeningId(id);
    setErrors({});
    setSavedMessage(null);
    api.openScenario(id).then(
      (scenario: Scenario) => {
        const next: FormState = {
          initialFund: toFieldText(scenario.input.initialFundTry),
          memberCount: String(scenario.input.memberCount),
          monthlyDues: toFieldText(scenario.input.monthlyDuesTry),
          ratePercent: ratioToPercent(scenario.input.duesIncreaseRate),
        };
        setForm(next);
        setShown({
          key: JSON.stringify(toWire(next)),
          points: scenario.points,
          openedId: scenario.id,
          openedName: scenario.name,
          openedAt: new Date(scenario.createdUtc).toLocaleString('tr-TR'),
        });
        setOpeningId(null);
      },
      (error: unknown) => {
        setOpeningId(null);
        setErrors(errorMessage(error));
      },
    );
  }

  return (
    <div className="relative isolate mx-auto flex max-w-6xl flex-col gap-6">
      <PageGlow />
      <header className="relative overflow-hidden rounded-3xl bg-linear-to-br from-indigo-700 via-violet-700 to-fuchsia-700 p-6 text-white shadow-xl shadow-violet-600/25 md:p-8">
        <span
          aria-hidden="true"
          className="pointer-events-none absolute -top-16 -right-10 size-56 rounded-full bg-cyan-300/15 blur-3xl"
        />
        <span
          aria-hidden="true"
          className="pointer-events-none absolute -bottom-20 left-1/3 size-56 rounded-full bg-pink-300/15 blur-3xl"
        />
        <div className="relative flex flex-col gap-2">
          <div className="flex flex-wrap items-center gap-3">
            <h1 className="text-3xl font-bold tracking-tight md:text-4xl">{tr.sim.title}</h1>
            <SampleDataBadge />
          </div>
          <p className="max-w-2xl text-white">{tr.sim.intro}</p>
          <ProjectionNote className="text-white" />
        </div>
      </header>

      <form
        onSubmit={calculate}
        className={`${CARD} grid gap-5 sm:grid-cols-2 lg:grid-cols-4`}
        noValidate
      >
        <CardAccent from="from-indigo-500" via="via-violet-500" to="to-fuchsia-500" />
        <Field
          label={tr.sim.fields.initialFund}
          value={form.initialFund}
          onChange={(v) => {
            change('initialFund', v);
          }}
          error={errors.initialFund}
          hint={tr.sim.hints.money}
          inputMode="decimal"
          icon={ICON_FUND}
          accent="indigo"
        />
        <Field
          label={tr.sim.fields.memberCount}
          value={form.memberCount}
          onChange={(v) => {
            change('memberCount', v);
          }}
          error={errors.memberCount}
          inputMode="numeric"
          icon={ICON_MEMBERS}
          accent="sky"
        />
        <Field
          label={tr.sim.fields.monthlyDues}
          value={form.monthlyDues}
          onChange={(v) => {
            change('monthlyDues', v);
          }}
          error={errors.monthlyDues}
          hint={tr.sim.hints.money}
          inputMode="decimal"
          icon={ICON_DUES}
          accent="teal"
        />
        <Field
          label={tr.sim.fields.ratePercent}
          value={form.ratePercent}
          onChange={(v) => {
            change('ratePercent', v);
          }}
          error={errors.ratePercent}
          hint={tr.sim.hints.ratePercent}
          inputMode="decimal"
          icon={ICON_RATE}
          accent="fuchsia"
        />
        <div className="flex flex-col gap-2 sm:col-span-2 lg:col-span-4">
          {errors.form && (
            <p
              role="alert"
              className="rounded-xl border border-rose-300 bg-rose-50 px-3 py-2 font-medium text-rose-900"
            >
              {errors.form}
            </p>
          )}
          <button
            type="submit"
            disabled={calculating}
            className={`self-start ${PRIMARY_BUTTON} disabled:opacity-70`}
          >
            {calculating ? tr.sim.calculating : tr.sim.calculate}
          </button>
        </div>
      </form>

      <section aria-labelledby="results-title" className="grid gap-5 lg:grid-cols-12">
        <div className={`${CARD} flex flex-col gap-3 lg:col-span-12`}>
          <CardAccent from="from-violet-500" via="via-fuchsia-500" to="to-pink-500" />
          <div className="flex flex-wrap items-center gap-3">
            <h2 id="results-title" className="text-xl font-semibold tracking-tight">
              {tr.sim.resultsTitle}
            </h2>
            <SampleDataBadge />
            <ProjectionNote />
          </div>
          {calculating && (
            <p role="status" aria-live="polite">
              {tr.sim.calculating}
            </p>
          )}
          {result?.openedName && result.openedAt && (
            <p role="status">{tr.sim.opened(result.openedName, result.openedAt)}</p>
          )}
          {!result && !calculating && <p>{tr.sim.empty}</p>}
        </div>
        {result && (
          <>
            <div className="lg:col-span-12">
              <ResultTiles points={result.points} />
            </div>
            <div className={`${CARD} lg:col-span-12 xl:col-span-5`}>
              <CardAccent from="from-fuchsia-500" via="via-violet-500" to="to-sky-500" />
              <ProjectionChart points={result.points} />
            </div>
            <div className={`${CARD} flex flex-col gap-5 lg:col-span-12 xl:col-span-7`}>
              <CardAccent from="from-sky-500" via="via-indigo-500" to="to-violet-500" />
              <ResultsTable points={result.points} />
              {!result.openedName && (
                <form
                  onSubmit={save}
                  className="flex flex-wrap items-end gap-3 rounded-2xl bg-linear-to-r from-indigo-50 via-violet-50 to-fuchsia-50 p-4"
                  noValidate
                >
                  <Field
                    label={tr.sim.fields.name}
                    value={name}
                    onChange={setName}
                    error={errors.name}
                  />
                  <button
                    type="submit"
                    disabled={saving}
                    className="rounded-xl border border-violet-400 bg-white px-4 py-2.5 font-semibold text-violet-900 shadow-sm motion-safe:transition motion-safe:duration-150 hover:bg-violet-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700 disabled:opacity-70"
                  >
                    {saving ? tr.sim.saving : tr.sim.save}
                  </button>
                </form>
              )}
              {savedMessage && (
                <p
                  role="status"
                  className="rounded-xl border border-emerald-300 bg-emerald-50 px-3 py-2 font-medium text-emerald-900"
                >
                  {savedMessage}
                </p>
              )}
            </div>
          </>
        )}
      </section>

      {askedId && <AssistantPanel key={askedId} scenarioId={askedId} />}

      <section aria-labelledby="saved-title" className={`${CARD} flex flex-col gap-4`}>
        <CardAccent from="from-fuchsia-500" via="via-pink-500" to="to-amber-400" />
        <h2 id="saved-title" className="text-xl font-semibold tracking-tight">
          {tr.sim.savedTitle}
        </h2>
        {listFailed && (
          <p
            role="alert"
            className="rounded-xl border border-rose-300 bg-rose-50 px-3 py-2 font-medium text-rose-900"
          >
            {tr.sim.savedLoadFailed}
          </p>
        )}
        {list === null && !listFailed && <p role="status">{tr.loading}</p>}
        {list?.length === 0 && <p>{tr.sim.savedEmpty}</p>}
        {list && list.length > 0 && (
          <ul className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
            {list.map((item) => (
              <li
                key={item.id}
                className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm motion-safe:transition motion-safe:duration-200 motion-safe:hover:-translate-y-0.5 hover:border-violet-300 hover:shadow-lg hover:shadow-violet-500/10"
              >
                <div className="flex items-start gap-3">
                  <span
                    aria-hidden="true"
                    className={`mt-1 size-3 shrink-0 rounded-full ring-4 ring-white ${dotColor(item.id)}`}
                  />
                  <label className="flex min-w-0 items-start gap-2">
                    <input
                      type="checkbox"
                      checked={selected.includes(item.id)}
                      onChange={(event) => {
                        toggle(item.id, event.target.checked);
                      }}
                      className="mt-1 size-4 shrink-0 accent-violet-600 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600"
                    />
                    <span className="min-w-0 font-medium [overflow-wrap:anywhere]">
                      {item.name}
                    </span>
                  </label>
                </div>
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="text-sm text-slate-600 tabular-nums">
                    {new Date(item.createdUtc).toLocaleString('tr-TR')}
                  </span>
                  <button
                    type="button"
                    disabled={openingId !== null}
                    aria-label={tr.sim.open(item.name)}
                    onClick={() => {
                      open(item.id);
                    }}
                    className="rounded-lg border border-slate-400 bg-white px-3 py-1 text-left motion-safe:transition motion-safe:duration-150 hover:bg-slate-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600"
                  >
                    {openingId === item.id ? tr.sim.opening : tr.sim.openShort}
                  </button>
                </div>
              </li>
            ))}
          </ul>
        )}
        {list && list.length > 0 && (
          <div className="flex flex-wrap items-center gap-3">
            <button
              type="button"
              disabled={selected.length < MIN_COMPARED}
              aria-describedby="compare-hint"
              onClick={() => {
                void navigate({ pathname: '/compare', search: `?ids=${selected.join(',')}` });
              }}
              className={`${PRIMARY_BUTTON} disabled:opacity-60`}
            >
              {tr.compare.action}
            </button>
            <p id="compare-hint" role={limitReached ? 'alert' : undefined}>
              {limitReached
                ? tr.compare.limit
                : selected.length < MIN_COMPARED
                  ? tr.compare.selectionHint
                  : ''}
            </p>
          </div>
        )}
      </section>
    </div>
  );
}
