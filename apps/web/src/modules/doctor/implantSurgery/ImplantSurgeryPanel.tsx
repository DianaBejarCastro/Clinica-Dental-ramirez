import { useClinicalDraft } from '../../../services/useClinicalDraft';
import { useEffect, useId, useRef, useState, type ReactNode } from 'react';
import { ApiError } from '../../../services/api';
import { documentLabel } from '../../../components/IdentityDocumentFields';
import { admissionAge } from '../clinical/PatientAdmissionSheet';
import type { Context } from '../clinical/types';
import { implantSurgeryApi } from './api';
import SignatureField from './SignatureField';
import type { ImplantSurgeryContext, ImplantSurgeryInput, ImplantSurgeryRecord, SignatureRole, SurgicalRole, SurgicalSignature } from './types';
import './implant-surgery.css';

const teamRoles: { role: SurgicalRole; label: string }[] = [
  { role: 'LEAD_SURGEON', label: 'Nombre del primer cirujano' }, { role: 'SECOND_SURGEON', label: 'Nombre del segundo cirujano' },
  { role: 'ASSISTANT', label: 'Nombre del profesor asistente' }, { role: 'CIRCULATING', label: 'Nombre del circulante interno' },
  { role: 'APPROVER', label: 'Aprobado por' },
];
const emptyInput = (): ImplantSurgeryInput => ({ expectedRevision: null, consultationReason: null, surgicalPlan: null, prostheticPlan: null,
  surgeryType: null, surgeryDescription: null, authorizationDate: null, surgeryDate: null, consentDate: null,
  consentAccepted: null, recordsUseAccepted: null, additionalProceduresAccepted: null, team: [], signatures: [], followUps: [] });
function fromRecord(record: ImplantSurgeryRecord | null): ImplantSurgeryInput {
  if (!record) return emptyInput();
  return { expectedRevision: record.revision, consultationReason: record.consultationReason, surgicalPlan: record.surgicalPlan,
    prostheticPlan: record.prostheticPlan, surgeryType: record.surgeryType, surgeryDescription: record.surgeryDescription,
    authorizationDate: record.authorizationDate, surgeryDate: record.surgeryDate, consentDate: record.consentDate,
    consentAccepted: record.consentAccepted, recordsUseAccepted: record.recordsUseAccepted, additionalProceduresAccepted: record.additionalProceduresAccepted,
    team: record.team.map(value => ({ ...value })), signatures: record.signatures.map(value => ({ ...value })), followUps: record.followUps.map(value => ({ ...value })) };
}
function errorMessage(error: unknown, saving: boolean): string {
  const recovery = saving ? 'Tus cambios se conservan.' : 'Vuelve a intentar la carga.';
  if (error instanceof ApiError) {
    if (error.status === 404 || error.status === 405) return `El servicio de implantología y cirugía no está disponible. Solicita actualizar la API y aplicar su migración. ${recovery}`;
    if (error.status === 403) return `No tienes permiso para ${saving ? 'guardar' : 'consultar'} este registro.`;
    if (error.status === 409) return `El registro cambió en otra sesión. ${recovery} Revisa la versión guardada antes de volver a guardar.`;
    if (error.status < 500 && error.message && error.message !== 'No se pudo completar la solicitud.') return `${error.message} ${recovery}`;
  }
  return `No fue posible ${saving ? 'guardar' : 'cargar'} el registro de implantología y cirugía. ${recovery}`;
}
function SectionIcon({ kind = 'record' }: { kind?: 'implant' | 'person' | 'record' | 'surgery' | 'tooth' | 'follow' }) {
  return <svg className="implant-section-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    {kind === 'implant' ? <><path d="M7 3h10l1 3-3 7H9L6 6Zm2 10 2 8h2l2-8M9 16h6m-5 3h4M6 7h12" /></> : kind === 'person' ? <><circle cx="12" cy="6" r="3" /><path d="M5 20v-3c0-6 14-6 14 0v3Z" /></> : kind === 'surgery' ? <><path d="m4 20 8-8m-3-3 4-4 6 6-4 4ZM13 5l3-3 6 6-3 3M6 11l7 7" /></> : kind === 'tooth' ? <path d="M12 4C5-1 1 6 5 12c2 4 1 9 4 9 2 0 1-7 3-7s1 7 3 7c3 0 2-5 4-9 4-6 0-13-7-8Z" /> : kind === 'follow' ? <><rect x="4" y="4" width="16" height="17" rx="2" /><path d="M8 2v4m8-4v4M4 10h16m-12 5h8m-8 3h5" /></> : <><path d="M6 3h9l4 4v14H6ZM14 3v5h5M9 12h7m-7 4h7" /></>}
  </svg>;
}
function Card({ title, icon, children, className = '' }: { title: string; icon?: 'implant' | 'person' | 'record' | 'surgery' | 'tooth' | 'follow'; children: ReactNode; className?: string }) {
  return <section className={`implant-card ${className}`}><h2><SectionIcon kind={icon} />{title}</h2><div className="implant-card-body">{children}</div></section>;
}
function Confirmation({ saving, onCancel, onConfirm }: { saving: boolean; onCancel: () => void; onConfirm: () => void }) {
  const dialog = useRef<HTMLDialogElement>(null);
  useEffect(() => { const previous = document.activeElement as HTMLElement | null; const node = dialog.current; node?.showModal(); return () => { node?.close(); previous?.focus(); }; }, []);
  return <dialog ref={dialog} className="implant-confirm" aria-labelledby="implant-confirm-title" onCancel={event => { event.preventDefault(); if (!saving) onCancel(); }}>
    <h2 id="implant-confirm-title">¿Deseas guardar los cambios de implantología y cirugía?</h2>
    <p>Se conservará una nueva versión del registro clínico.</p><div className="implant-dialog-actions">
      <button type="button" className="secondary" disabled={saving} onClick={onCancel} autoFocus>No</button>
      <button type="button" className="primary-action" disabled={saving} onClick={onConfirm}>{saving ? 'Guardando…' : 'Sí'}</button>
    </div>
  </dialog>;
}

