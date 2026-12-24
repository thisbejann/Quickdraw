import { formatSize } from '../scripts/release-lib.mjs';
import { Bar } from './components/Bar';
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
      <Bar>
        <button type="button" onClick={() => show('how')}>How it works</button>
        <button type="button" onClick={() => show('keys')}>Keys</button>
        <a href="/help">Help</a>
        <a className="wide" href={REPO}>GitHub</a>
      </Bar>
      <main className="scene">
        <Landscape />
        <div className="words">
          <h1>Switch windows with a flick</h1>
          <p>Quickdraw turns Alt+Tab on Windows into a wheel of your open apps, like the weapon wheel in a game.</p>
          <div className="get-it">
            <a href="/Quickdraw.exe" download className="download" onClick={() => show('file')}>Download for Windows</a>
            <button type="button" className="link" onClick={() => show('file')}>Version {release.version}, {formatSize(release.size)}</button>
            <a className="link" href="/changelog">What’s new</a>
          </div>
        </div>
        <Dial />
      </main>
      {panel}
    </>
  );
}
