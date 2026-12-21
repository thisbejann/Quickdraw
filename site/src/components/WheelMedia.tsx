import { useEffect, useState } from 'react';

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
  return (
    <figure className="m-0">
      <video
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
      <figcaption className="mt-3 text-sm text-muted">The Wheel with Calculator selected, from the running app.</figcaption>
    </figure>
  );
}
