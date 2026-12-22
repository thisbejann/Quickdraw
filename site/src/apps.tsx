import type { ReactNode } from 'react';

/** Eight made-up Apps, one per Slot, clockwise from the top. Icons are drawn on a 48 x 48 grid. */
export const APPS: { name: string; windows: number; icon: ReactNode }[] = [
  { name: 'Browser', windows: 3, icon: <><circle cx="24" cy="24" r="21" fill="#4d94c4" /><path d="M10 9c6 1 9 5 7 9s-7 3-8 8 5 5 5 9-1 5-2 6A21 21 0 0 1 10 9Z M28 4c-2 5 1 8 5 8s3 6 0 8-7 2-7 7 5 6 9 5 5 3 5 5a21 21 0 0 0-12-33Z" fill="#cfe6c8" /></> },
  { name: 'Editor', windows: 2, icon: <><rect x="4" y="6" width="40" height="36" rx="7" fill="#20639b" /><path d="m17 16-8 8 8 8M31 16l8 8-8 8M27 13l-6 22" fill="none" stroke="#e6f1fa" strokeWidth="3.600" strokeLinecap="round" strokeLinejoin="round" /></> },
  { name: 'Terminal', windows: 1, icon: <><rect x="3" y="7" width="42" height="34" rx="5" fill="#26282b" /><path d="M3 15V12a5 5 0 0 1 5-5h32a5 5 0 0 1 5 5v3Z" fill="#85898d" /><path d="m11 21 7 6-7 6M22 34h12" fill="none" stroke="#f3f4f4" strokeWidth="3.400" strokeLinecap="round" strokeLinejoin="round" /></> },
  { name: 'Chat', windows: 1, icon: <><path d="M24 5C12 5 3 12.500 3 22c0 5.500 3 10 7.500 13L9 44l10-5.600c1.600.3 3.300.6 5 .6 12 0 21-7.500 21-17S36 5 24 5Z" fill="#3f9d78" /><g fill="#f0faf5"><circle cx="14.500" cy="22" r="3" /><circle cx="24" cy="22" r="3" /><circle cx="33.500" cy="22" r="3" /></g></> },
  { name: 'Files', windows: 2, icon: <><path d="M4 11a4 4 0 0 1 4-4h11l5 6h16a4 4 0 0 1 4 4v20H4Z" fill="#c98e1f" /><path d="M4 19h40v18a4 4 0 0 1-4 4H8a4 4 0 0 1-4-4Z" fill="#f2c14e" /></> },
  { name: 'Photos', windows: 1, icon: <><rect x="4" y="7" width="40" height="34" rx="5" fill="#f1ece4" /><path d="M8 11h32v26H8Z" fill="#e28d6b" /><circle cx="31" cy="19" r="4" fill="#fbe3a8" /><path d="m8 32 9-11 8 9 5-5 10 10v2H8Z" fill="#6b3f52" /></> },
  { name: 'Notes', windows: 1, icon: <><rect x="8" y="6" width="32" height="38" rx="4" fill="#5dbcd2" /><path d="M8 38h32v2a4 4 0 0 1-4 4H12a4 4 0 0 1-4-4Z" fill="#f4f1ea" /><path d="M14 18h20M14 25h20M14 32h13" stroke="#17586a" strokeWidth="2.600" strokeLinecap="round" /><path d="M15 3v7M24 3v7M33 3v7" stroke="#2b7c90" strokeWidth="3.400" strokeLinecap="round" /></> },
  { name: 'Calculator', windows: 1, icon: <><rect x="8" y="3" width="32" height="42" rx="4" fill="#747b82" /><rect x="12" y="8" width="24" height="9" rx="1.500" fill="#a5dff2" /><g fill="#e6e8ea"><path d="M12 21h6v5h-6zM21 21h6v5h-6zM12 29h6v5h-6zM21 29h6v5h-6zM12 37h6v4h-6zM21 37h6v4h-6z" /></g><path d="M30 21h6v5h-6zM30 29h6v12h-6z" fill="#2f6da3" /></> },
];
