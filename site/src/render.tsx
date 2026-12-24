import { StrictMode, type ReactNode } from 'react';
import { flushSync } from 'react-dom';
import { createRoot } from 'react-dom/client';
import './index.css';

/** Every page's entry point renders itself with this. */
export function render(page: ReactNode) {
  const root = createRoot(document.getElementById('root')!);
  flushSync(() => root.render(<StrictMode>{page}</StrictMode>));
  // The browser looked for the address's #anchor before the page was there, so go to it now.
  if (location.hash) document.getElementById(location.hash.slice(1))?.scrollIntoView();
}
