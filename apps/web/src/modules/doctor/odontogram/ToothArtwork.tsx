import { useId } from 'react';
import type { Catalogs, Finding } from './api';
import './tooth-artwork.css';

export type DentalView = 'CORONAL' | 'OCCLUSAL' | 'VESTIBULAR' | 'LINGUAL';

/** Vector anatomy shared by the chart and selected-tooth inspector. */
export default function ToothArtwork({ type, view, findings = [], catalogs, selectedSurfaces = [], upper = false, muted = false }: {
  type: string; view: DentalView; findings?: Finding[]; catalogs?: Catalogs;
  selectedSurfaces?: number[]; upper?: boolean; muted?: boolean;
}) {
  const id = useId().replace(/:/g, '');
  const occlusal = view === 'OCCLUSAL';
  const molar = type === 'MOLAR', premolar = type === 'PREMOLAR';
  const crown = molar
    ? 'M19 24C17 8 30 7 40 14Q50 19 60 14C72 6 85 11 82 28L78 57Q67 70 52 64Q36 71 23 58Z'
    : premolar ? 'M27 25C25 9 39 8 49 17C60 6 76 13 73 29L68 58Q51 70 32 58Z'
    : type === 'CANINE' ? 'M31 28Q37 17 50 8Q65 18 70 31L66 60Q50 71 34 60Z'
    : 'M29 18Q49 11 71 18L68 59Q51 68 33 59Z';
  const root = molar
    ? 'M25 51C20 72 28 105 36 113Q43 113 47 81Q50 72 54 83Q59 113 66 112C77 98 79 70 75 52Z'
    : premolar ? 'M33 52Q27 81 46 113Q50 118 54 111Q74 80 67 52Z'
    : 'M35 52Q32 82 47 113Q50 119 54 112Q70 79 65 52Z';
  const occlusalPath = molar ? 'M21 34Q18 17 37 18Q50 9 64 19Q84 18 81 38Q92 53 78 67Q79 85 61 82Q47 94 34 81Q15 83 19 65Q7 49 21 34Z'
    : premolar ? 'M31 26Q50 13 69 28Q83 49 69 74Q50 90 31 73Q16 49 31 26Z'
    : 'M22 40Q50 27 78 40L74 62Q50 73 26 62Z';
  const shape = occlusal ? occlusalPath : crown;
  const codes = findings.map(f => catalogs?.findings.find(t => t.id === f.findingTypeId)?.code ?? '');
  const missing = codes.includes('MISSING_TOOTH');
  const implant = codes.some(c => c.startsWith('IMPLANT'));
  const surfaceShape = (code: string) => {
    if (!occlusal) return code === 'OCCLUSAL_INCISAL' ? 'M30 18H71V33H30Z' : code === 'MESIAL' ? 'M21 25H38V63H21Z' : code === 'DISTAL' ? 'M64 25H83V63H64Z' : 'M36 32H65V58H36Z';
    return code === 'MESIAL' ? 'M12 26H37V77H12Z' : code === 'DISTAL' ? 'M64 26H89V77H64Z' : code === 'VESTIBULAR' ? 'M24 12H78V35H24Z' : code === 'LINGUAL_PALATAL' ? 'M24 66H78V91H24Z' : 'M34 33L49 28L65 35L71 51L62 68L46 72L32 61L29 46Z';
  };
  return <svg className={`odo-anatomy${muted ? ' odo-anatomy--muted' : ''}`} viewBox="0 0 100 120" aria-hidden="true">
    <defs>
      <linearGradient id={`${id}-ivory`} x1="0" y1="0" x2="1" y2=".25"><stop stopColor="#b5a58e"/><stop offset=".18" stopColor="#fff8e8"/><stop offset=".43" stopColor="#fffefa"/><stop offset=".72" stopColor="#e6d7bd"/><stop offset="1" stopColor="#b9aa94"/></linearGradient>
      <linearGradient id={`${id}-root`} x1="0" y1="0" x2="1" y2="0"><stop stopColor="#b39972"/><stop offset=".45" stopColor="#f5e2be"/><stop offset="1" stopColor="#c3a57b"/></linearGradient>
      <radialGradient id={`${id}-enamel`}><stop stopColor="#fffefa"/><stop offset=".65" stopColor="#f7f0e2"/><stop offset="1" stopColor="#d3c4ae"/></radialGradient>
      <pattern id={`${id}-hatch`} width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(35)"><path d="M0 0V7" stroke="#e93d55" strokeWidth="3"/></pattern>
      <clipPath id={`${id}-clip`}><path d={shape}/></clipPath>
    </defs>
    <g transform={!occlusal && upper ? 'translate(0 120) scale(1 -1)' : undefined} opacity={missing ? .36 : 1}>
      {!occlusal && !implant && <path d={root} fill={`url(#${id}-root)`} stroke="#ad997b" strokeWidth="1.2"/>}
      {!occlusal && implant && <g stroke="#7c8993" fill="#d5dde0" strokeWidth="2"><path d="M32 58H69L62 108L50 116L38 108Z"/>{[65,73,81,89,97,105].map(y => <path key={y} d={`M34 ${y}h32`}/>)}</g>}
      <path d={shape} fill={`url(#${id}-${occlusal ? 'enamel' : 'ivory'})`} stroke="#b7aa97" strokeWidth="1.4"/>
      {occlusal ? <g fill="none" stroke="#d2c2aa" strokeWidth="1.8" strokeLinecap="round"><path d={molar ? 'M29 29Q44 36 47 49Q36 61 29 70M70 29Q58 37 53 49Q63 62 71 72M47 49L53 49' : 'M36 34Q51 44 63 34M50 42V64'}/><path d="M39 48Q50 41 61 51Q56 61 43 59Z" stroke="#e2d6c3"/></g> : <g fill="none" stroke="#d3c4ae" strokeWidth="1.4"><path d={molar || premolar ? 'M29 28Q39 36 49 25Q61 37 73 27' : 'M38 24Q50 19 62 24'}/>{view === 'LINGUAL' && <path d="M39 48Q50 37 61 48Q51 58 39 48Z"/>}<path d="M43 68Q45 88 49 101" strokeOpacity=".5"/></g>}
      <g clipPath={`url(#${id}-clip)`}>
        {findings.map((f, i) => {
          const code = codes[i];
          if (code === 'MISSING_TOOTH' || code === 'HEALTHY' || code.startsWith('IMPLANT')) return null;
          const planned = f.treatmentStage === 'PLANNED';
          const treatment = catalogs?.findings.find(t => t.id === f.findingTypeId)?.category === 'RESTORATION' || code.startsWith('ENDODONTIC');
          const color = planned ? '#a247d4' : treatment ? '#168cec' : '#e64252';
          const whole = code.startsWith('CROWN') || !f.surfaceIds.length;
          if (code === 'FRACTURE') return <path key={f.id ?? i} d="M57 16L44 33L58 43L42 65" fill="none" stroke={color} strokeWidth="4" strokeLinejoin="round"/>;
          if (code.startsWith('SEALANT')) return <path key={f.id ?? i} d={occlusal ? 'M34 33L49 48L65 35M49 48L39 68M49 48L65 67' : 'M32 23Q49 37 69 23'} fill="none" stroke={color} strokeWidth="4" strokeLinecap="round"/>;
          if (code.startsWith('ENDODONTIC')) return null;
          return <g key={f.id ?? i} fill={code === 'CARIES' ? `url(#${id}-hatch)` : color} fillOpacity={code === 'CARIES' ? 1 : .74} stroke={color} strokeWidth="2" strokeDasharray={planned ? '4 3' : undefined}>
            {whole ? <path d={code.startsWith('CROWN') ? shape : occlusal ? surfaceShape('OCCLUSAL_INCISAL') : 'M39 28L55 22L64 39L54 51L38 43Z'}/> : f.surfaceIds.map(surface => <path key={surface} d={surfaceShape(catalogs?.surfaces.find(s => s.id === surface)?.code ?? '')}/>)}
          </g>;
        })}
        {selectedSurfaces.map(surface => <path key={surface} d={surfaceShape(catalogs?.surfaces.find(s => s.id === surface)?.code ?? '')} fill="#00a89e" fillOpacity=".2" stroke="#008d86" strokeWidth="2"/>)}
      </g>
      {findings.map((f,i) => codes[i].startsWith('ENDODONTIC') && <path key={`endo-${f.id??i}`} d={occlusal?'M38 38L61 63M61 38L38 63':molar?'M36 100Q31 66 43 48L50 37L58 48Q70 69 64 100':'M50 105V38'} fill="none" stroke={f.treatmentStage==='PLANNED'?'#a247d4':'#168cec'} strokeWidth="3" strokeDasharray={f.treatmentStage==='PLANNED'?'4 3':undefined} strokeLinecap="round"/>)}
    </g>
    {missing && <path d="M27 29L73 76M73 29L27 76" stroke="#188fe5" strokeWidth="7" strokeLinecap="round"/>}
    {codes.includes('EXTRACTION_INDICATED') && <path d="M71 31L86 15M73 15H86V28" fill="none" stroke="#e64252" strokeWidth="4" strokeLinecap="round"/>}
  </svg>;
}
