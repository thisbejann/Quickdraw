import type { ReactNode } from 'react';

const NAMES = { move: 'Move the mouse', left: 'Left click', right: 'Right click', wheel: 'Mouse wheel' };

export const Mouse = ({ part }: { part: keyof typeof NAMES }) => (
  <svg viewBox="0 0 40 56" className={`mouse mouse-${part}`} role="img" aria-label={NAMES[part]}>
    <rect x="2" y="2" width="36" height="52" rx="18" className="mouse-body" />
    {part === 'left' && <path d="M19 2.500A17 17 0 0 0 3 19v5h16Z" className="mouse-part" />}
    {part === 'right' && <path d="M21 2.500A17 17 0 0 1 37 19v5H21Z" className="mouse-part" />}
    <rect x="17" y="10" width="6" height="12" rx="3" className={part === 'wheel' ? 'mouse-part' : 'mouse-line'} />
  </svg>
);
export const Key = ({ children, down }: { children: ReactNode; down?: boolean }) => <kbd className={down ? 'is-down' : ''}>{children}</kbd>;

const KEYS: [ReactNode, string][] = [
  [<><Key>Alt</Key><Key>Tab</Key></>, 'Hold to open the Wheel. Tap to go back to the last app.'],
  [<Mouse part="move" />, 'Aim at an app.'],
  [<><Key>Tab</Key><Key>Shift</Key></>, 'Tab selects the next app. With Shift, the previous one.'],
  [<><Mouse part="wheel" /><Key>↑</Key><Key>↓</Key></>, 'Move between the app’s windows.'],
  [<><Key>Q</Key><Key>E</Key></>, 'Change page. The left and right arrows do the same.'],
  [<Mouse part="right" />, 'Pin the app. On the Pinned page, unpin it.'],
  [<Mouse part="left" />, 'Switch, the same as letting go of Alt.'],
  [<Key>Esc</Key>, 'Close the Wheel and stay where you are.'],
];

export const KeyList = () => (
  <dl>{KEYS.map(([caps, what]) => <div key={what}><dt>{caps}</dt><dd>{what}</dd></div>)}</dl>
);
