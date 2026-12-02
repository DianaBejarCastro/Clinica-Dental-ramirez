import type { Catalogs, Dentition, Finding, FindingType, Tooth } from './api';
import ToothArtwork, { type DentalView } from './ToothArtwork';

export function universalNumber(tooth: Tooth): string {
  const quadrant = Math.floor(tooth.fdiCode / 10), position = tooth.fdiCode % 10;
  if (tooth.dentitionClass === 'PRIMARY') {
    const index = quadrant === 5 ? 5 - position : quadrant === 6 ? 4 + position : quadrant === 7 ? 15 - position : 14 + position;
    return String.fromCharCode(65 + index);
  }
  return String(quadrant === 1 ? 9 - position : quadrant === 2 ? 8 + position : quadrant === 3 ? 25 - position : 24 + position);
}
// Presentation only: catalog metadata remains the authority for the scope of every finding.
export function findingMark(type:FindingType|undefined) {
  const code=type?.code??'';
  if(code==='CARIES')return {symbol:'●',tone:'caries'};
  if(code==='MISSING_TOOTH')return {symbol:'×',tone:'missing'};
  if(code==='EXTRACTION_INDICATED')return {symbol:'↗',tone:'caries'};
  if(code==='HEALTHY')return {symbol:'✓',tone:'healthy'};
  if(code.startsWith('ENDODONTIC'))return {symbol:'Ψ',tone:'treatment'};
  if(code.startsWith('CROWN'))return {symbol:'⊓',tone:'treatment'};
  if(code.startsWith('IMPLANT'))return {symbol:'⊥',tone:'treatment'};
  return {symbol:'◆',tone:'treatment'};
}
export function ToothIllustration({type}:{type:string}) {
  const silhouettes:Record<string,string>={INCISOR:'M17 13 Q30 8 43 13 L41 44 Q37 65 30 75 Q23 65 19 44 Z',CANINE:'M16 25 Q20 16 30 7 Q40 16 44 25 L41 47 Q35 67 30 77 Q25 67 19 47 Z',PREMOLAR:'M12 20 Q16 7 27 15 Q31 20 35 13 Q45 7 48 21 L43 47 Q36 69 30 76 Q24 69 17 47 Z',MOLAR:'M8 22 Q8 6 22 14 Q30 20 38 14 Q52 6 52 22 L47 45 Q49 69 41 76 Q35 70 31 54 Q26 70 19 76 Q11 69 13 45 Z'};
  const detail:Record<string,string>={INCISOR:'M21 17 Q30 14 39 17',CANINE:'M21 27 L30 16 L39 27',PREMOLAR:'M18 22 Q25 27 30 20 Q35 27 42 22',MOLAR:'M16 25 Q24 30 30 21 Q36 30 44 25'};
  return <svg className="odo-tooth-svg" viewBox="0 0 60 85" aria-hidden="true"><path d={silhouettes[type]??silhouettes.INCISOR} fill="white" stroke="#939aa6" strokeWidth="3" strokeLinejoin="round"/><path d={detail[type]??detail.INCISOR} fill="none" stroke="#b6bdc7" strokeWidth="1.3"/></svg>;
}
function surfacePosition(code:string,tooth:Tooth) {
  const upper=[1,2,5,6].includes(tooth.quadrant),right=[1,4,5,8].includes(tooth.quadrant);
  if(code==='OCCLUSAL_INCISAL')return 'center';
  if(code==='VESTIBULAR')return upper?'top':'bottom';
  if(code==='LINGUAL_PALATAL')return upper?'bottom':'top';
  if(code==='MESIAL')return right?'right':'left';
  return right?'left':'right';
}
function ToothClinicalGraphic({ types }: { types: (FindingType | undefined)[] }) {
  const codes = types.map(type => type?.code ?? '');
  const missing = codes.includes('MISSING_TOOTH');
  const implant = codes.some(code => code.startsWith('IMPLANT'));
  const crown = codes.some(code => code.startsWith('CROWN'));
  const caries = codes.includes('CARIES');
  const filling = codes.some(code => code.startsWith('AMALGAM'));
  if (!missing && !implant && !crown && !caries && !filling) return null;
  return <svg className="odo-clinical-graphic" viewBox="0 0 60 85" aria-hidden="true" fill="none" strokeWidth="3.5" strokeLinecap="round" strokeLinejoin="round">
    {missing ? <path d="m16 23 28 31M44 23 16 54" stroke="#168ff0" /> : implant ? <g stroke="#778390"><path d="M19 15h22v9H19zM23 26l3 43h8l3-43M22 33h16M23 41h14M24 49h12M25 57h10M26 65h8" /></g> : <>
      {crown && <path d="M12 39V19l12 9 6-12 7 12 11-9v20Z" stroke="#a354d7" fill="#f2e4ff" />}
      {caries && <g stroke="#ec5873"><path d="m19 23 11-8m-13 17 21-15m-20 24 24-18m-22 27 22-17m-18 26 16-13" /><path d="M17 22q13-12 26 0l-3 31q-10 8-19 0Z" strokeWidth="2" /></g>}
      {filling && <path d="M18 23q12-8 24 0v13q-12 8-24 0Z" fill="#28a5f5" fillOpacity=".8" stroke="#0788e5" />}
    </>}
  </svg>;
}
export function OdontogramChart({catalogs,mode,findings,selected,surfaces,editable,onTooth,onSurface,professional=false,view='CORONAL',numbering='FDI',selectedTeeth=[],showOcclusal=true,zoom=100}:{catalogs:Catalogs;mode:Dentition;findings:Finding[];selected:number|null;surfaces:number[];editable:boolean;onTooth:(id:number)=>void;onSurface:(tooth:number,surface:number)=>void;professional?:boolean;view?:DentalView;numbering?:'FDI'|'UNIVERSAL';selectedTeeth?:number[];showOcclusal?:boolean;zoom?:number}) {
  const rows: {dentition:Tooth['dentitionClass'];upper:boolean}[]=mode==='MIXED'?[{dentition:'PERMANENT',upper:true},{dentition:'PRIMARY',upper:true},{dentition:'PRIMARY',upper:false},{dentition:'PERMANENT',upper:false}]:[{dentition:mode,upper:true},{dentition:mode,upper:false}];
  return (
    <div className={`odo-chart-scroll${professional?' odo-professional-chart':''}`} role="region" aria-label="Arcadas dentales, desplazamiento horizontal" tabIndex={0}>
      <div className="odo-arches" style={professional?{zoom:Math.max(50,Math.min(150,zoom))/100}:undefined}>
        {rows.map(row=><section className={`odo-arch odo-arch--${row.upper?'upper':'lower'}`} key={row.dentition+row.upper} aria-label={`${row.dentition==='PRIMARY'?'Temporal':'Permanente'} ${row.upper?'superior':'inferior'}`}>
          <h3>{row.upper?'Arcada superior':'Arcada inferior'} · {row.dentition==='PRIMARY'?'Temporal':'Permanente'}</h3>
          <div className="odo-teeth">
            {catalogs.teeth.filter(t=>t.dentitionClass===row.dentition&&[1,2,5,6].includes(t.quadrant)===row.upper&&(t.isActive||findings.some(f=>f.dentalToothId===t.id))).sort((a,b)=>a.displayOrder-b.displayOrder).map(tooth=>{
              const entries=findings.filter(f=>f.dentalToothId===tooth.id);
              return <div key={tooth.id} className={`odo-tooth ${selected===tooth.id||selectedTeeth.includes(tooth.id)?'selected':''} ${[21,31,61,71].includes(tooth.fdiCode)?'midline-start':''}`} data-fdi={tooth.fdiCode}>
                <button type="button" className="odo-tooth-pick" aria-label={`${tooth.dentitionClass==='PRIMARY'?'Diente temporal':'Diente'} ${tooth.fdiCode}`} aria-pressed={selected===tooth.id||selectedTeeth.includes(tooth.id)} onClick={()=>onTooth(tooth.id)}><span className="odo-tooth-visual">{professional?<ToothArtwork type={tooth.toothType} view={view} findings={entries} catalogs={catalogs} upper={row.upper}/>:<><ToothIllustration type={tooth.toothType}/><ToothClinicalGraphic types={entries.map(finding=>catalogs.findings.find(type=>type.id===finding.findingTypeId))}/></>}</span>{professional&&showOcclusal&&view!=='OCCLUSAL'&&<span className="odo-occlusal"><ToothArtwork type={tooth.toothType} view="OCCLUSAL" findings={entries} catalogs={catalogs}/></span>}<strong>{numbering==='UNIVERSAL'?universalNumber(tooth):tooth.fdiCode}</strong></button>
                {selected===tooth.id&&!professional&&<div className="odo-surface-diagram" role="group" aria-label={`Superficies del diente ${tooth.fdiCode}`}>
                  {catalogs.surfaces.map(surface=>{
                    const marked=entries.filter(f=>f.surfaceIds.includes(surface.id));
                    return <button key={surface.id} type="button" className={`odo-surface ${surfacePosition(surface.code,tooth)} ${marked.length?'marked '+findingMark(catalogs.findings.find(x=>x.id===marked[0].findingTypeId)).tone:''}`} disabled={!editable||!surface.isActive} aria-label={`${tooth.fdiCode}: ${surface.name}`} aria-pressed={surfaces.includes(surface.id)} title={marked.map(f=>catalogs.findings.find(x=>x.id===f.findingTypeId)?.name).join(', ')||surface.name} onClick={()=>onSurface(tooth.id,surface.id)}>{marked.length?'•':''}</button>;
                  })}
                </div>}
                <div className="odo-markers">{entries.map((finding,index)=>{const type=catalogs.findings.find(x=>x.id===finding.findingTypeId),mark=findingMark(type);return <span key={index} className={`odo-mark ${mark.tone}`} title={type?.name} aria-label={type?.name}>{mark.symbol}</span>;})}</div>
              </div>;
            })}
          </div>
        </section>)}
      </div>
    </div>
  );
}
export function OdontogramLegend(){return <div className="odo-legend" aria-label="Leyenda clínica"><strong>Leyenda clínica</strong><span className="healthy">✓ <b>Sano</b></span><span className="caries">▨ <b>Caries</b></span><span className="odo-filling">▣ <b>Obturación</b></span><span className="odo-crown">⌒ <b>Corona</b></span><span className="treatment">♙ <b>Implante</b></span><span className="missing">× <b>Ausente</b></span><span className="odo-other">◆ <b>Otro</b></span></div>;}
