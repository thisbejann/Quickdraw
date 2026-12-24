import { formatDate } from '../scripts/release-lib.mjs';
import { Notes } from './components/Notes';
import { Page } from './components/Page';
import releases from './releases.json';
import { render } from './render';

render(
  <Page title="Changelog" intro="What changed in each release of Quickdraw, newest first.">
    {releases.map((release) => (
      <article className="card release" key={release.tag} id={release.tag}>
        <header>
          <h2>{release.version}</h2>
          <time dateTime={release.publishedAt}>{formatDate(release.publishedAt)}</time>
          {release.prerelease && <span>Prerelease</span>}
          <a href={release.url}>On GitHub</a>
        </header>
        <Notes markdown={release.notes} />
      </article>
    ))}
  </Page>,
);
