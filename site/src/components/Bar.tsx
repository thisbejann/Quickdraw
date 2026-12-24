import type { ReactNode } from 'react';
import { APPS } from '../apps';
import { blade } from './Blades';

/** The bar every page starts with: the logo, which leads home, and that page's links. */
export function Bar({ children }: { children: ReactNode }) {
  return (
    <header className="bar">
      <a href="/" className="mark"><svg viewBox="-180 -180 360 360" aria-hidden="true">{APPS.map((app, i) => <path key={app.name} d={blade(i, 70)} />)}</svg>Quickdraw</a>
      <nav aria-label="Page">{children}</nav>
    </header>
  );
}
