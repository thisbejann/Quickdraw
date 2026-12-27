// x, y, radius and opacity. Fixed, so the sky is the same on every load.
const STARS = Array.from({ length: 110 }, (_, i) => [(i * 619) % 1600, (i * 263) % 540, 0.6 + (i % 5) * 0.22, 0.2 + (i % 7) * 0.09]);

/** Mountains at night, behind the whole page. */
export const Landscape = () => (
  <svg className="landscape" viewBox="0 0 1600 1000" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
    <defs>
      <linearGradient id="sky" x2="0" y2="1"><stop stopColor="#05080d" /><stop offset=".42" stopColor="#101c28" /><stop offset=".62" stopColor="#22364a" /><stop offset=".72" stopColor="#2b4257" /></linearGradient>
      <radialGradient id="sun" cx="1250" cy="530" r="620" gradientUnits="userSpaceOnUse"><stop stopColor="#e8f1f8" stopOpacity=".5" /><stop offset=".09" stopColor="#9db9d0" stopOpacity=".26" /><stop offset="1" stopColor="#6f93b0" stopOpacity="0" /></radialGradient>
      {[['#22323f', '#2f4557'], ['#182632', '#263a4a'], ['#111c26', '#1c2c39'], ['#0b131b', '#14212c'], ['#05090d', '#0b131a']].map(([a, b], i) => <linearGradient key={a} id={`r${i}`} x2="0" y2="1"><stop stopColor={a} /><stop offset="1" stopColor={b} /></linearGradient>)}
      <filter id="soft"><feGaussianBlur stdDeviation="3" /></filter>
      <filter id="grain"><feTurbulence type="fractalNoise" baseFrequency=".8" numOctaves="2" seed="4" /><feColorMatrix values="0 0 0 0 .5  0 0 0 0 .5  0 0 0 0 .5  0 0 0 .5 0" /></filter>
    </defs>
    <rect width="1600" height="1000" fill="url(#sky)" /><g fill="#dfeaf2">{STARS.map(([x, y, r, o], i) => <circle key={i} cx={x} cy={y} r={r} opacity={o} />)}</g><g className="moon"><rect width="1600" height="1000" fill="url(#sun)" /><circle cx="1250" cy="530" r="42" fill="#dfe8ee" /></g>
    <path fill="url(#r0)" filter="url(#soft)" d="M0 640 130 590 240 612 390 520 500 560 610 500 760 590 900 560 1040 604 1190 548 1330 590 1460 530 1600 580V1000H0Z" />
    <path fill="url(#r1)" filter="url(#soft)" d="M0 660 160 640 300 560 420 616 560 640 700 590 850 660 1010 650 1160 690 1320 610 1450 640 1600 600V1000H0Z" />
    <path fill="url(#r2)" d="M0 700Q120 690 220 640T430 690 640 740 860 700 1080 750 1290 700 1460 680 1600 720V1000H0Z" />
    <path fill="url(#r3)" d="M0 760Q190 720 340 770T660 820 960 780 1240 830 1600 770V1000H0Z" />
    <path fill="url(#r4)" d="M0 880Q260 820 520 870T1020 900 1600 850V1000H0Z" />
    <rect width="1600" height="1000" filter="url(#grain)" opacity=".16" style={{ mixBlendMode: 'overlay' }} />
  </svg>
);
