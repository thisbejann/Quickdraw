import { DownloadButton, ReleaseFacts } from './components/Download';
import Flick from './components/Flick';
import WheelMedia from './components/WheelMedia';
import release from './release.json';
import { formatSize } from '../scripts/release-lib.mjs';

const REPO = 'https://github.com/thisbejann/Quickdraw';

const controls: [React.ReactNode, string][] = [
  ['Move the mouse toward an App', 'Select it'],
  [<><kbd>Tab</kbd> or <kbd>Shift</kbd>+<kbd>Tab</kbd></>, 'Select the next or previous App'],
  [<>Mouse wheel, <kbd>↑</kbd> or <kbd>↓</kbd></>, 'Pick between Windows of the selected App'],
  [<><kbd>Q</kbd> or <kbd>E</kbd>, or <kbd>←</kbd> or <kbd>→</kbd></>, 'Change Page'],
  ['Right-click the selected App', 'Pin it. On the Pinned Page, this unpins it'],
  [<>Release <kbd>Alt</kbd>, or left-click</>, 'Switch to the selected App'],
  [<kbd>Esc</kbd>, 'Close the Wheel without switching'],
];

const tray: [string, string][] = [
  ['Enabled', "Turn it off to get Windows' own Alt+Tab back."],
  ['Mute sounds', "Turns the Wheel's sounds off."],
  ['Start with Windows', 'Starts Quickdraw when you sign in. If you move the .exe, turn this on again.'],
  ['Exit', 'Quits Quickdraw.'],
];

const wrap = 'mx-auto w-full max-w-[1180px] px-5 sm:px-8';
const h2 = 'text-balance text-3xl font-semibold leading-tight tracking-tight sm:text-4xl';

