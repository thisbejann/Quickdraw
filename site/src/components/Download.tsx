import { useState } from 'react';
import release from '../release.json';
import { formatDate, formatSize } from '../../scripts/release-lib.mjs';

export const DOWNLOAD_LABEL = `Download Quickdraw ${release.version}`;

export function DownloadButton({ className = '' }: { className?: string }) {
  return (
    <a
      href="/Quickdraw.exe"
      download
      className={`inline-flex items-center gap-3 rounded-lg bg-accent px-6 py-3.5 text-base font-semibold text-ink transition hover:brightness-110 active:translate-y-px ${className}`}
    >
      <svg viewBox="0 0 20 20" width="18" height="18" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
        <path d="M10 3v10m0 0-4-4m4 4 4-4M4 17h12" />
      </svg>
      {DOWNLOAD_LABEL}
    </a>
  );
}

export function ReleaseFacts() {
  const [copied, setCopied] = useState(false);

  async function copy() {
    try {
      await navigator.clipboard.writeText(release.sha256);
    } catch {
      const area = document.createElement('textarea');
      area.value = release.sha256;
      document.body.append(area);
      area.select();
      document.execCommand('copy');
      area.remove();
    }
    setCopied(true);
    window.setTimeout(() => setCopied(false), 2000);
  }

  return (
    <dl className="m-0 grid grid-cols-[auto_1fr] gap-x-6 gap-y-3 text-sm">
      <dt className="text-muted">Version</dt>
      <dd className="m-0">
        <a className="underline decoration-line underline-offset-4 hover:decoration-accent" href={release.url}>
          {release.tag}
        </a>
      </dd>
      <dt className="text-muted">Released</dt>
      <dd className="m-0">
        <time dateTime={release.publishedAt}>{formatDate(release.publishedAt)}</time>
      </dd>
      <dt className="text-muted">Size</dt>
      <dd className="m-0">{formatSize(release.size)}</dd>
      <dt className="text-muted">SHA256</dt>
      <dd className="m-0 min-w-0">
        <code className="block break-all font-mono text-[0.8rem] leading-relaxed text-text">{release.sha256}</code>
        <button
          type="button"
          onClick={copy}
          className="mt-2 rounded-md border border-line px-3 py-1.5 text-sm font-medium text-text transition hover:border-accent"
        >
          {copied ? 'Copied' : 'Copy SHA256'}
        </button>
        <span role="status" className="sr-only">
          {copied ? 'SHA256 copied to the clipboard' : ''}
        </span>
      </dd>
    </dl>
  );
}
