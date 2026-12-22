import { useEffect, useState } from 'react';
import { APPS } from '../apps';
import { useReducedMotion } from '../hooks';

// The app's own geometry (#50), scaled from its outer radius of 232.
const OUTER = 178;
const INNER = 92;
const SIDE = 150;
const SKEW = 0.17;
const TURN = 0.0297; // Turns the blade so the icon sits in its middle.
const ICON_RADIUS = 135;
const ICON = 33;
const STEP = Math.PI / 4;
const angle = (slot: number) => slot * STEP - Math.PI / 2;
const at = (radius: number, a: number) => `${(Math.cos(a) * radius).toFixed(2)} ${(Math.sin(a) * radius).toFixed(2)}`;

/** One shutter blade. `inner` is the radius of the hole and `skew` how far the blade leans; both change as the shutter opens. */
export function blade(slot: number, inner = INNER, skew = SKEW) {
  const a = angle(slot) + TURN;
  const n = STEP / 2 - 0.045;
  const o = STEP / 2 - 0.024;
  return `M${at(inner, a - n - skew)}A${SIDE} ${SIDE} 0 0 1 ${at(OUTER, a - o + skew)}A${OUTER} ${OUTER} 0 0 1 ${at(OUTER, a + o + skew)}A${SIDE} ${SIDE} 0 0 0 ${at(inner, a + n - skew)}A${inner} ${inner} 0 0 0 ${at(inner, a - n - skew)}Z`;
}

/** `count` points along a blade's outline. */
export function outline(slot: number, count: number, inner?: number) {
  const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
  path.setAttribute('d', blade(slot, inner));
  const length = path.getTotalLength();
  return Array.from({ length: count }, (_, k) => path.getPointAtLength((length * k) / count));
}

/** The Slot a Flick points at. Only the direction counts. */
export const slotToward = (dx: number, dy: number) => (Math.round((Math.atan2(dy, dx) + Math.PI / 2) / STEP) + 8) % 8;

/** Runs from 0 to 1 once, while the shutter opens. */
function useShutter() {
  const reduced = useReducedMotion();
  const [t, setT] = useState(reduced ? 1 : 0);
  useEffect(() => {
    if (reduced) {
      setT(1);
      return;
    }
    const start = performance.now();
    let frame = requestAnimationFrame(function tick(now) {
      const u = Math.min(1, Math.max(0, (now - start) / 700));
      setT(1 - (1 - u) ** 3);
      if (u < 1) frame = requestAnimationFrame(tick);
    });
    return () => cancelAnimationFrame(frame);
  }, [reduced]);
  return t;
}

/** The Wheel as SVG: blades, icons and the options a screen reader hears. `turn` is in degrees, and icons stay upright. */
export function Blades({ selected, turn, idPrefix }: { selected: number; turn: number; idPrefix: string }) {
  const t = useShutter();
  return (
    <svg viewBox="-180 -180 360 360" className="blades" style={{ rotate: `${turn}deg` }}>
      {APPS.map((app, i) => {
        const on = i === selected;
        return (
          <g key={app.name} id={`${idPrefix}-${i}`} role="option" aria-selected={on} aria-label={app.name}>
            <path d={blade(i, 5 + (INNER - 5) * t, 1.15 - (1.15 - SKEW) * t)} className={`blade ${on && t > 0.7 ? 'is-on' : ''}`} />
            <g transform={`translate(${at(ICON_RADIUS, angle(i))}) rotate(${-turn})`} opacity={Math.max(0, (t - 0.7) / 0.3)}>
              <svg x={-ICON / 2} y={-ICON / 2} width={ICON} height={ICON} viewBox="0 0 48 48" className={`slot-icon ${on ? 'is-on' : ''}`}>{app.icon}</svg>
            </g>
          </g>
        );
      })}
    </svg>
  );
}
