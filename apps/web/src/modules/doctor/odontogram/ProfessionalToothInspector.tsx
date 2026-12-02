import { useEffect, useRef, useState } from 'react';
import { api } from '../../../services/api';
import type { RadiographPage, RadiographStudy } from '../clinical/radiographs/RadiographsPanel';
import type { Catalogs, Finding, Tooth } from './api';
import ToothArtwork from './ToothArtwork';
import { toothClinicalApi, type ToothHistoryPage } from './toothClinicalApi';

const date=(value:string)=>new Date(value).toLocaleString('es-BO',{timeZone:'America/La_Paz',dateStyle:'short',timeStyle:'short'});
export default function ProfessionalToothInspector({patientId,tooth,catalogs,findings,surfaces,onSurface,editable,refresh,children}:{
  patientId:string; tooth:Tooth|null; catalogs:Catalogs; findings:Finding[]; surfaces:number[]; onSurface:(id:number)=>void;
  editable:boolean; refresh:number; children:React.ReactNode;
}) {
  const [tab,setTab]=useState<'state'|'treatment'|'images'>('state');
  const [history,setHistory]=useState<ToothHistoryPage|null>(null),[error,setError]=useState('');
  const [from,setFrom]=useState(''),[to,setTo]=useState(''),[filter,setFilter]=useState({from:'',to:'',page:1});
  const [studies,setStudies]=useState<RadiographStudy[]>([]),[image,setImage]=useState(''),[imagesBusy,setImagesBusy]=useState(false);
  const imageRequest=useRef<AbortController|null>(null);
  useEffect(()=>()=>imageRequest.current?.abort(),[patientId,tooth?.id]);
  useEffect(()=>{setTab('state');setHistory(null);setError('');setFrom('');setTo('');setFilter({from:'',to:'',page:1});setStudies([]);setImage('');},[patientId,tooth?.id]);
  useEffect(()=>{
    if(!tooth)return;const controller=new AbortController();setError('');
    void toothClinicalApi.history(patientId,tooth.id,filter.from,filter.to,filter.page,controller.signal).then(value=>{if(!controller.signal.aborted)setHistory(value);}).catch(()=>{if(!controller.signal.aborted)setError('No se pudo cargar el historial de la pieza.');});
    return()=>controller.abort();
  },[patientId,tooth?.id,filter,refresh]);
  useEffect(()=>{
    if(tab!=='images'||!tooth)return;const controller=new AbortController();setImagesBusy(true);setError('');
    void (async()=>{let page=1;let result:RadiographPage;const items:RadiographStudy[]=[];do{result=await api<RadiographPage>(`/api/doctor/patients/${encodeURIComponent(patientId)}/radiographs?page=${page}&pageSize=20`,'GET',undefined,'json',controller.signal);items.push(...result.items.filter(study=>study.dentalToothId===tooth.id));page++;}while((page-1)*result.pageSize<result.total);if(!controller.signal.aborted)setStudies(items);})().catch(()=>{if(!controller.signal.aborted)setError('No se pudieron consultar las imágenes privadas de la pieza.');}).finally(()=>{if(!controller.signal.aborted)setImagesBusy(false);});
    return()=>controller.abort();
  },[tab,patientId,tooth?.id]);
  useEffect(()=>()=>{if(image)URL.revokeObjectURL(image);},[image]);
  if(!tooth)return <section className="pro-inspector"><h2>Pieza seleccionada</h2><p>Selecciona una pieza para consultar su estado, registrar hallazgos y revisar su historia clínica.</p></section>;
  const name=(f:Finding)=>catalogs.findings.find(t=>t.id===f.findingTypeId)?.name??'Hallazgo registrado';
  const zones=(f:Finding)=>f.surfaceIds.map(id=>catalogs.surfaces.find(s=>s.id===id)?.name??'Superficie').join(', ')||'Pieza completa';
  const metadata=(f:Finding)=>[f.material,f.treatmentStage==='PLANNED'?'Planificado':f.treatmentStage==='EXISTING'?'Existente':null,f.clinicalStatus?({SATISFACTORY:'Satisfactorio',DEFECTIVE:'Defectuoso',IN_PROGRESS:'En curso'})[f.clinicalStatus]:null].filter(Boolean).join(' · ');
  return <section className="pro-inspector" aria-label={`Inspector de la pieza ${tooth.fdiCode}`}>
    <h2><svg className="pro-tool-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M7 3c-3 0-4 3-4 6 0 4 2 6 3 10 1 3 3 3 4 0l2-5 2 5c1 3 3 3 4 0 1-4 3-6 3-10 0-3-1-6-4-6-2 0-3 2-5 2S9 3 7 3Z"/></svg> Pieza seleccionada: {tooth.fdiCode}</h2>
    <div className="pro-tooth-detail"><div className="pro-tooth-preview"><ToothArtwork type={tooth.toothType} view="OCCLUSAL" findings={findings} catalogs={catalogs}/></div><fieldset className="pro-surface-picker"><legend>Superficies</legend>{catalogs.surfaces.filter(s=>s.isActive).map(surface=><button key={surface.id} type="button" title={surface.name} aria-label={`Superficie ${surface.name}`} aria-pressed={surfaces.includes(surface.id)} disabled={!editable} onClick={()=>onSurface(surface.id)}>{({VESTIBULAR:'V',OCCLUSAL_INCISAL:'O',LINGUAL_PALATAL:'P',MESIAL:'M',DISTAL:'D'} as Record<string,string>)[surface.code]??surface.code.slice(0,1)}</button>)}</fieldset></div>
    <div className="pro-tabs" role="group" aria-label="Información de la pieza">{([['state','Estado actual'],['treatment','Tratamiento'],['images','Imágenes']] as const).map(([key,label])=><button type="button" key={key} aria-pressed={tab===key} onClick={()=>setTab(key)}>{label}</button>)}</div>
    {error&&<p role="alert">{error}</p>}
    {tab==='state'&&<><ul className="pro-current-findings">{findings.map((f,index)=><li key={index}><strong>{name(f)}</strong><span>{zones(f)}</span>{f.material&&<span>Material: {f.material}</span>}{f.clinicalStatus&&<span>Estado: {({SATISFACTORY:'Satisfactorio',DEFECTIVE:'Defectuoso',IN_PROGRESS:'En curso'})[f.clinicalStatus]}</span>}{f.observation&&<p>{f.observation}</p>}</li>)}</ul>{!findings.length&&<p>Sin hallazgos registrados.</p>}{children}</>}
    {tab==='treatment'&&<><p>El tratamiento existente y el planificado se registran como parte del hallazgo clínico.</p>{findings.filter(f=>f.treatmentStage).map((f,index)=><article className="pro-history-entry" key={index}><strong>{name(f)}</strong><p>{f.treatmentStage==='PLANNED'?'Tratamiento planificado':'Tratamiento existente'} · {zones(f)}</p>{f.material&&<p>{f.material}</p>}{f.observation&&<p>{f.observation}</p>}</article>)}{!findings.some(f=>f.treatmentStage)&&<p>No hay tratamientos registrados en esta pieza.</p>}</>}
    {tab==='images'&&<>{imagesBusy&&<p role="status">Consultando imágenes…</p>}{!imagesBusy&&!studies.length&&<p>No hay imágenes vinculadas a esta pieza. Puedes registrarlas en Radiografías.</p>}{studies.map(study=><article key={study.id}><strong>{study.studyType} · {study.acquiredOn}</strong>{study.files.map(file=><button key={file.id} type="button" onClick={()=>{setError('');imageRequest.current?.abort();const request=new AbortController();imageRequest.current=request;void api<Blob>(`/api/doctor/patients/${encodeURIComponent(patientId)}/radiographs/${study.id}/files/${file.id}/content?download=false`,'GET',undefined,'blob',request.signal).then(blob=>{if(request.signal.aborted)return;if(!['image/png','image/jpeg'].includes(blob.type))throw new Error();setImage(URL.createObjectURL(blob));}).catch(()=>{if(!request.signal.aborted)setError('No se pudo abrir la imagen.');});}}>Ver {file.fileName}</button>)}</article>)}{image&&<img className="pro-radiograph" src={image} alt={`Radiografía de la pieza ${tooth.fdiCode}`}/>}</>}
    <h3>Historial de la pieza {tooth.fdiCode}</h3>
    <form className="pro-date-filter" onSubmit={event=>{event.preventDefault();if(from&&to&&from>to){setError('La fecha inicial no puede ser posterior a la fecha final.');return;}setFilter({from,to,page:1});}}><label>Desde<input type="date" value={from} onChange={e=>setFrom(e.target.value)}/></label><label>Hasta<input type="date" value={to} onChange={e=>setTo(e.target.value)}/></label><button type="submit">Filtrar por fecha</button>{(filter.from||filter.to)&&<button type="button" onClick={()=>{setFrom('');setTo('');setFilter({from:'',to:'',page:1});}}>Limpiar fechas</button>}</form>
    <ol className="pro-history">{history?.items.map(entry=><li key={entry.id}><div className="pro-history-art"><ToothArtwork type={tooth.toothType} view="OCCLUSAL" findings={entry.findings} catalogs={catalogs}/></div><article><time dateTime={entry.recordedAt}>{date(entry.recordedAt)}</time><strong>{entry.action==='REMOVED'?'Retiro de hallazgos':entry.action==='NO_CHANGE'?'Control sin cambios':entry.source==='LEGACY_EXAM'?'Registro histórico':'Actualización clínica'}</strong><p>{entry.source==='LEGACY_EXAM'?'Profesional del examen':'Odontólogo responsable'}: {entry.doctorName}</p>{entry.source==='LEGACY_EXAM'&&<p>La autoría corresponde al examen histórico; no a cada modificación.</p>}{entry.findings.map((f,index)=><p key={index}><b>{name(f)}</b> · {zones(f)}{metadata(f)?` · ${metadata(f)}`:''}{f.observation?` · ${f.observation}`:''}</p>)}{!entry.findings.length&&<p>Sin hallazgos en el estado registrado.</p>}{!!entry.beforeFindings.length&&<details><summary>Estado anterior</summary>{entry.beforeFindings.map((f,index)=><p key={index}>{name(f)} · {zones(f)}{metadata(f)?` · ${metadata(f)}`:''}{f.observation?` · ${f.observation}`:''}</p>)}</details>}</article></li>)}</ol>
    {history&&!history.items.length&&<p>No hay cambios registrados en las fechas seleccionadas.</p>}
    {history&&history.total>history.pageSize&&<nav className="pro-paging" aria-label="Paginación del historial"><button disabled={filter.page===1} onClick={()=>setFilter({...filter,page:filter.page-1})}>Anterior</button><span>Página {filter.page}</span><button disabled={filter.page*history.pageSize>=history.total} onClick={()=>setFilter({...filter,page:filter.page+1})}>Siguiente</button></nav>}
  </section>;
}
