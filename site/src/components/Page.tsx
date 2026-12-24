import type { ReactNode } from 'react';
import { REPO } from '../links';
import { Bar } from './Bar';
import { Landscape } from './Landscape';

/** The layout of a page that is read rather than played with: the bar, a title and a column that scrolls. */
export function Page({ title, intro, children }: { title: string; intro: ReactNode; children: ReactNode }) {
  return (
    <>
      <Landscape />
      <Bar>
        <a href="/help">Help</a>
        <a href="/Quickdraw.exe" download>Download</a>
        <a className="wide" href={REPO}>GitHub</a>
      </Bar>
      <main className="page">
        <header>
          <h1>{title}</h1>
          <p>{intro}</p>
        </header>
        {children}
      </main>
    </>
  );
}
