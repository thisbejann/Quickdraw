import { useRef, useState } from 'react';
import { useReducedMotion } from '../hooks';

const ALT = 'Screen recording of the Quickdraw Wheel over a dimmed Windows desktop, moving between Character Map, Clock and Calculator. Calculator then comes to the front.';

/** The recording of the real Wheel. With reduced motion it does not autoplay; the poster shows until the visitor plays it. */
export default function WheelMedia() {
  const reduced = useReducedMotion();
  const video = useRef<HTMLVideoElement>(null);
  const [playing, setPlaying] = useState(!reduced);
  const toggle = () => {
    const el = video.current;
    if (!el) return;
    if (el.paused) void el.play();
    else el.pause();
  };
  return (
    <div className="recording">
      <video ref={video} onPlay={() => setPlaying(true)} onPause={() => setPlaying(false)} poster="/media/wheel.png" autoPlay={!reduced} muted loop playsInline aria-label={ALT}>
        <source src="/media/wheel.mp4" type="video/mp4" />
      </video>
      <button type="button" onClick={toggle}>{playing ? 'Pause' : 'Play'}</button>
    </div>
  );
}
