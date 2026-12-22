import { useEffect, useRef, useState } from 'react';

const ALT =
  'The Quickdraw Wheel open over a dimmed screen: eight Slots around a Hub that names the selected App, Calculator, whose Slot is lit blue.';

function useReducedMotion() {
  const [reduced, setReduced] = useState(
    () => typeof window !== 'undefined' && window.matchMedia('(prefers-reduced-motion: reduce)').matches,
  );
  useEffect(() => {
    const query = window.matchMedia('(prefers-reduced-motion: reduce)');
    const update = () => setReduced(query.matches);
    query.addEventListener('change', update);
    return () => query.removeEventListener('change', update);
  }, []);
  return reduced;
}

/** The recording of the real Wheel. With reduced motion it does not autoplay; the poster shows until the visitor plays it. */
export default function WheelMedia() {
  const reduced = useReducedMotion();
  const video = useRef<HTMLVideoElement>(null);
  const [playing, setPlaying] = useState(true);
  const toggle = () => {
    const el = video.current;
    if (!el) return;
    if (el.paused) void el.play();
    else el.pause();
  };
  return (
    <figure className="m-0">
      <div className="relative">
        <video
          ref={video}
          onPlay={() => setPlaying(true)}
          onPause={() => setPlaying(false)}
          key={reduced ? 'still' : 'loop'}
          className="block aspect-[16/15] w-full rounded-2xl border border-line bg-black object-cover"
          poster="/media/wheel.png"
          autoPlay={!reduced}
          muted
          loop
          playsInline
          controls={reduced}
          preload={reduced ? 'none' : 'auto'}
          aria-label={ALT}
        >
          <source src="/media/wheel.mp4" type="video/mp4" />
          {ALT}
        </video>
        {!reduced && (
          <button
            type="button"
            onClick={toggle}
            className="absolute bottom-3 right-3 rounded-md border border-line bg-ink/80 px-3 py-1.5 text-sm text-text hover:border-accent"
          >
            {playing ? 'Pause recording' : 'Play recording'}
          </button>
        )}
      </div>
      <figcaption className="mt-3 text-sm text-muted">The Wheel with Calculator selected, from the running app.</figcaption>
    </figure>
  );
}