export default function ImplantSurgeryPanel({ patient, admission, canEdit, canPrint }: {
  patient: Context['patient']; admission: Context['admission']; canEdit: boolean; canPrint: boolean;
}) {
  const [context, setContext] = useState<ImplantSurgeryContext>({ record: null, doctors: [] });
  const [form, setForm] = useState<ImplantSurgeryInput>(emptyInput);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [editing, setEditing] = useState(false);
  const [saving, setSaving] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const [saved, setSaved] = useState(false);
  const [reload, setReload] = useState(0);
  const [history, setHistory] = useState<ImplantSurgeryRecord[]>([]);
  const [historyBusy, setHistoryBusy] = useState(false);
  const [viewedRevision, setViewedRevision] = useState<number | null>(null);
  const savingRef = useRef(false);
  const currentPatient = useRef(patient.id); currentPatient.current = patient.id;
  const doctorsId = useId();
  useEffect(() => {
    const controller = new AbortController();
    setLoading(true); setEditing(false); setConfirming(false); setSaved(false); setError(''); setForm(emptyInput());
    setContext({ record: null, doctors: [] }); setHistory([]); setViewedRevision(null);
    void implantSurgeryApi.get(patient.id, controller.signal).then(value => {
      if (!controller.signal.aborted) { setContext(value); setForm(fromRecord(value.record)); }
    }).catch(error => { if (!controller.signal.aborted) setError(errorMessage(error, false)); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [patient.id, reload]);
  const disabled = !canEdit || !editing || saving;
  const name = `${patient.firstName} ${patient.lastName}`.trim() || 'No registrado';
  const age = admissionAge(patient.birthDate ?? '');
  const ageLabel = age === null ? 'No registrado' : `${age} años`;
  const gender = ({ F: 'Femenino', FEMALE: 'Femenino', M: 'Masculino', MALE: 'Masculino', OTHER: 'Otro' } as Record<string, string>)[patient.gender ?? ''] || patient.gender || 'No registrado';
  const setText = (field: 'consultationReason' | 'surgicalPlan' | 'prostheticPlan' | 'surgeryType' | 'surgeryDescription' | 'authorizationDate' | 'surgeryDate' | 'consentDate', value: string) => {
    setSaved(false); setForm(current => ({ ...current, [field]: value || null }));
  };
  const signature = (role: SignatureRole): SurgicalSignature => form.signatures.find(value => value.role === role) ?? { role, signedName: '', imageData: null };
  const changeSignature = (value: SurgicalSignature) => { setSaved(false); setForm(current => ({ ...current, signatures: [...current.signatures.filter(item => item.role !== value.role), value] })); };
  useClinicalDraft('implant-surgery', editing, async () => { throw new Error('Guarda o cancela los cambios de esta sección antes de cambiar de tratamiento o finalizar la consulta.'); });
  async function save() {
    if (!canEdit || !editing || savingRef.current) return;
    const followUps = form.followUps.filter(value => value.date || value.procedure.trim() || value.responsibleName.trim());
    if (followUps.some(value => !value.date || !value.procedure.trim() || !value.responsibleName.trim() && !value.responsibleDoctorId)) { setConfirming(false); setError('Registra la fecha, el procedimiento y el responsable de cada seguimiento o quita la fila incompleta. Tus cambios se conservan.'); return; }
    if (form.signatures.some(value => value.imageData && !value.signedName.trim())) { setConfirming(false); setError('Registra el nombre de cada persona cuyo trazo de firma has agregado. Tus cambios se conservan.'); return; }
    const patientId = patient.id;
    savingRef.current = true; setSaving(true); setError(''); setSaved(false);
    try {
      const record = await implantSurgeryApi.save(patientId, { ...form,
        team: form.team.filter(value => value.name.trim() || value.doctorId),
        signatures: form.signatures.filter(value => value.signedName.trim() || value.imageData), followUps });
      if (currentPatient.current !== patientId) return;
      setContext(current => ({ ...current, record })); setForm(fromRecord(record)); setEditing(false); setSaved(true); setHistory([]);
    } catch (error) { if (currentPatient.current === patientId) setError(errorMessage(error, true)); }
    finally { savingRef.current = false; setSaving(false); if (currentPatient.current === patientId) setConfirming(false); }
  }
  function doctorChoice(doctor: { id: string; name: string }) {
    if (!context.doctors.some(value => value.id !== doctor.id && value.name === doctor.name)) return doctor.name;
    const shortId = doctor.id.slice(0, 8);
    const ambiguous = context.doctors.some(value => value.id !== doctor.id && value.name === doctor.name && value.id.slice(0, 8) === shortId);
    return `${doctor.name} · ${ambiguous ? doctor.id : shortId}`;
  }
  function personName(name: string, doctorId: string | null) {
    const doctor = context.doctors.find(value => value.id === doctorId);
    return doctor ? editing ? doctorChoice(doctor) : name || doctor.name : name;
  }
  async function loadHistory() {
    const patientId = patient.id; setHistoryBusy(true);
    try { const records = await implantSurgeryApi.history(patientId); if (currentPatient.current === patientId) setHistory(records); }
    catch (error) { if (currentPatient.current === patientId) setError(errorMessage(error, false)); }
    finally { setHistoryBusy(false); }
  }
  function personField(role: SurgicalRole, label: string) {
    const member = form.team.find(value => value.role === role);
    return <label key={role}>{label}<input list={doctorsId} value={member ? personName(member.name, member.doctorId) : ''} maxLength={260} onChange={event => {
      const value = event.target.value; const doctor = context.doctors.find(item => doctorChoice(item) === value);
      setForm(current => ({ ...current, team: [...current.team.filter(item => item.role !== role), { role, name: doctor?.name ?? value.slice(0, 200), doctorId: doctor?.id ?? null }] })); setSaved(false);
    }} /></label>;
  }
  function consent(field: 'consentAccepted' | 'recordsUseAccepted' | 'additionalProceduresAccepted', label: string) {
    const id = `implant-${field}`;
    return <div className="implant-consent-answer"><label htmlFor={id}><input id={id} type="checkbox" checked={form[field] === true}
      onChange={event => { setForm(current => ({ ...current, [field]: event.target.checked })); setSaved(false); }} />{label}</label>
      <span className="implant-answer-state">{form[field] === null ? 'No registrado' : form[field] ? 'Aceptado' : 'No aceptado'}</span>
      {editing && form[field] !== null && <button type="button" className="implant-reset-answer" disabled={saving} onClick={() => { setForm(current => ({ ...current, [field]: null })); setSaved(false); }} aria-label={`Dejar sin registrar: ${label}`}>Sin registrar</button>}
    </div>;
  }
  if (loading) return <section className="implant-surgery-panel" aria-label="Implantología y cirugía"><p role="status">Cargando implantología y cirugía…</p></section>;
  return <article className="implant-surgery-panel" aria-labelledby="implant-title">
    <header className="implant-heading"><div><SectionIcon kind="implant" /><div><h1 id="implant-title">Implantología y cirugía</h1><p>Planificación, autorización y seguimiento del tratamiento implantológico.</p></div></div>
      <div className="implant-toolbar">{viewedRevision !== null && <button type="button" className="secondary" onClick={() => { setViewedRevision(null); setForm(fromRecord(context.record)); setError(''); }}>Volver a versión actual</button>}{canEdit && viewedRevision === null && <button type="button" className="secondary" disabled={saving || !!error && !editing} onClick={() => {
        if (editing) setConfirming(true); else { setEditing(true); setSaved(false); }
      }}>{editing ? 'Guardar cambios' : 'Habilitar edición'}</button>}{canPrint && <button type="button" className="secondary" onClick={() => window.print()}>Imprimir</button>}</div>
    </header>
    {error && <div className="implant-error" role="alert">{error}{!editing && <button type="button" className="secondary" onClick={() => setReload(value => value + 1)}>Reintentar carga</button>}</div>}
    {saved && <p className="implant-success" role="status">Cambios guardados. Versión {context.record?.revision}.</p>}
    {context.record && !editing && <div className="implant-history"><button type="button" className="secondary" disabled={historyBusy} onClick={() => void loadHistory()}>{historyBusy ? 'Cargando versiones…' : 'Consultar versiones anteriores'}</button>
      {!!history.length && <label>Versión del registro<select value={viewedRevision ?? context.record.revision} onChange={event => {
        const revision = Number(event.target.value); const record = history.find(value => value.revision === revision);
        if (record) { setForm(fromRecord(record)); setViewedRevision(revision === context.record?.revision ? null : revision); setSaved(false); }
      }}>{history.map(record => <option key={record.revision} value={record.revision}>Versión {record.revision} · {new Date(record.updatedAt).toLocaleString('es-BO', { timeZone: 'America/La_Paz' })}</option>)}</select></label>}
    </div>}
    {viewedRevision !== null && <p className="implant-history-notice" role="status">Versión histórica {viewedRevision}. Solo lectura. Los datos personales corresponden a la ficha actual del paciente.</p>}
    <datalist id={doctorsId}>{context.doctors.map(doctor => <option key={doctor.id} value={doctorChoice(doctor)} />)}</datalist>
    <form onSubmit={event => { event.preventDefault(); if (canEdit && editing && !saving) setConfirming(true); }} noValidate>
      <div className="implant-columns"><div className="implant-main-column">
        <Card title="Resumen del paciente" icon="person" className="implant-summary"><div className="implant-profile">
          <span className="implant-avatar" aria-hidden="true">{[patient.firstName, patient.lastName].map(value => value.trim().charAt(0)).join('').toLocaleUpperCase('es')}</span>
          <div className="implant-patient-identity"><strong>{name}</strong><dl><div><dt>Documento</dt><dd>{documentLabel(patient)}</dd></div><div><dt>Edad</dt><dd>{ageLabel}</dd></div><div><dt>Sexo</dt><dd>{gender}</dd></div></dl><p>{patient.phone || 'Teléfono no registrado'} <span>{admission?.contactEmail || patient.email || 'Correo no registrado'}</span></p></div>
          <dl className="implant-patient-file"><div><dt>Expediente</dt><dd>{admission?.recordIdentifier || 'No registrado'}</dd></div><div><dt>Estado</dt><dd>{admission?.status === 'COMPLETE' ? 'Activo' : admission?.status === 'DRAFT' ? 'Borrador' : 'No registrado'}</dd></div><div><dt>Odontólogo</dt><dd>{context.doctors.find(value => value.id === admission?.assignedDentistId)?.name || 'No registrado'}</dd></div></dl>
        </div></Card>
        <Card title="Plan de tratamiento implantológico" icon="implant"><div className="implant-patient-fields">
          <label className="implant-span-two">Nombre del paciente<input value={name} readOnly /></label><label>Edad<input value={ageLabel} readOnly /></label><label>Sexo<input value={gender} readOnly /></label>
          <label className="implant-span-two">Dirección<input value={patient.address || 'No registrado'} readOnly /></label><label>Teléfono domicilio<input value={admission?.landline || 'No registrado'} readOnly /></label><label>Celular<input value={patient.phone || 'No registrado'} readOnly /></label>
          <label>Estado civil<input value={admission?.maritalStatus || 'No registrado'} readOnly /></label><label>Profesión<input value={admission?.occupation || 'No registrado'} readOnly /></label>
          <label className="implant-span-two">Motivo de consulta<input value={form.consultationReason ?? ''} disabled={disabled} maxLength={8000} onChange={event => setText('consultationReason', event.target.value)} /></label>
        </div><p className="implant-source-note">Los datos personales se actualizan en Ficha del paciente / Admisión.</p></Card>
        <div className="implant-planning-grid"><Card title="Planificación quirúrgica" icon="surgery"><label><span className="sr-only">Planificación quirúrgica</span><textarea disabled={disabled} value={form.surgicalPlan ?? ''} maxLength={8000} onChange={event => setText('surgicalPlan', event.target.value)} placeholder="Técnica, zona, anestesia y protocolo quirúrgico…" /></label></Card>
          <Card title="Planificación protésica" icon="tooth"><label><span className="sr-only">Planificación protésica</span><textarea disabled={disabled} value={form.prostheticPlan ?? ''} maxLength={8000} onChange={event => setText('prostheticPlan', event.target.value)} placeholder="Prótesis, osteointegración, impresiones y controles…" /></label></Card></div>
        <Card title="Autorización para cirugía" icon="record"><fieldset disabled={disabled} className="implant-authorization-fields">
          <label>Nombre del paciente autorizado<input value={name} readOnly /></label><label>Edad del paciente autorizado<input value={ageLabel} readOnly /></label>
          <label className="implant-full">Tipo de cirugía a realizar<input value={form.surgeryType ?? ''} maxLength={200} onChange={event => setText('surgeryType', event.target.value)} placeholder="Colocación de implante dental" /></label>
          {teamRoles.filter(value => value.role !== 'APPROVER').map(value => personField(value.role, value.label))}
          <label className="implant-full">Descripción de la cirugía<textarea value={form.surgeryDescription ?? ''} maxLength={8000} onChange={event => setText('surgeryDescription', event.target.value)} /></label>
          <label>Fecha de autorización<input type="date" value={form.authorizationDate ?? ''} onChange={event => setText('authorizationDate', event.target.value)} /></label>
          <label>Fecha de la cirugía<input type="date" value={form.surgeryDate ?? ''} onChange={event => setText('surgeryDate', event.target.value)} /></label>
          {personField('APPROVER', 'Aprobado por')}
          <SignatureField label="Firma del profesor" value={signature('APPROVER')} disabled={disabled} onChange={changeSignature} />
        </fieldset></Card>
      </div><div className="implant-side-column">
        <Card title="Consentimiento informado" icon="record"><div className="implant-consent-text"><h3>Consentimiento informado para tratamiento implantológico y cirugía</h3>
          <p>Por medio del presente, declaro que he recibido información clara, suficiente y comprensible sobre el tratamiento implantológico, que incluye la colocación de implantes dentales y los procedimientos quirúrgicos y protésicos asociados.</p>
          <p>Se me han explicado sus objetivos, beneficios, alternativas de tratamiento, riesgos y posibles complicaciones (entre ellos: infección, sangrado, inflamación, lesión de estructuras vecinas, falla de integración del implante y necesidad de procedimientos adicionales), así como los cuidados posteriores requeridos.</p>
          <p>He tenido la oportunidad de realizar preguntas, las cuales han sido respondidas satisfactoriamente, y autorizo de manera libre y voluntaria la realización del procedimiento propuesto.</p>
        </div><fieldset disabled={disabled} className="implant-consent-answers">
          {consent('consentAccepted', 'Acepto la realización del tratamiento implantológico y la cirugía.')}
          {consent('recordsUseAccepted', 'Autorizo el uso de registros clínicos, fotografías y radiografías con fines de diagnóstico, planificación, control y docencia, manteniendo la confidencialidad de mis datos.')}
          {consent('additionalProceduresAccepted', 'Acepto la posibilidad de procedimientos adicionales, en caso de ser necesarios para el éxito del tratamiento.')}
        </fieldset><div className="implant-consent-signatures"><SignatureField label="Firma del paciente" value={signature('PATIENT')} disabled={disabled} onChange={changeSignature} /><SignatureField label="Firma del profesional" value={signature('PROFESSIONAL')} disabled={disabled} onChange={changeSignature} /></div>
          <label className="implant-consent-date">Fecha del consentimiento<input type="date" disabled={disabled} value={form.consentDate ?? ''} onChange={event => setText('consentDate', event.target.value)} /></label>
          <p className="implant-source-note">Registro de consentimiento y firmas; no constituye una firma digital certificada.</p>
        </Card>
        <Card title="Seguimiento clínico" icon="follow"><div className="implant-followup-scroll" tabIndex={0} role="region" aria-label="Tabla de seguimiento clínico"><table><thead><tr><th scope="col">Fecha</th><th scope="col">Procedimiento realizado</th><th scope="col">Responsable</th>{editing && <th scope="col">Acciones</th>}</tr></thead><tbody>
          {form.followUps.map((item, index) => <tr key={index}><td><input aria-label={`Fecha del seguimiento ${index + 1}`} type="date" value={item.date} disabled={disabled} onChange={event => { const value = event.target.value; setForm(current => ({ ...current, followUps: current.followUps.map((row, i) => i === index ? { ...row, date: value } : row) })); setSaved(false); }} /></td>
            <td><textarea aria-label={`Procedimiento del seguimiento ${index + 1}`} value={item.procedure} maxLength={2000} disabled={disabled} onChange={event => { const value = event.target.value; setForm(current => ({ ...current, followUps: current.followUps.map((row, i) => i === index ? { ...row, procedure: value } : row) })); setSaved(false); }} /></td>
            <td><input aria-label={`Responsable del seguimiento ${index + 1}`} list={doctorsId} value={personName(item.responsibleName, item.responsibleDoctorId)} maxLength={260} disabled={disabled} onChange={event => { const value = event.target.value; const doctor = context.doctors.find(item => doctorChoice(item) === value); setForm(current => ({ ...current, followUps: current.followUps.map((row, i) => i === index ? { ...row, responsibleName: doctor?.name ?? value.slice(0, 200), responsibleDoctorId: doctor?.id ?? null } : row) })); setSaved(false); }} /></td>
            {editing && <td><button type="button" className="secondary" disabled={saving} aria-label={`Quitar seguimiento ${index + 1}`} onClick={() => { setForm(current => ({ ...current, followUps: current.followUps.filter((_, i) => i !== index) })); setSaved(false); }}>Quitar</button></td>}</tr>)}
          {!form.followUps.length && <tr><td colSpan={editing ? 4 : 3}>Sin seguimientos registrados.</td></tr>}
        </tbody></table></div>{editing && <button type="button" className="secondary implant-add-followup" disabled={saving} onClick={() => { setForm(current => ({ ...current, followUps: [...current.followUps, { date: '', procedure: '', responsibleDoctorId: null, responsibleName: '' }] })); setSaved(false); }}>Agregar seguimiento</button>}</Card>
      </div></div>
    </form>
    {context.record && <p className="implant-version">Versión {context.record.revision} · Última actualización: <time dateTime={context.record.updatedAt}>{new Date(context.record.updatedAt).toLocaleString('es-BO', { timeZone: 'America/La_Paz' })}</time></p>}
    {confirming && <Confirmation saving={saving} onCancel={() => setConfirming(false)} onConfirm={() => void save()} />}
  </article>;
}
