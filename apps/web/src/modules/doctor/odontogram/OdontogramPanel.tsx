import { useEffect, useRef, useState } from 'react';
import { ApiError, apiUrl, getSession } from '../../../services/api';
import { usePermissions } from '../../admin/shared';
import { odontogramApi as service, clinicalDate, type Catalogs, type Dentition, type Detail, type Exam } from './api';
import { OdontogramChart, OdontogramLegend } from './OdontogramChart';
import FindingsHistory from './FindingsHistory';
import ToothFindingsPanel from './ToothFindingsPanel';
import { DentitionTabs, ExamHistory, FinalizeDialog } from './ExamControls';
import type { Context, Episode, Review } from '../clinical/types';
import './odontogram.css';
import ProfessionalOdontogramWorkspace from './ProfessionalOdontogramWorkspace';
function message(error:unknown){
  if(error instanceof ApiError){if(error.status===409)return 'Este odontograma fue actualizado desde otra sesión o cambió de estado. Recarga la información antes de continuar.';if(error.status===403)return 'No tienes autorización para modificar o consultar este odontograma.';if(error.status===404)return 'No se encontró el odontograma o no está disponible para tu atención.';if(error.status===400)return 'Revisa la dentición, los hallazgos y sus superficies. La combinación enviada no es válida.';}
  return 'No se pudo completar la operación. Inténtalo de nuevo o recarga la información.';
}
export default function OdontogramPanel({patientId,encounterId,readOnly=false,patient={id:patientId,firstName:'',lastName:'',age:null,gender:null,documentNumber:null,phone:null,email:null},appointment={id:'',date:'',startTime:'',endTime:'',reason:null,center:'',status:''},admission=null,latestReview=null,episodes=[],onNext=()=>undefined,canPrint=false}:{patientId:string;encounterId:string|null;readOnly?:boolean;patient?:Context['patient'];appointment?:Context['appointment'];admission?:Context['admission']|null;latestReview?:Review|null;episodes?:Episode[];onNext?:()=>void;canPrint?:boolean}){
  const can=usePermissions();const [catalogs,setCatalogs]=useState<Catalogs|null>(null),[history,setHistory]=useState<Exam[]>([]),[detail,setDetail]=useState<Detail|null>(null),[mode,setMode]=useState<Dentition>('PERMANENT'),[selected,setSelected]=useState<number|null>(null),[surfaces,setSurfaces]=useState<number[]>([]),[busy,setBusy]=useState('Cargando catálogos y odontograma…'),[error,setError]=useState(''),[notice,setNotice]=useState(''),[dirty,setDirty]=useState(false),[conflict,setConflict]=useState(false),[confirm,setConfirm]=useState(false),[search,setSearch]=useState(''),[photo,setPhoto]=useState('');
  const locked=useRef(false);const [editIndex,setEditIndex]=useState<number|null>(null);

  function accept(next:Detail,preserveSelection=false){setEditIndex(null);setDetail(next);setMode(next.exam.dentitionMode);setDirty(false);setConflict(false);if(!preserveSelection)setSelected(null);setSurfaces([]);}
  useEffect(()=>{let live=true;setCatalogs(null);setDetail(null);setSelected(null);setSurfaces([]);setError('');setBusy('Cargando catálogos y odontograma…');Promise.all([service.catalogs(),service.history(patientId)]).then(async([cat,exams])=>{const latest=exams.find(x=>x.isLatest)??exams.at(-1);const next=latest?await service.get(latest.id):null;if(live){setCatalogs(cat);setHistory(exams);if(next)accept(next);}}).catch(e=>{if(live)setError(message(e));}).finally(()=>{if(live)setBusy('');});return()=>{live=false;};},[patientId]);
  const canViewPhoto=can('users.view');
  useEffect(()=>{let live=true;let objectUrl='';if(!patient.userId||!canViewPhoto){setPhoto('');return;}const controller=new AbortController();void fetch(apiUrl(`/api/admin/users/${patient.userId}/profile-photo/content`),{headers:{Authorization:`Bearer ${getSession()?.accessToken}`},credentials:'include',signal:controller.signal,cache:'no-store'}).then(async response=>{if(!response.ok)return;const blob=await response.blob();if(!live)return;objectUrl=URL.createObjectURL(blob);setPhoto(objectUrl);}).catch(()=>undefined);return()=>{live=false;controller.abort();if(objectUrl)URL.revokeObjectURL(objectUrl);};},[patient.userId,canViewPhoto]);
  useEffect(()=>{if(!dirty)return;const warn=(e:BeforeUnloadEvent)=>{e.preventDefault();};window.addEventListener('beforeunload',warn);return()=>window.removeEventListener('beforeunload',warn);},[dirty]);
  async function run(label:string,work:()=>Promise<void>){if(locked.current)return;locked.current=true;setBusy(label);setError('');setNotice('');try{await work();}catch(e){setError(message(e));if(e instanceof ApiError&&e.status===409)setConflict(true);}finally{locked.current=false;setBusy('');}}
  async function refresh(id?:string){const [cat,exams]=await Promise.all([service.catalogs(),service.history(patientId)]);const target=id??exams.find(x=>x.isLatest)?.id??exams.at(-1)?.id;const next=target?await service.get(target):null;setCatalogs(cat);setHistory(exams);if(next)accept(next);else{setDetail(null);setConflict(false);setDirty(false);}}
  const editable=!readOnly&&detail?.exam.status==='DRAFT'&&can('clinical_history.update')&&!busy&&!conflict;
  const tooth=catalogs?.teeth.find(t=>t.id===selected);
  const name=[patient.firstName,patient.lastName].filter(Boolean).join(' ').trim()||'Paciente sin nombre';
  const initials=[patient.firstName,patient.lastName].map(value=>value?.trim().charAt(0)).join('').toLocaleUpperCase('es')||'P';
  const allergyState=latestReview?.noKnownAllergies?'Sin alergias conocidas':latestReview?.allergies.filter(x=>x.isCurrentlyActive).map(x=>x.name).join(', ')||'No registrado';
  const medicationState=latestReview?.medications.filter(x=>x.isCurrentlyActive).map(x=>x.medicationName).join(', ')||'No registrado';
  const latestAnamnesis=[...episodes].find(x=>x.anamnesis)?.anamnesis;
  const medicalDetails=latestReview?[
    `Alergias activas: ${allergyState}`,
    `Enfermedades activas: ${latestReview.conditions.filter(x=>x.isCurrentlyActive).map(x=>x.conditionName).join(', ')||'No registrado'}`,
    `Medicamentos activos: ${medicationState}`,
    latestReview.notes||''
  ].filter(Boolean).join('\n'):'Antecedentes médicos aún no registrados.';
  async function saveDraft(){if(!detail)return;await run('Guardando borrador…',async()=>{await service.save(detail.exam.id,{revision:detail.exam.revision,dentitionMode:mode,generalNotes:detail.exam.generalNotes,findings:detail.findings});setConflict(true);await refresh(detail.exam.id);setNotice('Borrador guardado.');});}
  function choose(id:number){if(id!==selected){setEditIndex(null);setSelected(id);setSurfaces([]);}}
  function changeMode(value:Dentition){if(!readOnly&&detail&&value!==mode&&value!=='MIXED'&&detail.findings.some(f=>catalogs?.teeth.find(t=>t.id===f.dentalToothId)?.dentitionClass!==value)){setError('Hay hallazgos de otra dentición. Conserva el modo mixto o revisa esos hallazgos antes de cambiar.');return;}setMode(value);setSelected(null);setSurfaces([]);if(detail&&!readOnly)setDirty(true);}
  return <section className="odo-panel odo-clinical-screen" aria-label="Historia clínica odontológica">
    <header className="odo-toolbar">
      <form className="odo-search" onSubmit={event=>{event.preventDefault();if(search.trim())window.location.hash=`#/doctor/patients?q=${encodeURIComponent(search.trim())}`;}}>
        <svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="11" cy="11" r="6"/><path d="m16 16 5 5"/></svg>
        <label><span className="sr-only">Buscar paciente por nombre, CI o expediente</span><input type="search" value={search} onChange={event=>setSearch(event.target.value)} placeholder="Buscar paciente por nombre, CI o expediente…"/></label>
      </form>
      <div className="odo-toolbar-actions">
        <span className="odo-digital-label"><svg viewBox="0 0 24 24" aria-hidden="true"><rect x="5" y="3" width="14" height="18" rx="2"/><path d="M9 7h6M9 11h6M9 15h4"/></svg>Formulario digital</span>
        {detail?.exam.status==='DRAFT'&&!readOnly&&can('clinical_history.update')&&<button type="button" className="secondary" disabled={!editable} onClick={()=>void saveDraft()}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 3h12l2 2v16H5zM8 3v6h8V3M8 21v-7h8v7"/></svg>Guardar borrador</button>}
        {canPrint&&<button type="button" className="secondary" onClick={()=>window.print()}><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 9V3h12v6M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2M6 14h12v7H6z"/></svg>Imprimir</button>}
        <button type="button" className="primary-action" aria-label="Siguiente sección del expediente" onClick={onNext}>Siguiente <span aria-hidden="true">→</span></button>
      </div>
    </header>

    <header className="odo-page-title"><span className="odo-page-title-icon"><svg viewBox="0 0 24 24" aria-hidden="true"><rect x="5" y="3" width="14" height="18" rx="2"/><path d="M9 7h6M9 11h6M9 15h4"/></svg></span><div><h1>Historia clínica odontológica</h1><p>Registro integral del estado bucodental, hallazgos clínicos, diagnóstico y referencia.</p></div></header>

    <section className="odo-patient-strip" aria-label="Resumen del paciente">
      <span className="odo-patient-avatar">{photo?<img src={photo} alt={`Foto de ${name}`}/>:initials}</span>
      <div className="odo-patient-name"><strong>{name}</strong><span>Expediente: <b>{admission?.status==='COMPLETE'?'Activo':admission?.status==='DRAFT'?'Borrador':'No registrado'}</b></span></div>
      <div className="odo-patient-age"><span>Edad:</span> {patient.age==null?'No registrada':`${patient.age} años`}</div>
      <div className="odo-patient-alerts"><strong>Alertas:</strong><span className="odo-alert-chip odo-allergy">Alergias · {allergyState}</span><span className="odo-alert-chip odo-medication">Medicación actual · {medicationState}</span><span className="odo-alert-chip odo-risk">Riesgo quirúrgico · {admission?.surgicalRisk===true?'Alto':admission?.surgicalRisk===false?'Bajo':'No registrado'}</span></div>
    </section>

    {busy&&<p role="status">{busy}</p>}{error&&<p role="alert">{error}</p>}{notice&&<p role="status">{notice}</p>}
    {(conflict||(!catalogs&&error))&&<button type="button" className="secondary" disabled={!!busy} onClick={()=>{if(!dirty||window.confirm('Recargar descartará los cambios locales sin guardar. ¿Continuar?'))void run('Cargando odontograma…',()=>refresh(detail?.exam.id));}}>Recargar odontograma</button>}

    {readOnly&&catalogs&&<ProfessionalOdontogramWorkspace key={patientId} patientId={patientId} catalogs={catalogs} detail={detail} canEdit={can('clinical_history.update')} onSaved={next=>{accept(next,true);void service.history(patientId).then(setHistory).catch(reason=>setError(message(reason)));}}/>}
    <div className={`odo-reference-main odo-workspace${readOnly?' odo-tooth-workspace':''}`}>
      {!readOnly&&<section className="odo-chart-card" aria-label="Odontograma">
        <div className="odo-section-heading"><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M7 3c-3 0-4 3-4 6 0 4 2 6 3 10 1 3 3 3 4 0l2-5 2 5c1 3 3 3 4 0 1-4 3-6 3-10 0-3-1-6-4-6-2 0-3 2-5 2S9 3 7 3Z"/></svg><h2>{readOnly?'Odontograma actual':'Odontograma'}</h2>
          {detail&&<span className={`odo-status-badge odo-status-${detail.exam.status.toLowerCase()}`}>{detail.exam.status==='DRAFT'?'DRAFT · Borrador':'FINALIZED · Finalizado'}{dirty?' · Cambios sin guardar':''}</span>}
          {catalogs&&detail&&<DentitionTabs value={mode} onChange={changeMode} disabled={readOnly?!!busy:!editable}/>}
          {detail&&!readOnly&&<ExamHistory exams={history} id={detail.exam.id} disabled={!!busy} onChange={id=>{if(!dirty||window.confirm('Hay cambios sin guardar. ¿Descartarlos y abrir otra fecha?'))void run('Cargando odontograma…',async()=>accept(await service.get(id)));}}/>}
        </div>
        {catalogs&&!detail&&!busy&&<div className="odo-empty-state"><p>No se ha registrado un odontograma para este paciente.</p><DentitionTabs value={mode} onChange={setMode}/>{!readOnly&&can('clinical_history.create')&&<button className="primary-action" type="button" onClick={()=>void run('Creando odontograma…',async()=>{const next=await service.create(patientId,mode,encounterId);accept(next);setHistory(await service.history(patientId));})}>Crear odontograma</button>}</div>}
        {catalogs&&(detail||readOnly)&&<>
          {detail?.exam.status==='FINALIZED'&&!readOnly&&<p className="odo-readonly">Registro histórico de solo lectura. Las modificaciones requieren una nueva actualización.</p>}
          <OdontogramLegend/>
          <OdontogramChart catalogs={catalogs} mode={mode} findings={detail?.findings??[]} selected={selected} surfaces={surfaces} editable={!!editable} onTooth={choose} onSurface={(id,surface)=>{if(id!==selected){setEditIndex(null);setSelected(id);setSurfaces([surface]);}else setSurfaces(surfaces.includes(surface)?surfaces.filter(x=>x!==surface):[...surfaces,surface]);}}/>
          {tooth&&detail&&!readOnly&&<ToothFindingsPanel key={`${detail.exam.id}-${tooth.id}-${detail.exam.revision}-${editIndex}`} editIndex={editIndex} onEditDone={()=>setEditIndex(null)} tooth={tooth} catalogs={catalogs} findings={detail.findings} surfaces={surfaces} onSurfaces={setSurfaces} editable={!!editable} onChange={findings=>{setDetail({...detail,findings});setDirty(true);}}/>}
          {readOnly&&<p className="odo-current-chart-note">El odontograma actual muestra el último estado registrado del paciente.</p>}
        </>}
      </section>}

      <div className={`odo-context-cards${readOnly?' odo-context-cards--below':''}`}>
        <section className="odo-info-card"><h2>Razón de la consulta</h2><textarea aria-label="Razón de la consulta" disabled value={appointment.reason||''} placeholder="No registrado"/></section>
        <section className="odo-info-card"><h2>Historia dental</h2><textarea aria-label="Historia dental" disabled value={latestAnamnesis?[latestAnamnesis.chiefComplaint,latestAnamnesis.initialObservations||latestAnamnesis.painSince].filter(Boolean).join('\n'):''} placeholder="No hay historia dental registrada."/></section>
        <section className="odo-info-card"><h2>Antecedentes médicos</h2><textarea aria-label="Antecedentes médicos" disabled value={medicalDetails}/></section>
      </div>
    </div>

    <section className="odo-form-card"><h2><span>II</span> Síntomas objetivos</h2><fieldset className="odo-unsupported-fields" disabled aria-describedby="odo-fields-not-supported">
      <div className="odo-symptom-grid">
        <fieldset><legend>Dolor a la percusión</legend><label><input type="radio" name="percussion"/>Presente</label><label><input type="radio" name="percussion"/>Ausente</label></fieldset>
        <label>Tinción dentaria<select><option>Seleccione…</option><option>Presente</option><option>Ausente</option></select></label>
        <fieldset><legend>Alteración de volumen</legend><label><input type="checkbox"/>Tumefacción extraoral</label><label><input type="checkbox"/>Tumefacción intraoral</label><label><input type="checkbox"/>Presencia de fístula</label></fieldset>
        <fieldset><legend>Ganglios</legend><label><input type="radio" name="nodes"/>Presentes</label><label><input type="radio" name="nodes"/>Ausentes</label><label><input type="checkbox"/>Sintomáticos</label><label><input type="checkbox"/>Asintomáticos</label></fieldset>
        <fieldset><legend>Movilidad</legend>{['Grado I','Grado II','Grado III'].map(item=><label key={item}><input type="radio" name="mobility"/>{item}</label>)}</fieldset>
        <fieldset><legend>Tejidos blandos <small>(sensibles a la palpación)</small></legend><label><input type="radio" name="soft-tissue"/>Sintomáticos</label><label><input type="radio" name="soft-tissue"/>Asintomáticos</label></fieldset>
      </div>
      <p id="odo-fields-not-supported">La captura de síntomas y diagnóstico requiere un contrato clínico que aún no está disponible.</p>
    </fieldset></section>

    <div className="odo-diagnosis-grid">
      <section className="odo-form-card"><h2><span>III</span> Diagnóstico clínico pulpar</h2><fieldset className="odo-unsupported-fields" disabled><div className="odo-option-columns">
        <label><input type="radio" name="pulp"/>Pulpa sana</label><label><input type="radio" name="pulp"/>Necrosis pulpar</label><label><input type="radio" name="pulp"/>Pulpitis reversible</label><label><input type="radio" name="pulp"/>Diente previamente tratado</label><label><input type="radio" name="pulp"/>Pulpitis irreversible</label><label><input type="radio" name="pulp"/>Diente previamente iniciado</label>
      </div></fieldset></section>
      <section className="odo-form-card"><h2><span>IV</span> Especialidad referida</h2><fieldset className="odo-unsupported-fields" disabled><div className="odo-option-columns">
        <label><input type="radio" name="specialty"/>Endodoncia</label><label><input type="radio" name="specialty"/>Cirugía</label><label><input type="radio" name="specialty"/>Ortodoncia</label><label><input type="radio" name="specialty"/>Odontopediatría</label><label><input type="radio" name="specialty"/>Rehabilitación estética</label><label><input type="radio" name="specialty"/>Otras <input className="odo-other-specialty" placeholder="Especifique…"/></label>
      </div></fieldset></section>
    </div>

    <section className="odo-form-card odo-observations"><h2><svg viewBox="0 0 24 24" aria-hidden="true"><path d="M5 3h12l2 2v16H5zM8 3v6h8V3M8 21v-7h8v7"/></svg>Observaciones</h2>
      {detail?.exam.status==='DRAFT'?<textarea aria-label="Notas generales del examen" value={detail.exam.generalNotes??''} disabled={!editable} maxLength={4000} rows={3} placeholder="Comentarios adicionales relevantes para el diagnóstico, plan de tratamiento o referencia…" onChange={event=>{setDetail({...detail,exam:{...detail.exam,generalNotes:event.target.value||null}});setDirty(true);}}/>:<p>{detail?.exam.generalNotes||'Sin observaciones registradas.'}</p>}
    </section>

    {!readOnly&&catalogs&&detail&&<FindingsHistory key={detail.exam.id} detail={detail} catalogs={catalogs} selected={selected} editable={!!editable} onEdit={index=>{const f=detail.findings[index];setSelected(f.dentalToothId);setSurfaces(f.surfaceIds);setEditIndex(index);}} onRemove={index=>{setEditIndex(null);setDetail({...detail,findings:detail.findings.filter((_,i)=>i!==index)});setDirty(true);setSurfaces([]);}}/>}

    <div className="odo-bottom-actions">
      {detail?.exam.status==='DRAFT'&&!readOnly&&can('clinical_history.update')&&<button type="button" className="secondary" disabled={!editable||dirty} onClick={()=>setConfirm(true)}>Finalizar odontograma</button>}
      {detail?.exam.status==='FINALIZED'&&detail.exam.isLatest&&!readOnly&&can('clinical_history.create')&&<button className="primary-action" type="button" disabled={!!busy||conflict} onClick={()=>void run('Creando nueva actualización…',async()=>{const date=clinicalDate(detail.exam.clinicalDate);const next=await service.version(detail.exam.id,encounterId);accept(next);setHistory(await service.history(patientId));setNotice(`Se creó una nueva actualización basada en el odontograma del ${date}.`);})}>Crear nueva actualización</button>}
    </div>
    {confirm&&<FinalizeDialog busy={!!busy} onCancel={()=>setConfirm(false)} onConfirm={()=>void run('Finalizando odontograma…',async()=>{await service.finalize(detail!.exam.id,detail!.exam.revision);setConfirm(false);setDetail({...detail!,exam:{...detail!.exam,status:'FINALIZED'}});setConflict(true);await refresh(detail!.exam.id);setNotice('Odontograma finalizado.');})}/>}
  </section>;
}
