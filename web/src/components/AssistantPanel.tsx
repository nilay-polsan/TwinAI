import { useEffect, useId, useRef, useState, type SubmitEvent } from 'react';
import { ApiError, NetworkError, api, type AssistantAnswer } from '../lib/api';
import { formatMoney } from '../lib/format';
import { tr } from '../lib/tr';

const MAX_QUESTION = 500;

interface Shown {
  /** The question as it was sent (trimmed), shown above the answer. */
  question: string;
  reply: AssistantAnswer;
}

/** The fixed Turkish message for what the server could not do; the server's own text is never shown (spec 0010, G-3). */
function failureMessage(error: unknown): string {
  if (error instanceof NetworkError) return tr.networkError;
  if (error instanceof ApiError) {
    if (error.status === 404) return tr.assistant.notFound;
    if (error.status === 409) return tr.assistant.realData;
    if (error.status === 503) return tr.assistant.unavailable;
  }
  return tr.unexpectedError;
}

/**
 * Asks the assistant one question about the saved scenario that is open. The screen shows the server's answer as it
 * is: it computes nothing, rewrites nothing and keeps nothing (no storage, no address). The page keys this component by
 * scenario, so another scenario or a hidden result starts it empty.
 */
export function AssistantPanel({ scenarioId }: { scenarioId: string }) {
  const [question, setQuestion] = useState('');
  const [asking, setAsking] = useState(false);
  const [shown, setShown] = useState<Shown | null>(null);
  const [failure, setFailure] = useState<string | null>(null);
  const [questionError, setQuestionError] = useState<string | null>(null);

  const id = useId();
  const counterId = `${id}-counter`;
  const errorId = `${id}-error`;
  const inFlight = useRef(false);
  const box = useRef<HTMLTextAreaElement>(null);
  const alive = useRef(true);

  useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);

  const length = question.trim().length;

  function submit(event: SubmitEvent) {
    event.preventDefault();
    if (inFlight.current) return;
    inFlight.current = true;
    const asked = question.trim();
    setAsking(true);
    setShown(null);
    setFailure(null);
    setQuestionError(null);
    api
      .askAssistant(scenarioId, asked)
      .then(
        (reply) => {
          if (alive.current) setShown({ question: asked, reply });
        },
        (error: unknown) => {
          if (!alive.current) return;
          const fieldMessages = error instanceof ApiError ? error.fieldErrors.question : undefined;
          if (error instanceof ApiError && error.status === 400 && fieldMessages?.length) {
            setQuestionError(fieldMessages.join(' '));
          } else {
            setFailure(failureMessage(error));
          }
        },
      )
      .finally(() => {
        inFlight.current = false;
        if (alive.current) setAsking(false);
      });
  }

  return (
    <section
      aria-labelledby={`${id}-title`}
      className="overflow-hidden rounded-3xl border border-white/70 bg-white/90 shadow-xl ring-1 shadow-violet-500/15 ring-violet-200/60 backdrop-blur-xl"
    >
      <div className="relative isolate overflow-hidden bg-linear-to-r from-indigo-600 via-violet-600 to-fuchsia-700 px-5 py-4 text-white md:px-6">
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -top-10 -right-6 -z-10 size-32 rounded-full bg-white/10 blur-2xl"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute -bottom-12 left-1/4 -z-10 size-28 rounded-full bg-cyan-300/15 blur-2xl"
        />
        <h2
          id={`${id}-title`}
          className="flex items-center gap-3 text-lg font-semibold tracking-tight"
        >
          <span
            aria-hidden="true"
            className="grid size-9 shrink-0 place-items-center rounded-xl bg-white/20 ring-1 ring-white/30"
          >
            <svg viewBox="0 0 24 24" className="size-5 fill-white">
              <path d="M12 2l1.9 5.6L19.5 9.5l-5.6 1.9L12 17l-1.9-5.6L4.5 9.5l5.6-1.9L12 2Zm7 12l.9 2.6 2.6.9-2.6.9L19 21l-.9-2.6-2.6-.9 2.6-.9L19 14Z" />
            </svg>
          </span>
          {tr.assistant.title}
        </h2>
      </div>
      <div className="flex flex-col gap-4 p-5 md:p-6">
        <p className="flex items-start gap-2 rounded-2xl border border-violet-200 bg-linear-to-r from-violet-50 to-fuchsia-50 px-4 py-3 text-sm text-violet-950">
          <svg
            aria-hidden="true"
            viewBox="0 0 20 20"
            className="mt-0.5 size-4 shrink-0 fill-violet-700"
          >
            <path d="M10 1a9 9 0 1 0 0 18 9 9 0 0 0 0-18Zm0 4a1.1 1.1 0 1 1 0 2.2A1.1 1.1 0 0 1 10 5Zm1.4 9h-2.8v-1.2h.8V9.5h-.8V8.3h2v4.5h.8V14Z" />
          </svg>
          <span>{tr.assistant.intro}</span>
        </p>
        <form onSubmit={submit} className="flex flex-col gap-2" noValidate>
          <label htmlFor={`${id}-question`} className="text-sm font-medium text-slate-800">
            {tr.assistant.questionLabel}
          </label>
          {length === 0 && !asking && (
            <div
              className="flex flex-wrap items-center gap-2"
              role="group"
              aria-label={tr.assistant.examplesLabel}
            >
              <span aria-hidden="true" className="text-xs font-semibold text-violet-900">
                {tr.assistant.examplesLabel}
              </span>
              {tr.assistant.examples.map((example) => (
                <button
                  key={example}
                  type="button"
                  onClick={() => {
                    setQuestion(example);
                    box.current?.focus();
                  }}
                  className="rounded-full border border-violet-200 bg-violet-50 px-3 py-1 text-left text-sm text-violet-950 transition hover:border-violet-400 hover:bg-violet-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700 motion-safe:active:scale-95"
                >
                  {example}
                </button>
              ))}
            </div>
          )}
          <textarea
            ref={box}
            id={`${id}-question`}
            rows={3}
            value={question}
            aria-invalid={questionError ? true : undefined}
            aria-describedby={[counterId, questionError ? errorId : null].filter(Boolean).join(' ')}
            onChange={(event) => {
              setQuestion(event.target.value);
            }}
            className={`rounded-2xl border-2 bg-white px-4 py-3 text-slate-900 shadow-inner transition focus-visible:ring-4 focus-visible:ring-violet-200 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-600 ${
              questionError ? 'border-rose-700' : 'border-violet-200 hover:border-violet-400'
            }`}
          />
          <p id={counterId} className="text-xs text-slate-600 tabular-nums">
            <span className={length > MAX_QUESTION ? 'font-bold text-rose-800' : undefined}>
              {tr.assistant.counter(length)}
            </span>
            {length > MAX_QUESTION && <span> {tr.assistant.tooLong}</span>}
          </p>
          {questionError && (
            <p id={errorId} role="alert" className="text-sm font-medium text-rose-800">
              {questionError}
            </p>
          )}
          {failure && (
            <p
              role="alert"
              className="rounded-xl border border-l-4 border-rose-200 border-l-rose-600 bg-rose-50 px-3 py-2 font-medium text-rose-900"
            >
              {failure}
            </p>
          )}
          <button
            type="submit"
            disabled={asking}
            className="inline-flex items-center gap-2 self-start rounded-xl bg-linear-to-r from-indigo-600 via-violet-600 to-fuchsia-700 px-5 py-2.5 font-medium text-white shadow-lg shadow-violet-500/30 transition hover:from-indigo-700 hover:via-violet-700 hover:to-fuchsia-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-violet-700 disabled:opacity-70 motion-safe:active:scale-95"
          >
            {asking ? tr.assistant.asking : tr.assistant.ask}
            <svg aria-hidden="true" viewBox="0 0 20 20" className="size-4 fill-white">
              <path d="M2.5 2.6a.8.8 0 0 1 1.1-.9l14 7.4a.8.8 0 0 1 0 1.4l-14 7.4a.8.8 0 0 1-1.1-.9L4.6 11 11 10 4.6 9 2.5 2.6Z" />
            </svg>
          </button>
        </form>
        {asking && (
          <p
            role="status"
            aria-live="polite"
            className="flex items-center gap-2 text-sm text-slate-700"
          >
            <span
              aria-hidden="true"
              className="size-4 shrink-0 rounded-full border-2 border-indigo-200 border-t-indigo-600 motion-safe:animate-spin"
            />
            {tr.assistant.asking}
            <span aria-hidden="true" className="flex gap-1">
              <span className="size-1.5 rounded-full bg-violet-500 motion-safe:animate-bounce" />
              <span className="size-1.5 rounded-full bg-fuchsia-500 motion-safe:animate-bounce [animation-delay:150ms]" />
              <span className="size-1.5 rounded-full bg-indigo-500 motion-safe:animate-bounce [animation-delay:300ms]" />
            </span>
          </p>
        )}
        {shown && <AnswerCard shown={shown} />}
      </div>
    </section>
  );
}

