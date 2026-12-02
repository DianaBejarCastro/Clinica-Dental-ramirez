import { useEffect, useState, type ReactNode } from 'react';
import { usePermissions } from '../../../admin/shared';
import MediaDialog from '../../../gallery/MediaDialog';
import { admissionAge } from '../PatientAdmissionSheet';
import type { Context } from '../types';
import { studyTypes, type RadiographPage, type RadiographStudy } from '../radiographs/RadiographsPanel';
import { odontogramApi, type Catalogs, type Detail } from '../../odontogram/api';
import { OdontogramChart } from '../../odontogram/OdontogramChart';
import { patientSummaryApi, type PatientSummary, type SummaryConsultation } from './api';
import './patient-record-summary.css';

type Destination = 'Historial' | 'Odontograma' | 'Radiografías' | 'Plan de tratamiento';
type Navigate = (section: Destination, focusId?: string) => void;
type IconName = 'calendar' | 'tooth' | 'image' | 'record' | 'arrow' | 'plus' | 'note';
function Icon({ name }: { name: IconName }) {
  const paths: Record<IconName, ReactNode> = {
    calendar: <><rect x="3" y="5" width="18" height="16" rx="2"/><path d="M7 3v4m10-4v4M3 11h18"/></>,
    tooth: <path d="M12 5C8 2 3 3 4 9c1 4 2 12 5 12 2 0 1-7 3-7s1 7 3 7c3 0 4-8 5-12 1-6-4-7-8-4Z"/>,
    image: <><rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8" cy="8" r="2"/><path d="m3 17 5-5 4 4 4-6 5 7"/></>,
    record: <><rect x="5" y="4" width="14" height="18" rx="2"/><path d="M9 4V2h6v2M9 10h6m-6 4h6m-6 4h4"/></>,
    arrow: <path d="m9 5 7 7-7 7"/>, plus: <><circle cx="12" cy="12" r="9"/><path d="M12 8v8m-4-4h8"/></>,
    note: <><path d="M5 3h10l4 4v14H5Z"/><path d="M14 3v5h5M8 12h8m-8 4h6"/></>,
  };
  return <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" focusable="false">{paths[name]}</svg>;
}
const date = (value: string, options?: Intl.DateTimeFormatOptions) => new Date(value.length === 10 ? `${value}T12:00:00` : value).toLocaleDateString('es-BO', { timeZone: 'America/La_Paz', ...options });
const statuses: Record<string, string> = { PROPOSED: 'Propuesto', ACCEPTED: 'Aceptado', IN_PROGRESS: 'En curso' };
function Retry({ children, onRetry }: { children: ReactNode; onRetry: () => void }) {
  return <div className="record-summary-error"><p role="alert">{children}</p><button type="button" onClick={onRetry}>Reintentar carga</button></div>;
}
function StudyPreview({ patientId, study, available }: { patientId: string; study: RadiographStudy; available: boolean }) {
  const [url, setUrl] = useState(''), [error, setError] = useState(false), [expanded, setExpanded] = useState(false), [retry, setRetry] = useState(0);
  const file = study.files[0];
  useEffect(() => {
    const controller = new AbortController(); let objectUrl = '';
    setUrl(''); setError(false); setExpanded(false);
    if (available && file) void patientSummaryApi.file(patientId, study.id, file.id, controller.signal)
      .then(blob => {
        if (controller.signal.aborted) return;
        if (!['image/png', 'image/jpeg'].includes(blob.type)) throw new Error('Unsupported image');
        objectUrl = URL.createObjectURL(blob); setUrl(objectUrl);
      }).catch(() => { if (!controller.signal.aborted) setError(true); });
    return () => { controller.abort(); if (objectUrl) URL.revokeObjectURL(objectUrl); };
  }, [patientId, study.id, file?.id, available, retry]);
  const label = studyTypes[study.studyType as keyof typeof studyTypes] ?? study.studyType;
  return <article className="record-summary-study">
    <div className="record-summary-thumbnail">{url ? <img src={url} alt={`${label}${study.region ? `: ${study.region}` : ''}`} onError={() => { setUrl(''); setError(true); }}/> : <Icon name="image"/>}</div>
    <div><time dateTime={study.acquiredOn}>{date(study.acquiredOn, { day: 'numeric', month: 'short', year: 'numeric' })}</time><strong>{label}</strong>{study.region && <span>{study.region}</span>}{study.clinicalEncounterId && <small>Vinculada a una consulta</small>}{!available && <small>Archivo no disponible temporalmente</small>}{error && <button type="button" onClick={() => setRetry(value => value + 1)}>Reintentar imagen</button>}</div>
    <button type="button" disabled={!url || error} onClick={() => setExpanded(true)} aria-label={`Ver ${label} del ${date(study.acquiredOn)}`}>Ver <Icon name="arrow"/></button>
    {expanded && url && <MediaDialog title={`${label} · ${date(study.acquiredOn)}`} onClose={() => setExpanded(false)}><img className="record-summary-full-image" src={url} alt={label}/>{study.notes && <p>{study.notes}</p>}{study.findings && <p>{study.findings}</p>}</MediaDialog>}
  </article>;
}

