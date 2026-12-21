// Abstract geometry of the Wheel: eight Slots around a Hub. No app names or icons; it only shows the direction idea.
const R_OUT = 150;
const R_IN = 58;
const GAP = 0.025;

function wedge(i: number) {
  const a0 = (i / 8) * Math.PI * 2 - Math.PI / 2 - Math.PI / 8 + GAP;
  const a1 = a0 + Math.PI / 4 - GAP * 2;
  const p = (r: number, a: number) => `${(160 + r * Math.cos(a)).toFixed(2)} ${(160 + r * Math.sin(a)).toFixed(2)}`;
  return `M${p(R_IN, a0)} L${p(R_OUT, a0)} A${R_OUT} ${R_OUT} 0 0 1 ${p(R_OUT, a1)} L${p(R_IN, a1)} A${R_IN} ${R_IN} 0 0 0 ${p(R_IN, a0)}Z`;
}

const SELECTED = 2; // the Slot on the right
const angle = (SELECTED / 8) * Math.PI * 2 - Math.PI / 2;

export default function Flick() {
  return (
    <svg viewBox="0 0 320 320" className="h-auto w-full max-w-[340px]" aria-hidden="true">
      {Array.from({ length: 8 }, (_, i) => (
        <path
          key={i}
          d={wedge(i)}
          fill="#6ea3ff"
          fillOpacity={i === SELECTED ? 0.16 : 0.06}
          stroke="#252b38"
          strokeWidth="1.5"
          className={i === SELECTED ? 'flick-slot' : undefined}
        />
      ))}
      <circle cx="160" cy="160" r="46" fill="#0a0c11" stroke="#252b38" strokeWidth="1.5" />
      <circle
        cx="160"
        cy="160"
        r="6"
        fill="#e9ecf3"
        className="flick-dot"
        style={{ ['--fx' as string]: `${Math.cos(angle) * 34}px`, ['--fy' as string]: `${Math.sin(angle) * 34}px` }}
      />
    </svg>
  );
}
