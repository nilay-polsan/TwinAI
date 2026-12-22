/** How long the object URL lives: a browser starts the download from it after the click, so it is released a moment later, not at once. */
const RELEASE_AFTER_MS = 1000;

/** Spec 0050: offers a text as a file to download, entirely in the browser (a Blob and a temporary link; no request is made). */
export function downloadText(fileName: string, text: string): void {
  const url = URL.createObjectURL(new Blob([text], { type: 'text/csv;charset=utf-8' }));
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  link.hidden = true;
  document.body.append(link);
  link.click();
  link.remove();
  setTimeout(() => {
    URL.revokeObjectURL(url);
  }, RELEASE_AFTER_MS);
}
