import type { Arch } from './types';
export default function ArchDiagram({ arch, discrepancy }: { arch: Arch; discrepancy: number | null }) {
  return <div className="dental-arch-diagram"><svg viewBox="0 0 180 140" role="img" aria-label={`Representación del arco ${arch === 'UPPER' ? 'superior' : 'inferior'}`}>
    <path d="M20 112C12 22 168 22 160 112" stroke="#9dcbc2" strokeWidth="2" fill="none" />
    {Array.from({ length: 12 }, (_, index) => {
      const angle = Math.PI - index * Math.PI / 11;
      const x = 90 + 68 * Math.cos(angle), y = 112 - 75 * Math.sin(angle);
      return <rect key={index} x={x - 9} y={y - 11} width="18" height="22" rx="7" fill="#fff" stroke={discrepancy === null ? '#8ba1a4' : discrepancy < 0 ? '#c4868b' : '#70b8a5'} transform={`rotate(${90 - angle * 180 / Math.PI} ${x} ${y})`} />;
    })}
  </svg><span>Arco {arch === 'UPPER' ? 'superior' : 'inferior'}</span></div>;
}
