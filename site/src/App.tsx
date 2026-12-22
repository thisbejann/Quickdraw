import { formatSize } from '../scripts/release-lib.mjs';
import { APPS } from './apps';
import { blade } from './components/Blades';
import Dial from './components/Dial';
import { Landscape } from './components/Landscape';
import { usePanel } from './components/Panel';
import { REPO } from './links';
import release from './release.json';

/** The whole site on one screen. Everything that isn't the pitch opens in a panel. */
export default function App() {
  const { show, panel } = usePanel();
  return (
    <>
      <header className="bar">
        <a href="/" className="mark"><svg viewBox="-180 -180 360 360" aria-hidden="true">{APPS.map((app, i) => <path key={app.name} d={blade(i, 70)} />)}</svg>Quickdraw</a>
        <nav aria-label="Page">
          <button type="button" onClick={() => show('how')}>How it works</button>
          <button type="button" onClick={() => show('keys')}>Keys</button>
          <a href={REPO}>GitHub</a>
        </nav>
      </header>
      <main className="scene">
        <Landscape />
        <div className="words">
          <h1>Switch windows with a flick</h1>
          <p>Quickdraw turns Alt+Tab on Windows into a wheel of your open apps, like the weapon wheel in a game.</p>
          <div className="get-it">
            <a href="/Quickdraw.exe" download className="download" onClick={() => show('file')}>Download for Windows</a>
            <button type="button" className="link" onClick={() => show('file')}>Version {release.version}, {formatSize(release.size)}</button>
          </div>
        </div>
        <Dial />
      </main>
      {panel}
    </>
  );
}
