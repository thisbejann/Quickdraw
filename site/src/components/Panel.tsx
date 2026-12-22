import { useRef, useState, type ReactNode } from 'react';
import { flushSync } from 'react-dom';
import { formatDate, formatSize } from '../../scripts/release-lib.mjs';
import { REPO } from '../links';
import release from '../release.json';
import { Key, KeyList, Mouse } from './Keys';
import WheelMedia from './WheelMedia';

export type PanelName = 'how' | 'keys' | 'file';

function CopyHash() {
  const [note, setNote] = useState('Copy SHA256');
  async function copy() {
    try {
      await navigator.clipboard.writeText(release.sha256);
      setNote('Copied');
    } catch {
      setNote('Select it by hand');
    }
    window.setTimeout(() => setNote('Copy SHA256'), 2000);
  }
  return <button type="button" className="quiet" onClick={copy} aria-live="polite">{note}</button>;
}

const PANELS: Record<PanelName, { title: string; body: ReactNode }> = {
  how: {
    title: 'How it works',
    body: (
      <>
        <ol className="steps">
          <li><span className="caps"><Key down>Alt</Key><Key down>Tab</Key></span><b>Hold</b><p>The Wheel opens over your screen.</p></li>
          <li><span className="caps"><Key down>Alt</Key><Mouse part="move" /></span><b>Flick</b><p>Move the mouse toward an app.</p></li>
          <li><span className="caps"><Key>Alt</Key></span><b>Let go</b><p>That app comes to the front.</p></li>
        </ol>
        <WheelMedia />
        <p>This is version {release.version}, the one you download today. The Wheel drawn on this page has a new look that isn’t in it yet. The controls are the same.</p>
      </>
    ),
  },
  keys: { title: 'Keys', body: <><p>These work while you hold Alt.</p><KeyList /></> },
  file: {
    title: 'Before you run it',
    body: (
      <>
        <p>Quickdraw is one file, with no installer. Put it in a folder where it can stay, then run it. Its icon appears near the clock.</p>
        <p><b>Windows may warn you.</b> The file isn’t signed yet. Choose <b>More info</b>, then <b>Run anyway</b>. Smart App Control can block it without that button.</p>
        <p><b>Over an admin window</b> you get Windows’ own Alt+Tab, because Quickdraw doesn’t run as admin.</p>
        <p><b>Coming from GTAltTab?</b> Quit it first. Your pins and settings stay.</p>
        <dl>
          <div><dt>Version</dt><dd><a href={release.url}>{release.version}</a>, {formatDate(release.publishedAt)}, {formatSize(release.size)}</dd></div>
          <div><dt>Needs</dt><dd>64-bit Windows 11, or Windows 10 version 1903 or later</dd></div>
          <div><dt>SHA256</dt><dd><code>{release.sha256}</code><CopyHash /></dd></div>
        </dl>
        <p className="legal">MIT licensed. Not affiliated with Rockstar Games or Take-Two Interactive. <a href={`${REPO}/blob/main/THIRD-PARTY-NOTICES.md`}>Third-party notices</a></p>
      </>
    ),
  },
};

/** The one dialog of the page, and the function that opens it. */
export function usePanel() {
  const [name, setName] = useState<PanelName | null>(null);
  const dialog = useRef<HTMLDialogElement>(null);
  const show = (next: PanelName) => {
    // The content has to be there before the opening animation starts.
    flushSync(() => setName(next));
    if (!dialog.current!.open) dialog.current!.showModal();
  };
  const close = () => dialog.current?.close();
  // The content stays until the closing animation is over.
  const closed = () => window.setTimeout(() => { if (!dialog.current?.open) setName(null); }, 260);
  const panel = (
    <dialog ref={dialog} className="panel" aria-labelledby="panel-title" onClose={closed} onClick={(e) => e.target === e.currentTarget && close()}>
      {name && (
        <div>
          <header><h2 id="panel-title">{PANELS[name].title}</h2><button type="button" className="quiet" onClick={close}>Close</button></header>
          {PANELS[name].body}
        </div>
      )}
    </dialog>
  );
  return { show, panel };
}
