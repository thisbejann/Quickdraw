import { useEffect, useRef, useState, type KeyboardEvent, type PointerEvent } from 'react';
import { APPS } from '../apps';
import { useReducedMotion } from '../hooks';
import { Blades, outline, slotToward } from './Blades';
import { GlassBlades } from './GlassBlades';

/** Eases toward `goal` once it changes. */
function useEased(goal: number) {
  const reduced = useReducedMotion();
  const [value, setValue] = useState(goal);
  const now = useRef(goal);
  useEffect(() => {
    let frame = requestAnimationFrame(function tick() {
      const left = goal - now.current;
      now.current = reduced || Math.abs(left) < 0.05 ? goal : now.current + left * 0.16;
      setValue(now.current);
      if (now.current !== goal) frame = requestAnimationFrame(tick);
    });
    return () => cancelAnimationFrame(frame);
  }, [goal, reduced]);
  return value;
}

/** Each blade's outline as a CSS polygon. Browsers don't blur the backdrop inside an SVG clip path. */
const OUTLINES = APPS.map((_, i) => `polygon(${outline(i, 90).map((p) => `${(50 + p.x / 3.6).toFixed(2)}% ${(50 + p.y / 3.6).toFixed(2)}%`).join()})`);

/** A Wheel to try, as large as the room it gets. Pointing at a blade selects it, and clicking turns it to the top. */
export default function Dial() {
  const dial = useRef<HTMLDivElement>(null);
  const [selected, setSelected] = useState(1);
  const [win, setWin] = useState(0);
  const [goal, setGoal] = useState(-45);
  const turn = useEased(goal);
  const app = APPS[selected];

  const select = (slot: number) => {
    if (slot === selected) return;
    setSelected(slot);
    setWin(0);
  };
  // Turns the Slot to the top, the short way round.
  const face = (slot: number) => setGoal(goal + ((((-slot * 45 - goal) % 360) + 540) % 360) - 180);

  const aim = (e: PointerEvent) => {
    const box = dial.current!.getBoundingClientRect();
    const dx = e.clientX - (box.left + box.width / 2);
    const dy = e.clientY - (box.top + box.height / 2);
    const reach = Math.hypot(dx, dy) / box.width;
    // Only the blades aim, from the edge of the hole to a little past the rim.
    if (reach < 0.25 || reach > 0.54) return null;
    const back = (-turn * Math.PI) / 180;
    const slot = slotToward(dx * Math.cos(back) - dy * Math.sin(back), dx * Math.sin(back) + dy * Math.cos(back));
    select(slot);
    return slot;
  };
  const onKeyDown = (e: KeyboardEvent) => {
    const step = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
    const roll = { ArrowDown: 1, ArrowUp: -1 }[e.key];
    if (step) {
      const next = (selected + step + 8) % 8;
      select(next);
      face(next);
    } else if (roll) setWin((win + roll + app.windows) % app.windows);
    else return;
    e.preventDefault();
  };

  return (
    <div className="stage">
      <div className="wheel">
        <div
          className="dial" ref={dial} tabIndex={0} role="listbox" aria-activedescendant={`slot-${selected}`}
          aria-label="The Wheel. Left and right arrows choose an app, up and down choose its window."
          onPointerMove={aim} onPointerDown={aim} onKeyDown={onKeyDown}
          onPointerUp={(e) => {
            const slot = aim(e);
            if (slot !== null) face(slot);
          }}
        >
          <div className="frosting" style={{ rotate: `${turn}deg` }}>{OUTLINES.map((clipPath) => <div key={clipPath} className="frost" style={{ clipPath }} />)}</div>
          <GlassBlades turn={turn} />
          <Blades selected={selected} turn={turn} idPrefix="slot" />
        </div>
        <div className="readout" aria-live="polite"><strong>{app.name}</strong>{app.windows > 1 && <span>{win + 1} of {app.windows}</span>}</div>
      </div>
    </div>
  );
}