function AnswerCard({ shown }: { shown: Shown }) {
  const { reply } = shown;
  return (
    <div
      role="status"
      className="flex flex-col gap-3 rounded-2xl border border-violet-200 bg-linear-to-b from-violet-50/80 to-white p-4 shadow-sm"
    >
      <p className="text-xs font-semibold tracking-wide text-violet-900">
        {tr.assistant.yourQuestion}
      </p>
      <p className="max-w-[88%] self-end rounded-2xl rounded-tr-sm bg-linear-to-br from-indigo-600 to-violet-700 px-3.5 py-2.5 whitespace-pre-line text-white shadow-md shadow-indigo-500/20 [overflow-wrap:anywhere]">
        {shown.question}
      </p>
      <div className="flex flex-wrap items-center gap-2 text-sm font-bold text-amber-950">
        <span className="rounded-full border border-amber-700 bg-amber-100 px-2.5 py-0.5">
          {tr.compare.sourceName(reply.source)}
        </span>
        {reply.provider === 'fake' ? (
          <span className="rounded-full border border-amber-700 bg-amber-100 px-2.5 py-0.5">
            {tr.assistant.sampleAnswer}
          </span>
        ) : (
          <span className="rounded-full border border-cyan-700 bg-cyan-100 px-2.5 py-0.5 text-cyan-950">
            {tr.assistant.provider(reply.provider)}
          </span>
        )}
      </div>
      <div className="flex items-start gap-2.5">
        <span
          aria-hidden="true"
          className="mt-1 grid size-8 shrink-0 place-items-center rounded-full bg-linear-to-br from-violet-600 to-fuchsia-700 shadow-md shadow-fuchsia-500/30"
        >
          <svg viewBox="0 0 24 24" className="size-4 fill-white">
            <path d="M12 2l1.9 5.6L19.5 9.5l-5.6 1.9L12 17l-1.9-5.6L4.5 9.5l5.6-1.9L12 2Z" />
          </svg>
        </span>
        <p className="min-w-0 flex-1 rounded-2xl rounded-tl-sm border border-fuchsia-200 bg-linear-to-br from-white to-fuchsia-50 p-3.5 leading-relaxed whitespace-pre-line text-slate-900 shadow-sm [overflow-wrap:anywhere]">
          {reply.text}
        </p>
      </div>
      {reply.references.length > 0 && (
        <div className="border-t border-violet-200 pt-3">
          <p className="text-sm font-semibold text-violet-900">{tr.assistant.referencesTitle}</p>
          <ul className="list-disc pl-5 tabular-nums text-slate-800 marker:text-fuchsia-600">
            {reply.references.map((ref, index) => (
              <li key={`${String(ref.years)}-${ref.figure}-${String(index)}`}>
                {`${tr.sim.year(ref.years)} · ${Object.hasOwn(tr.assistant.figures, ref.figure) ? tr.assistant.figures[ref.figure] : ref.figure}: ${formatMoney(ref.valueTry)}`}
              </li>
            ))}
          </ul>
        </div>
      )}
    </div>
  );
}