interface SummaryProps { patient: Context['patient']; admission?: Context['admission']; onNavigate: Navigate; onNewConsultation?: () => void; newConsultationDisabled?: boolean }
export default function PatientRecordSummary(props: SummaryProps) {
  return <PatientRecordSummaryContent key={props.patient.id} {...props}/>;
}
function PatientRecordSummaryContent({ patient, admission, onNavigate, onNewConsultation, newConsultationDisabled = false }: SummaryProps) {
  const can = usePermissions(), allowed = can('clinical_history.view');
  const [data, setData] = useState<PatientSummary | null>(null), [summaryError, setSummaryError] = useState(false), [summaryRetry, setSummaryRetry] = useState(0);
  const [radiographs, setRadiographs] = useState<RadiographPage | null>(null), [radiographError, setRadiographError] = useState(false), [radiographRetry, setRadiographRetry] = useState(0);
  const [chart, setChart] = useState<{ catalogs: Catalogs; detail: Detail | null } | null>(null), [chartError, setChartError] = useState(false), [chartRetry, setChartRetry] = useState(0);
  const [consultation, setConsultation] = useState<SummaryConsultation | null>(null);
  useEffect(() => {
    const controller = new AbortController(); setData(null); setSummaryError(false);
    if (allowed) void patientSummaryApi.get(patient.id, controller.signal).then(value => { if (!controller.signal.aborted) setData(value); }).catch(() => { if (!controller.signal.aborted) setSummaryError(true); });
    return () => controller.abort();
  }, [patient.id, allowed, summaryRetry]);
  useEffect(() => {
    const controller = new AbortController(); setRadiographs(null); setRadiographError(false);
    if (allowed) void patientSummaryApi.radiographs(patient.id, controller.signal).then(value => { if (!controller.signal.aborted) setRadiographs(value); }).catch(() => { if (!controller.signal.aborted) setRadiographError(true); });
    return () => controller.abort();
  }, [patient.id, allowed, radiographRetry]);
  useEffect(() => {
    let live = true; setChart(null); setChartError(false);
    if (allowed) void Promise.all([odontogramApi.catalogs(), odontogramApi.history(patient.id)]).then(async ([catalogs, history]) => {
      const latest = history.find(exam => exam.isLatest);
      const detail = latest ? await odontogramApi.get(latest.id) : null;
      if (live) setChart({ catalogs, detail });
    }).catch(() => { if (live) setChartError(true); });
    return () => { live = false; };
  }, [patient.id, allowed, chartRetry]);
  if (!allowed) return <p role="alert">No tienes permiso para consultar el resumen clínico.</p>;
  const age = admissionAge(patient.birthDate ?? '');
  const initials = [patient.firstName, patient.lastName].map(value => value.trim().charAt(0)).join('').toLocaleUpperCase('es') || 'P';
  return <section className="patient-record-summary" aria-label="Resumen del expediente">
    <header className="record-summary-banner">
      <div className="record-summary-person"><span className="record-summary-avatar" aria-hidden="true">{initials}</span><div><h2>{`${patient.firstName} ${patient.lastName}`.trim() || 'Nombre no registrado'}</h2><div className="record-summary-meta"><span><Icon name="record"/>Expediente: <strong>{admission?.recordIdentifier || 'No registrado'}</strong><span className={`record-summary-status ${admission?.status === 'COMPLETE' ? 'complete' : ''}`}>{admission?.status === 'COMPLETE' ? 'Activo' : admission?.status === 'DRAFT' ? 'Borrador' : 'No registrado'}</span></span><span><Icon name="calendar"/>Edad: {age === null ? 'No registrada' : `${age} años`}</span></div></div></div>
      <div className="record-summary-stats"><button type="button" onClick={() => onNavigate('Historial')}><Icon name="calendar"/><span>Consultas<strong>{data ? data.consultationCount : summaryError ? 'No disponible' : '…'}</strong></span></button><button type="button" disabled={data ? !data.canViewTreatments : !can('treatments.view')} onClick={() => onNavigate('Plan de tratamiento')}><Icon name="tooth"/><span>Tratamientos activos<strong>{data ? data.activeTreatmentCount ?? 'Sin permiso' : summaryError ? 'No disponible' : '…'}</strong></span></button><button type="button" onClick={() => onNavigate('Radiografías')}><Icon name="image"/><span>Radiografías<strong>{radiographs ? radiographs.total : radiographError ? 'No disponible' : '…'}</strong></span></button></div>
      <button type="button" className="record-summary-new" disabled={!onNewConsultation || newConsultationDisabled} onClick={onNewConsultation} title={!onNewConsultation ? "Próximamente" : undefined}><Icon name="plus"/>Nueva consulta</button>
    </header>
    <div className="record-summary-grid">
      <section className="record-summary-card record-summary-consultations" aria-labelledby="summary-consultations-title"><header><div><Icon name="calendar"/><div><h3 id="summary-consultations-title">Consultas clínicas</h3><p>Historial cronológico de las consultas y su evolución.</p></div></div><button type="button" onClick={() => onNavigate('Historial')}>Ver todas <Icon name="arrow"/></button></header>
        {summaryError ? <Retry onRetry={() => setSummaryRetry(value => value + 1)}>No se pudieron consultar los datos del resumen.</Retry> : !data ? <p role="status">Cargando consultas clínicas…</p> : !data.consultations.length ? <p>No hay consultas clínicas registradas.</p> : <ol className="record-summary-timeline">{data.consultations.map(consultation => <li key={consultation.id}><button type="button" className="record-summary-consultation" onClick={() => setConsultation(consultation)}><time dateTime={consultation.clinicalDate}><strong>{date(consultation.clinicalDate, { day: '2-digit' })}</strong><span>{date(consultation.clinicalDate, { month: 'short' })}</span><span>{date(consultation.clinicalDate, { year: 'numeric' })}</span></time><span className="record-summary-consultation-body"><strong>{consultation.title || 'Consulta clínica'}</strong><span><b>Motivo:</b> {consultation.reason || 'No registrado'}</span><span><b>Profesional:</b> {consultation.doctorName}</span></span><span className="record-summary-badges"><span><Icon name="tooth"/>Odontograma <b>{consultation.odontogramCount}</b></span><span><Icon name="image"/>Radiografías <b>{consultation.radiographCount}</b></span><span><Icon name="note"/>Notas <b>{consultation.noteCount}</b></span>{consultation.procedureCount !== null && <span><Icon name="record"/>Procedimientos <b>{consultation.procedureCount}</b></span>}</span><Icon name="arrow"/></button></li>)}</ol>}
        <footer><button type="button" onClick={() => onNavigate('Historial')}><Icon name="record"/>Ver historial completo de consultas</button></footer>
      </section>
      <div className="record-summary-right">
        <section className="record-summary-card" aria-labelledby="summary-treatments-title"><header><div><Icon name="tooth"/><h3 id="summary-treatments-title">Tratamientos activos</h3></div>{data?.canViewTreatments && <button type="button" onClick={() => onNavigate('Plan de tratamiento')}>Ver todos <Icon name="arrow"/></button>}</header>
          {summaryError ? <p>Datos no disponibles. Reintenta la carga del resumen.</p> : !data ? <p role="status">Cargando tratamientos…</p> : !data.canViewTreatments ? <p>No tienes permiso para consultar tratamientos.</p> : !data.treatments.length ? <p>No hay planes de tratamiento activos registrados.</p> : <ul className="record-summary-treatments">{data.treatments.slice(0, 3).map(treatment => <li key={treatment.id}><span className="record-summary-treatment-icon"><Icon name="tooth"/></span><div><strong>{treatment.title}</strong><span>{statuses[treatment.status] ?? treatment.status}</span></div>{treatment.progressPercent === null ? <small>Sin procedimientos</small> : <div className="record-summary-progress"><progress max={100} value={treatment.progressPercent} aria-label={`Progreso de ${treatment.title}`}/><span>{treatment.progressPercent}%</span><small>{treatment.completedItems} de {treatment.totalItems} procedimientos</small></div>}<button type="button" onClick={() => onNavigate('Plan de tratamiento', treatment.id)}>Ver tratamiento</button></li>)}</ul>}
        </section>
        <section className="record-summary-card record-summary-odontogram" aria-labelledby="summary-odontogram-title"><header><div><Icon name="tooth"/><h3 id="summary-odontogram-title">Odontograma actual</h3></div><button type="button" onClick={() => onNavigate('Odontograma')}>Abrir odontograma <Icon name="arrow"/></button></header>
          {chartError ? <Retry onRetry={() => setChartRetry(value => value + 1)}>No se pudo consultar el odontograma.</Retry> : !chart ? <p role="status">Cargando odontograma…</p> : !chart.detail ? <p>No hay odontogramas registrados.</p> : <><div className="odo-clinical-screen record-summary-chart"><OdontogramChart catalogs={chart.catalogs} mode={chart.detail.exam.dentitionMode} findings={chart.detail.findings} selected={null} surfaces={[]} editable={false} onTooth={() => onNavigate('Odontograma')} onSurface={() => undefined} professional showOcclusal={false} zoom={70}/></div><p className="record-summary-chart-note">Último registro: {date(chart.detail.exam.clinicalDate)} · {chart.detail.exam.status === 'DRAFT' ? 'Borrador' : 'Finalizado'}. Vista de consulta; los cambios se realizan en Odontograma.</p></>}
        </section>
        <section className="record-summary-card" aria-labelledby="summary-radiographs-title"><header><div><Icon name="image"/><h3 id="summary-radiographs-title">Radiografías vinculadas</h3></div><button type="button" onClick={() => onNavigate('Radiografías')}>Ver todas <Icon name="arrow"/></button></header>
          {radiographError ? <Retry onRetry={() => setRadiographRetry(value => value + 1)}>No se pudieron consultar las radiografías.</Retry> : !radiographs ? <p role="status">Cargando radiografías…</p> : !radiographs.items.length ? <p>No hay estudios radiográficos registrados.</p> : <div className="record-summary-studies">{radiographs.items.map(study => <StudyPreview key={`${patient.id}-${study.id}`} patientId={patient.id} study={study} available={radiographs.storageAvailable}/>)}</div>}
        </section>
      </div>
    </div>
    {consultation && <MediaDialog title={`Consulta del ${date(consultation.clinicalDate)}`} onClose={() => setConsultation(null)}>
      <div className="record-summary-consultation-detail"><h3>{consultation.title}</h3><p><strong>Fecha:</strong> {new Date(consultation.clinicalDate).toLocaleString('es-BO', { timeZone: 'America/La_Paz' })}</p><p><strong>Motivo:</strong> {consultation.reason || 'No registrado'}</p><p><strong>Profesional:</strong> {consultation.doctorName}</p><dl><div><dt>Odontogramas vinculados</dt><dd>{consultation.odontogramCount}</dd></div><div><dt>Radiografías vinculadas</dt><dd>{consultation.radiographCount}</dd></div><div><dt>Notas clínicas registradas</dt><dd>{consultation.noteCount}</dd></div></dl><p>Consulta los registros completos del paciente en su sección correspondiente.</p><div className="record-summary-detail-actions"><button type="button" onClick={() => onNavigate('Historial')}>Abrir historial completo</button><button type="button" onClick={() => onNavigate('Odontograma')}>Abrir odontograma</button><button type="button" onClick={() => onNavigate('Radiografías')}>Abrir radiografías</button></div></div>
    </MediaDialog>}
  </section>;
}