export default function App() {
  return (
    <>
      <a href="#main" className="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-50 focus:rounded-md focus:bg-accent focus:px-4 focus:py-2 focus:text-ink">
        Skip to content
      </a>

      <header className={`${wrap} flex items-center justify-between py-5`}>
        <a href="/" className="flex items-center gap-2.5 text-lg font-semibold tracking-tight" aria-label="Quickdraw, home">
          <svg viewBox="0 0 32 32" width="26" height="26" aria-hidden="true">
            <circle cx="16" cy="16" r="12.5" fill="none" stroke="#6ea3ff" strokeWidth="3" />
            <path d="M16 3.5a12.5 12.5 0 0 1 10.8 6.3L16 16z" fill="#6ea3ff" />
          </svg>
          Quickdraw
        </a>
        <nav aria-label="Main" className="flex items-center gap-4 text-sm text-muted sm:gap-7">
          <a className="hidden hover:text-text min-[400px]:inline" href="#controls">Controls</a>
          <a className="hover:text-text" href="#download">Download</a>
          <a className="hover:text-text" href={REPO}>GitHub</a>
        </nav>
      </header>

      <main id="main">
        {/* Opening */}
        <section className={`${wrap} grid items-center gap-10 pb-20 pt-10 lg:grid-cols-[minmax(0,5fr)_minmax(0,6fr)] lg:gap-14 lg:pb-28 lg:pt-16`} aria-labelledby="hero-title">
          <div>
            <h1 id="hero-title" className="text-balance text-[2.6rem] font-semibold leading-[1.04] tracking-tight sm:text-[3.4rem] lg:text-[3.3rem] xl:text-[4.25rem]">
              Alt+Tab, as a weapon wheel.
            </h1>
            <p className="mt-6 max-w-[34ch] text-lg leading-relaxed text-muted sm:text-xl">
              Hold <kbd>Alt</kbd>+<kbd>Tab</kbd>, flick the mouse toward an app, and let go of <kbd>Alt</kbd> to switch to it.
            </p>
            <div className="mt-9 flex flex-wrap items-center gap-x-6 gap-y-4">
              <DownloadButton />
              <p className="text-sm text-muted">
                Windows .exe, {formatSize(release.size)}.<br />
                <a className="underline decoration-line underline-offset-4 hover:decoration-accent" href="#download">
                  SHA256, requirements and the Windows warning
                </a>
              </p>
            </div>
          </div>
          <WheelMedia />
        </section>

        {/* How it works */}
        <section className="border-y border-line bg-panel" aria-labelledby="moves-title">
          <div className={`${wrap} grid items-center gap-12 py-20 md:grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)] lg:py-28`}>
            <div className="mx-auto w-full max-w-[340px] md:mx-0">
              <Flick />
              <p className="mt-3 text-sm text-muted">Only the direction of the Flick counts, not how far you move.</p>
            </div>
            <div>
              <h2 id="moves-title" className={h2}>Hold, flick, release.</h2>
              <ol className="mt-9 grid gap-7">
                <li className="grid grid-cols-[5.5rem_1fr] gap-4">
                  <span className="pt-1 text-lg font-semibold text-accent">Hold</span>
                  <p className="leading-relaxed text-muted">
                    Hold <kbd>Alt</kbd>+<kbd>Tab</kbd>. The Wheel opens after about 150 ms, with one Slot for each App, over a grayed-out screen.
                    A quick tap skips the Wheel and goes back to the previous App.
                  </p>
                </li>
                <li className="grid grid-cols-[5.5rem_1fr] gap-4">
                  <span className="pt-1 text-lg font-semibold text-accent">Flick</span>
                  <p className="leading-relaxed text-muted">
                    Move the mouse from the Hub toward an App to select it. A short Flick and a long one pick the same Slot.
                  </p>
                </li>
                <li className="grid grid-cols-[5.5rem_1fr] gap-4">
                  <span className="pt-1 text-lg font-semibold text-accent">Release</span>
                  <p className="leading-relaxed text-muted">
                    Let go of <kbd>Alt</kbd> to switch to the selected App. <kbd>Esc</kbd> closes the Wheel without switching.
                  </p>
                </li>
              </ol>
            </div>
          </div>
        </section>

        {/* Controls */}
        <section id="controls" className={`${wrap} py-20 lg:py-28`} aria-labelledby="controls-title">
          <div className="grid gap-10 lg:grid-cols-[minmax(0,5fr)_minmax(0,7fr)] lg:gap-16">
            <div>
              <h2 id="controls-title" className={h2}>Keep holding <kbd>Alt</kbd>, then pick.</h2>
              <p className="mt-5 max-w-[36ch] leading-relaxed text-muted">
                With the Wheel open, the mouse and the keyboard both work. Use whichever is closer.
              </p>
            </div>
            <table className="w-full border-collapse text-left">
              <caption className="sr-only">Controls while the Wheel is open</caption>
              <thead className="sr-only">
                <tr><th scope="col">Do this</th><th scope="col">To</th></tr>
              </thead>
              <tbody>
                {controls.map(([doThis, to], i) => (
                  <tr key={i} className="border-t border-line last:border-b">
                    <th scope="row" className="w-1/2 py-4 pr-4 text-left align-top font-medium leading-loose">{doThis}</th>
                    <td className="py-4 align-top leading-loose text-muted">{to}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>

        {/* Pages, Pins, Strip, tray */}
        <section className="border-t border-line" aria-labelledby="pins-title">
          <div className={`${wrap} grid gap-12 py-20 md:grid-cols-2 lg:gap-20 lg:py-28`}>
            <div>
              <h2 id="pins-title" className={h2}>Pin the Apps you reach for.</h2>
              <p className="mt-6 leading-relaxed text-muted">
                The Wheel shows eight Slots at a time. The Apps Page lists your running Apps, most recently used first. Right-click an App to Pin it. The Pinned Page holds up to 8 Pins,
                each in a fixed Slot, and choosing a Pin that isn't running starts it.
              </p>
              <p className="mt-4 leading-relaxed text-muted">
                When the selected App has more than one Window, a Strip of their thumbnails shows under the Wheel. The mouse wheel or <kbd>↑</kbd>/<kbd>↓</kbd> moves along it.
              </p>
            </div>
            <div>
              <h3 className="text-lg font-semibold">Right-click the tray icon</h3>
              <p className="mt-2 text-sm text-muted">The icon sits in the notification area, near the clock. It may be behind the <kbd>^</kbd> arrow.</p>
              <dl className="mt-5 m-0">
                {tray.map(([name, what]) => (
                  <div key={name} className="grid gap-1 border-t border-line py-4 sm:grid-cols-[10rem_1fr] sm:gap-6">
                    <dt className="font-medium">{name}</dt>
                    <dd className="m-0 leading-relaxed text-muted">{what}</dd>
                  </div>
                ))}
              </dl>
            </div>
          </div>
        </section>

        {/* Download */}
        <section id="download" className="border-t border-line bg-panel" aria-labelledby="download-title">
          <div className={`${wrap} grid gap-12 py-20 lg:grid-cols-2 lg:gap-20 lg:py-28`}>
            <div>
              <h2 id="download-title" className={h2}>Download Quickdraw</h2>
              <h3 className="mt-8 text-lg font-semibold">What you need</h3>
              <p className="mt-2 leading-relaxed text-muted">
                64-bit Windows 11, or Windows 10 version 1903 or later. Nothing else has to be installed.
              </p>
              <h3 className="mt-8 text-lg font-semibold">Run it</h3>
              <ol className="mt-2 list-decimal space-y-1.5 pl-5 leading-relaxed text-muted marker:text-text">
                <li>Download <code className="font-mono text-[0.9em] text-text">Quickdraw.exe</code>.</li>
                <li>Move it to a folder where it can stay.</li>
                <li>Run it. An icon appears in the notification area.</li>
              </ol>
              <p className="mt-6 text-sm leading-relaxed text-muted">
                Upgrading from GTAltTab? Quit it from its icon, then run <code className="font-mono text-text">Quickdraw.exe</code>. Your Pins, settings and <strong className="font-medium text-text">Start with Windows</strong> entry are kept.
              </p>
            </div>

            <div>
              <div className="rounded-2xl border border-line bg-ink p-6 sm:p-8">
                <DownloadButton />
                <div className="mt-7"><ReleaseFacts /></div>
                <p className="mt-6 text-sm text-muted">
                  This file is served from this site and is byte-identical to the one on the{' '}
                  <a className="underline decoration-line underline-offset-4 hover:decoration-accent" href={release.url}>GitHub release page</a>.
                </p>
              </div>

              <div className="mt-8 border-l-2 border-accent pl-5">
                <h3 className="text-lg font-semibold">Windows may warn you</h3>
                <p className="mt-2 text-sm leading-relaxed text-muted">
                  The .exe isn't signed yet. If you see "Windows protected your PC", choose <strong className="font-medium text-text">More info</strong>, then <strong className="font-medium text-text">Run anyway</strong>.
                </p>
                <p className="mt-3 text-sm leading-relaxed text-muted">
                  <strong className="font-medium text-text">Smart App Control may block Quickdraw outright</strong>, because the .exe isn't signed yet, and then there is no Run anyway.
                  You can see whether it's on in Windows Security → App &amp; browser control → Smart App Control settings. Whether to change it is up to you.
                </p>
                <p className="mt-3 text-sm leading-relaxed text-muted">
                  Windows' own Alt+Tab appears while an admin window has focus, because Quickdraw doesn't run as admin.
                </p>
              </div>
            </div>
          </div>
        </section>
      </main>

      <footer className="border-t border-line">
        <div className={`${wrap} flex flex-col gap-5 py-10 text-sm text-muted sm:flex-row sm:items-center sm:justify-between`}>
          <p className="max-w-[52ch] leading-relaxed">
            Quickdraw is MIT licensed. It is not affiliated with Rockstar Games or Take-Two Interactive.
          </p>
          <nav aria-label="Project" className="flex flex-wrap gap-x-6 gap-y-2">
            <a className="hover:text-text" href={REPO}>Source on GitHub</a>
            <a className="hover:text-text" href={release.url}>Release {release.tag}</a>
            <a className="hover:text-text" href={`${REPO}/blob/main/THIRD-PARTY-NOTICES.md`}>Third-party notices</a>
          </nav>
        </div>
      </footer>
    </>
  );
}
