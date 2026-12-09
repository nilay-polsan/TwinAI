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
    <section aria-labelledby={`${id}-title`} className="flex flex-col gap-3">
      <h2 id={`${id}-title`} className="text-lg font-semibold">
        {tr.assistant.title}
      </h2>
      <p>{tr.assistant.intro}</p>
      <form onSubmit={submit} className="flex flex-col gap-2" noValidate>
        <label htmlFor={`${id}-question`} className="text-sm font-medium text-slate-900">
          {tr.assistant.questionLabel}
        </label>
        <textarea
          id={`${id}-question`}
          rows={3}
          value={question}
          aria-invalid={questionError ? true : undefined}
          aria-describedby={[counterId, questionError ? errorId : null].filter(Boolean).join(' ')}
          onChange={(event) => {
            setQuestion(event.target.value);
          }}
          className={`rounded border px-3 py-2 text-slate-900 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-700 ${
            questionError ? 'border-red-700' : 'border-slate-500'
          }`}
        />
        <p id={counterId} className="text-xs text-slate-700">
          <span className={length > MAX_QUESTION ? 'font-bold text-red-800' : undefined}>
            {tr.assistant.counter(length)}
          </span>
          {length > MAX_QUESTION && <span> {tr.assistant.tooLong}</span>}
        </p>
        {questionError && (
          <p id={errorId} role="alert" className="text-sm font-medium text-red-800">
            {questionError}
          </p>
        )}
        {failure && (
          <p role="alert" className="font-medium text-red-800">
            {failure}
          </p>
        )}
        <button
          type="submit"
          disabled={asking}
          className="self-start rounded bg-blue-700 px-4 py-2 font-medium text-white hover:bg-blue-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-900 disabled:opacity-70"
        >
          {asking ? tr.assistant.asking : tr.assistant.ask}
        </button>
      </form>
      {asking && (
        <p role="status" aria-live="polite">
          {tr.assistant.asking}
        </p>
      )}
      {shown && <AnswerCard shown={shown} />}
    </section>
  );
}

function AnswerCard({ shown }: { shown: Shown }) {
  const { reply } = shown;
  return (
    <div role="status" className="flex flex-col gap-2 rounded border border-slate-400 p-4">
      <p className="text-sm text-slate-700">{tr.assistant.yourQuestion}</p>
      <p className="whitespace-pre-line [overflow-wrap:anywhere]">{shown.question}</p>
      <div className="flex flex-wrap items-center gap-2 text-sm font-bold text-amber-950">
        <span className="rounded border border-amber-800 bg-amber-100 px-2 py-0.5">
          {tr.compare.sourceName(reply.source)}
        </span>
        {reply.provider === 'fake' ? (
          <span className="rounded border border-amber-800 bg-amber-100 px-2 py-0.5">
            {tr.assistant.sampleAnswer}
          </span>
        ) : (
          <span className="rounded border border-slate-600 px-2 py-0.5 text-slate-900">
            {tr.assistant.provider(reply.provider)}
          </span>
        )}
      </div>
      <p className="whitespace-pre-line [overflow-wrap:anywhere]">{reply.text}</p>
      {reply.references.length > 0 && (
        <div>
          <p className="text-sm font-medium">{tr.assistant.referencesTitle}</p>
          <ul className="list-disc pl-5">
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
