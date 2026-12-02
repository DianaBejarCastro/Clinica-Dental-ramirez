export type IllustrationKind = 'meso' | 'brachy' | 'dolicho' | 'face' | 'thirds' | 'symmetric' | 'profile' | 'concave' | 'convex' | 'anterior' | 'posterior' | 'lips' | 'nose' | 'mouth' | 'jaw';

export default function FacialIllustration({ kind, variant = 0 }: { kind: IllustrationKind; variant?: number }) {
  const profile = ['profile', 'concave', 'convex', 'anterior', 'posterior'].includes(kind);
  const cx = kind === 'anterior' ? 9 : kind === 'posterior' ? -7 : 0;
  return <svg className={`ortho-illustration ortho-illustration--${kind}`} viewBox="0 0 90 95" fill="none" aria-hidden="true">
    {kind === 'lips' ? <><path d={`M8 46Q27 ${variant === 1 ? 29 : 38} 44 41Q62 35 82 46Q62 58 44 57Q25 60 8 46Z`} fill="#f1a2a2" stroke="#ce7778" /><path d="M8 46Q45 50 82 46" stroke="#bb696c" strokeWidth="1.5" />{[1, 7].includes(variant) && <path d="M20 47h48l-10 9H30Z" fill="#fff4ef" />}{variant === 7 && <path d="M27 49q20-9 34 3q-18 17-34-3Z" fill="#e68a8a" />}</> :
      kind === 'nose' ? <><path d={`M38 12q${variant === 0 ? 4 : 0} 21-${variant === 2 ? 11 : 5} 43q-10 15 9 17l9-2q17 0 6-15l-4-43`} fill="#fce8db" stroke="#a38579" /><path d="M36 62q7-6 14 0" stroke="#8f7166" />{variant === 3 && <><path d="M25 38h34M24 47h35" stroke="#67bcae" strokeWidth="3" /><path d="m29 31 24 26" stroke="#67bcae" strokeWidth="3" /></>}</> :
      kind === 'mouth' ? <><ellipse cx="45" cy="48" rx="37" ry="33" fill="#ffe6df" stroke="#eaa196" /><path d="M15 46q29-28 60 0q-27 40-60 0Z" fill="#a83943" /><path d="M20 43q25-15 50 0v8H20Z" fill="#fffaf4" /><path d="M28 65q18-15 35-2" stroke="#e98287" strokeWidth="8" /><path d="M13 46q32-22 64 0M17 52q28 36 57 0" stroke="#de9394" strokeWidth="4" /></> :
      profile ? <g transform={`translate(${cx} 0)`}><path d={`M24 88V70C8 59 16 21 29 12C45 1 68 9 66 31L${kind === 'concave' ? 66 : 76} 43l-10 5l${kind === 'convex' ? 8 : -1} 9l-7 4q7 12-10 14v13`} fill="#fce7d8" stroke="#aa8b7a" strokeWidth="1.4" /><path d="M51 31h7m-2 23h10m-9 3h9" stroke="#876e64" /><path d="M44 9q-22 5-25 28" stroke="#826957" strokeWidth="5" /><path d="M65 13v68" stroke="#7b9799" strokeDasharray="3 3" /></g> :
      <><ellipse cx="45" cy="47" rx={kind === 'brachy' ? 36 : kind === 'dolicho' ? 23 : 29} ry={kind === 'brachy' ? 34 : 39} fill="#fce8d8" stroke="#a78b79" strokeWidth="1.4" />
        <path d="M19 30q6-24 28-23q24 3 27 28q-22-3-42-16Z" fill="#a78769" opacity={['meso', 'brachy', 'dolicho'].includes(kind) ? 0 : 1} />
        {!['meso', 'brachy', 'dolicho'].includes(kind) && <><path d="M29 41h10m13 0h10M45 43l-3 15h7M36 68q9 4 18 0" stroke="#8b7167" strokeWidth="1.5" /><circle cx="34" cy="43" r="1.7" fill="#725e57" /><circle cx="57" cy="43" r="1.7" fill="#725e57" /></>}
        {['meso', 'brachy', 'dolicho'].includes(kind) && <><path d="M7 47h76M45 8v78" stroke="#5a8c9e" strokeDasharray="3 3" /><path d="m9 44-3 3 3 3m72-6 3 3-3 3" stroke="#5a8c9e" /></>}
        {['thirds', 'face', 'symmetric', 'jaw'].includes(kind) && <><path d="M45 9v78" stroke="#567f83" strokeDasharray="3 3" />{kind === 'thirds' && <path d="M12 31h66M12 54h66M17 77h56" stroke="#708d92" strokeDasharray="3 2" />}{kind === 'jaw' && <path d="M26 75q18 18 42-1m-8 6 9-6-11-2" stroke="#009e8b" strokeWidth="2" />}</>}
      </>}
  </svg>;
}
