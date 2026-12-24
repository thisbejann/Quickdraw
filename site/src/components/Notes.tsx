import type { ComponentProps } from 'react';
import Markdown from 'react-markdown';
import remarkGfm from 'remark-gfm';
import { REPO } from '../links';

/** GitHub's generated notes spell out whole URLs. A pull request or a comparison reads better short. */
function NoteLink({ href, children }: ComponentProps<'a'>) {
  const short = href && children === href && href.startsWith(`${REPO}/`)
    ? href.slice(REPO.length + 1).replace(/^pull\/(\d+)$/, '#$1').replace(/^compare\//, '')
    : children;
  return <a href={href}>{short}</a>;
}

// The page owns h1 and each release h2, so the headings inside a release's notes start at h3.
const COMPONENTS = { a: NoteLink, h1: 'h3', h2: 'h3', h3: 'h4' } as const;

/** A release's notes. Raw HTML is dropped and script URLs are emptied, so notes can't run anything. */
export const Notes = ({ markdown }: { markdown: string }) => (
  <div className="notes">
    <Markdown remarkPlugins={[remarkGfm]} skipHtml components={COMPONENTS}>{markdown}</Markdown>
  </div>
);
