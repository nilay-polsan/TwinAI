import { useState } from 'react';
import { downloadText } from '../lib/download';
import { tr } from '../lib/tr';

const BUTTON =
  'self-start rounded-xl border border-indigo-300 bg-white px-4 py-2 text-sm font-semibold text-indigo-900 shadow-sm motion-safe:transition motion-safe:duration-150 hover:bg-indigo-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-indigo-600';

/**
 * Spec 0050: one button that downloads `text` as `fileName`. "Downloaded" is said only for the text that was actually downloaded, so
 * it disappears when the figures on screen change; the live region is always in the page so the announcement is read.
 */
export function CsvDownloadButton({
  label,
  fileName,
  text,
}: {
  label: string;
  fileName: string;
  text: string;
}) {
  const [downloaded, setDownloaded] = useState<string | null>(null);
  return (
    <div className="flex flex-wrap items-center gap-3 print:hidden">
      <button
        type="button"
        className={BUTTON}
        onClick={() => {
          downloadText(fileName, text);
          setDownloaded(text);
        }}
      >
        {label}
      </button>
      <p role="status" aria-live="polite" className="text-sm text-slate-700">
        {downloaded === text ? tr.csv.downloaded : ''}
      </p>
    </div>
  );
}
