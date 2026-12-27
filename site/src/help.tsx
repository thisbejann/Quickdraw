import type { ReactNode } from 'react';
import { KeyList } from './components/Keys';
import { Page } from './components/Page';
import { render } from './render';

// README.md is the source of truth for everything on this page. Change it first.
const SECTIONS: { id: string; title: string; body: ReactNode }[] = [
  {
    id: 'install',
    title: 'Install',
    body: (
      <>
        <p>You need 64-bit Windows 11, or Windows 10 version 1903 or later. Nothing else has to be installed.</p>
        <ol>
          <li><a href="/Quickdraw.exe" download>Download Quickdraw.exe</a>.</li>
          <li>Move it to a folder where it can stay.</li>
          <li>Run it. Its icon appears near the clock. It may be behind the <b>^</b> arrow.</li>
        </ol>
        <p>Windows may warn you, because the file isn’t signed. See <a href="#limits">Known limits</a>.</p>
        <h3>The tray icon</h3>
        <p>Right-click the icon for these options.</p>
        <ul>
          <li><b>Settings…</b> opens a window with the switches below and a <b>Sensitivity</b> slider, which sets how far you move the mouse to pick an app. Double-clicking the icon opens it too.</li>
          <li><b>Enabled:</b> turn it off to get Windows’ own Alt+Tab back.</li>
          <li><b>Mute sounds:</b> turns the Wheel’s sounds off.</li>
          <li><b>Darken the screen:</b> turn it off to keep the screen behind the Wheel as it is.</li>
          <li><b>Start with Windows:</b> starts Quickdraw when you sign in.</li>
          <li><b>Exit:</b> quits Quickdraw.</li>
        </ul>
      </>
    ),
  },
  {
    id: 'update',
    title: 'Update',
    body: (
      <>
        <ol>
          <li>Right-click the tray icon and choose <b>Exit</b>.</li>
          <li><a href="/Quickdraw.exe" download>Download the new Quickdraw.exe</a>.</li>
          <li>Replace the old file with it, then run it.</li>
        </ol>
        <p>Your Pins and settings are kept. They are in <code>%LOCALAPPDATA%\Quickdraw</code>, not beside the file.</p>
        <p>If the new file is in a different place, turn on <b>Start with Windows</b> again.</p>
        <p><a href="/changelog">See what changed in each release</a></p>
      </>
    ),
  },
  {
    id: 'uninstall',
    title: 'Uninstall',
    body: (
      <ol>
        <li>Right-click the tray icon. If <b>Start with Windows</b> is ticked, choose it to turn it off.</li>
        <li>Choose <b>Exit</b>.</li>
        <li>Delete <code>Quickdraw.exe</code>.</li>
        <li>To remove your Pins and settings too, delete the folder <code>%LOCALAPPDATA%\Quickdraw</code>.</li>
      </ol>
    ),
  },
  {
    id: 'controls',
    title: 'Controls',
    body: (
      <>
        <p>Tap Alt+Tab quickly to go back to the previous app. Hold it to open the Wheel, then keep holding Alt.</p>
        <KeyList />
        <p>The Strip under the Wheel shows the selected app’s windows.</p>
        <p>The Pinned Page holds up to 8 apps. Choosing one that isn’t running starts it.</p>
      </>
    ),
  },
  {
    id: 'limits',
    title: 'Known limits',
    body: (
      <ul>
        <li><b>Windows may warn you about the file</b>, because it isn’t signed. If you see “Windows protected your PC”, choose <b>More info</b>, then <b>Run anyway</b>.</li>
        <li><b>Smart App Control may block Quickdraw</b>, with no <b>Run anyway</b> button. You can see whether it’s on in Windows Security → App &amp; browser control → Smart App Control settings. Whether to change it is up to you.</li>
        <li><b>Over an admin window</b> you get Windows’ own Alt+Tab, because Quickdraw doesn’t run as admin.</li>
      </ul>
    ),
  },
];

render(
  <Page title="Help" intro="Install, update and remove Quickdraw, and learn its controls.">
    <nav className="contents" aria-label="On this page">
      {SECTIONS.map(({ id, title }) => <a key={id} className="quiet" href={`#${id}`}>{title}</a>)}
    </nav>
    {SECTIONS.map(({ id, title, body }) => (
      <section className="card" key={id} id={id} aria-labelledby={`${id}-title`}>
        <h2 id={`${id}-title`}>{title}</h2>
        <div className="notes">{body}</div>
      </section>
    ))}
  </Page>,
);
