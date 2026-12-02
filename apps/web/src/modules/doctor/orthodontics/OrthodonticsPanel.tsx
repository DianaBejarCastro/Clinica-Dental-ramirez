import { useClinicalDraft } from '../../../services/useClinicalDraft';
import { useEffect, useId, useRef, useState, type ReactNode } from 'react';
import { ApiError } from '../../../services/api';
import { documentLabel } from '../../../components/IdentityDocumentFields';
import { admissionAge } from '../clinical/PatientAdmissionSheet';
import type { Context, Review, ReviewInput } from '../clinical/types';
import { orthodonticsApi } from './api';
import FacialIllustration, { type IllustrationKind } from './FacialIllustrations';
import { medicalConditions, type OrthodonticContext, type OrthodonticFields, type OrthodonticInput, type OrthodonticRecord, type RelativeRole } from './types';
import './orthodontics.css';
import OrthodonticDentalPanel from './dental/OrthodonticDentalPanel';

const emptyFields = (): OrthodonticFields => ({ startDate: null, endDate: null, orthodonticReason: null, heightM: null, weightKg: null,
  relatives: [], familyOrthodonticTreatment: null, facialResemblance: null, brothersCount: null, sistersCount: null, medicalHistory: [],
  medicalTreatmentDetails: null, menarcheAge: null, voiceChanged: null, voiceChangeDetails: null, cephalicProportion: null,
  upperThirdPercent: null, middleThirdPercent: null, lowerThirdPercent: null, facialSymmetry: null, facialConvexity: null,
  facialDivergence: null, lipPosture: null, perioralMuscleTone: null, noseType: null, mouthOpeningMm: null,
  mandibularDeviation: null, mandibularDeviationMm: null, asymmetryCorrespondence: null, upperDentalMidline: null,
  lowerDentalMidline: null, rcOcDiscrepancy: null, rcOcMagnitudeMm: null });
function fieldsFrom(record: OrthodonticRecord | null): OrthodonticFields {
  if (!record) return emptyFields();
  const { id: _id, revision: _revision, updatedAt: _updatedAt, updatedByUserId: _updatedByUserId, ...fields } = record;
  return { ...emptyFields(), ...fields, relatives: fields.relatives.map(value => ({ ...value })), medicalHistory: fields.medicalHistory.map(value => ({ ...value })) };
}
const display = (value: string | null | undefined) => value?.trim() || 'No registrado';
const activeMedicationNames = (review: Review | null) => review?.medications.filter(value => value.isCurrentlyActive).map(value => value.medicationName).join('\n') ?? '';
function reviewWithMedicationNames(review: Review | null, text: string): ReviewInput | null {
  const entered = text.split(/\r?\n/).map(value => value.trim()).filter(Boolean);
  if (entered.join('\n') === activeMedicationNames(review)) return null;
  const remaining = review?.medications.filter(value => value.isCurrentlyActive).map(value => ({ ...value })) ?? [];
  const medications = entered.map(medicationName => {
    const index = remaining.findIndex(value => value.medicationName === medicationName);
    if (index >= 0) return remaining.splice(index, 1)[0];
    return { medicationName, dose: null, frequency: null, reason: null, isCurrentlyActive: true };
  });
  return { noChanges: false, expectedReviewId: review?.id ?? null, noKnownAllergies: review?.noKnownAllergies ?? false,
    notes: review?.notes ?? null, allergies: review?.allergies.map(value => ({ ...value })) ?? [],
    conditions: review?.conditions.map(value => ({ ...value })) ?? [],
    medications: [...medications, ...(review?.medications.filter(value => !value.isCurrentlyActive).map(value => ({ ...value })) ?? [])] };
}
function errorMessage(error: unknown, saving = false): string {
  const recovery = saving ? 'Tus cambios se conservan.' : 'Vuelve a intentar la carga.';
  if (error instanceof ApiError) {
    if (error.status === 404 || error.status === 405) return `El servicio de ortodoncia no está disponible. Solicita actualizar la API y aplicar su migración. ${recovery}`;
    if (error.status === 403) return `No tienes permiso para ${saving ? 'guardar' : 'consultar'} esta historia de ortodoncia.`;
    if (error.status === 409) return `La información cambió en otra sesión. ${recovery} Consulta la versión actual antes de guardar.`;
    if (error.status < 500 && error.message !== 'No se pudo completar la solicitud.') return `${error.message} ${recovery}`;
  }
  return `No fue posible ${saving ? 'guardar' : 'cargar'} la historia de ortodoncia. ${recovery}`;
}
function Icon({ kind = 'record' }: { kind?: 'braces' | 'record' | 'family' | 'face' | 'medical' }) {
  return <svg className="ortho-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    {kind === 'braces' ? <><rect x="2" y="5" width="8" height="13" rx="3" /><rect x="14" y="5" width="8" height="13" rx="3" /><path d="M1 11h22M6 8v7m12-7v7" /></> : kind === 'family' ? <><circle cx="8" cy="6" r="3" /><circle cx="17" cy="7" r="2.5" /><path d="M2 20v-4c0-6 12-6 12 0v4Zm13-7c4-2 7 0 7 4v3h-6" /></> : kind === 'face' ? <><path d="M6 5c2-5 11-5 13 1l-1 7-3 3v5H8v-6L4 11Z" /><path d="M8 8h2m4 0h2m-5 5h4" /></> : kind === 'medical' ? <><path d="M12 21S2 15 3 8c1-6 7-6 9-2 2-4 8-4 9 2 1 7-9 13-9 13Z" /><path d="M12 8v7m-3-3h6" /></> : <><rect x="5" y="4" width="15" height="18" rx="2" /><path d="M9 2h7v5H9Zm0 9h7m-7 5h7" /></>}
  </svg>;
}
function Card({ title, icon, children, className = '' }: { title: string; icon?: 'record' | 'family' | 'face' | 'medical'; children: ReactNode; className?: string }) {
  return <section className={`ortho-card ${className}`}><h2><Icon kind={icon} />{title}</h2><div className="ortho-card-body">{children}</div></section>;
}
function BooleanAnswer({ label, value, onChange, className = '' }: { label: string; value: boolean | null; onChange: (value: boolean | null) => void; className?: string }) {
  const group = useId();
  return <fieldset className={`ortho-boolean ${className}`}><legend>{label}</legend><div>
    {[[true, 'Sí'], [false, 'No'], [null, 'No registrado']].map(([answer, title]) => <label key={String(answer)}><input type="radio" name={group} checked={value === answer} onChange={() => onChange(answer as boolean | null)} />{title}</label>)}
  </div></fieldset>;
}
function ConfirmSave({ saving, onCancel, onConfirm }: { saving: boolean; onCancel: () => void; onConfirm: () => void }) {
  const dialog = useRef<HTMLDialogElement>(null);
  useEffect(() => { const previous = document.activeElement as HTMLElement | null; const node = dialog.current; node?.showModal(); return () => { node?.close(); previous?.focus(); }; }, []);
  return <dialog ref={dialog} className="ortho-confirm" aria-labelledby="ortho-confirm-title" onCancel={event => { event.preventDefault(); if (!saving) onCancel(); }}>
    <h2 id="ortho-confirm-title">¿Deseas guardar los cambios de ortodoncia?</h2><p>Se conservará una nueva versión del registro clínico.</p>
    <div><button type="button" className="secondary" disabled={saving} autoFocus onClick={onCancel}>No</button><button type="button" className="primary-action" disabled={saving} onClick={onConfirm}>{saving ? 'Guardando…' : 'Sí'}</button></div>
  </dialog>;
}
type NumberField = { [K in keyof OrthodonticFields]: OrthodonticFields[K] extends number | null ? K : never }[keyof OrthodonticFields];
type ChoiceField = { [K in keyof OrthodonticFields]: OrthodonticFields[K] extends string | null ? K : never }[keyof OrthodonticFields];
type Choice = readonly [string, string, IllustrationKind?];
const stages = ['Historia clínica y análisis facial', 'Análisis dental y oclusal', 'Estudios complementarios', 'Diagnóstico', 'Plan de tratamiento'];

type OrthodonticsPanelProps = {
  patient: Context['patient']; admission: Context['admission']; canEdit: boolean; canPrint: boolean;
  onSourcesSaved?: (sources: { admission: Context['admission']; latestReview: Context['latestReview'] }) => void;
};

export default function OrthodonticsPanel(props: OrthodonticsPanelProps) {
  const [stage, setStage] = useState(1);
  const [dentalVisited, setDentalVisited] = useState(false);
  useEffect(() => { setStage(1); setDentalVisited(false); }, [props.patient.id]);
  return <div className="orthodontics-flow">
    <nav aria-label="Etapas del registro ortodóncico"><ol className="ortho-stages">{stages.map((title, index) => <li key={title} aria-current={stage === index + 1 ? 'step' : undefined}>
      {index < 2 ? <button type="button" aria-pressed={stage === index + 1} onClick={() => { setStage(index + 1); if (index === 1) setDentalVisited(true); }}><span>{index + 1}</span>{title}</button>
        : <><span>{index + 1}</span>{title}</>}
    </li>)}</ol></nav>
    <div hidden={stage !== 1}><OrthodonticHistoryPanel {...props} /></div>
    {dentalVisited && <div hidden={stage !== 2}><OrthodonticDentalPanel patientId={props.patient.id} canEdit={props.canEdit} canPrint={props.canPrint} /></div>}
  </div>;
}

function OrthodonticHistoryPanel({ patient, admission, canEdit, canPrint, onSourcesSaved }: OrthodonticsPanelProps) {
  const [context, setContext] = useState<OrthodonticContext>({ record: null, admission: admission ?? null, latestReview: null });
  const [form, setForm] = useState<OrthodonticFields>(emptyFields);
  const [currentTreatment, setCurrentTreatment] = useState<boolean | null>(null);
  const [medications, setMedications] = useState('');
  const [loading, setLoading] = useState(true); const [editing, setEditing] = useState(false);
  const [saving, setSaving] = useState(false); const [confirming, setConfirming] = useState(false);
  const [error, setError] = useState(''); const [saved, setSaved] = useState(false); const [reload, setReload] = useState(0);
  const [history, setHistory] = useState<OrthodonticRecord[]>([]); const [historyBusy, setHistoryBusy] = useState(false);
  const [viewedRevision, setViewedRevision] = useState<number | null>(null);
  const savingRef = useRef(false); const currentPatient = useRef(patient.id); currentPatient.current = patient.id;
  function applyContext(value: OrthodonticContext) {
    setContext(value); setForm(fieldsFrom(value.record)); setCurrentTreatment(value.admission?.currentMedicalTreatment ?? null);
    setMedications(activeMedicationNames(value.latestReview));
  }
  useEffect(() => {
    const controller = new AbortController(); setLoading(true); setEditing(false); setConfirming(false); setError(''); setSaved(false);
    setHistory([]); setViewedRevision(null); setForm(emptyFields());
    setContext({ record: null, admission: null, latestReview: null }); setCurrentTreatment(null); setMedications('');
    void orthodonticsApi.get(patient.id, controller.signal).then(value => { if (!controller.signal.aborted) applyContext(value); })
      .catch(reason => { if (!controller.signal.aborted) setError(errorMessage(reason)); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [patient.id, reload]);
  const disabled = !canEdit || !editing || saving;
  const activeAdmission = context.admission ?? (admission?.patientProfileId === patient.id ? admission : null);
  const fullName = `${patient.firstName} ${patient.lastName}`.trim() || 'No registrado';
  const age = admissionAge(patient.birthDate ?? '');
  const ageLabel = age === null ? 'No registrado' : `${age} años`;
  const gender = ({ F: 'Femenino', FEMALE: 'Femenino', M: 'Masculino', MALE: 'Masculino', OTHER: 'Otro' } as Record<string, string>)[patient.gender ?? ''] || display(patient.gender);
  function setValue<K extends keyof OrthodonticFields>(key: K, value: OrthodonticFields[K]) {
    setSaved(false); setForm(current => ({ ...current, [key]: value,
      ...(key === 'mandibularDeviation' && value === 'NONE' ? { mandibularDeviationMm: null } : {}),
      ...(key === 'rcOcDiscrepancy' && value === false ? { rcOcMagnitudeMm: null } : {}),
      ...(key === 'voiceChanged' && value === false ? { voiceChangeDetails: null } : {}),
    }));
  }
  function relative(role: RelativeRole, key: 'name' | 'heightM', value: string | number | null) {
    setSaved(false); setForm(current => ({ ...current, relatives: [...current.relatives.filter(item => item.role !== role),
      { role, name: null, heightM: null, ...current.relatives.find(item => item.role === role), [key]: value }] }));
  }
  function medicalAnswer(code: string, answer: boolean | null) {
    setSaved(false); setForm(current => ({ ...current, medicalHistory: [...current.medicalHistory.filter(item => item.code !== code), { code, answer }] }));
  }
  useClinicalDraft('orthodontics', editing, async () => { throw new Error('Guarda o cancela los cambios de esta sección antes de cambiar de tratamiento o finalizar la consulta.'); });
  async function save() {
    if (!canEdit || !editing || savingRef.current || viewedRevision !== null) return;
    const patientId = patient.id; savingRef.current = true; setSaving(true); setError(''); setSaved(false);
    const input: OrthodonticInput = { ...form, relatives: form.relatives.filter(value => value.name?.trim() || value.heightM !== null),
      expectedRevision: context.record?.revision ?? null, expectedAdmissionUpdatedAt: context.admission?.updatedAt ?? null,
      currentMedicalTreatment: currentTreatment, medicalReview: reviewWithMedicationNames(context.latestReview, medications) };
    try {
      const value = await orthodonticsApi.save(patientId, input);
      if (currentPatient.current === patientId) {
        applyContext(value); setEditing(false); setSaved(true); setHistory([]);
        onSourcesSaved?.({ admission: value.admission, latestReview: value.latestReview });
      }
    } catch (reason) { if (currentPatient.current === patientId) setError(errorMessage(reason, true)); }
    finally { savingRef.current = false; setSaving(false); if (currentPatient.current === patientId) setConfirming(false); }
  }
  async function loadHistory() {
    const patientId = patient.id; setHistoryBusy(true);
    try { const value = await orthodonticsApi.history(patientId); if (currentPatient.current === patientId) setHistory(value); }
    catch (reason) { if (currentPatient.current === patientId) setError(errorMessage(reason)); }
    finally { if (currentPatient.current === patientId) setHistoryBusy(false); }
  }
  function showRevision(value: string) {
    setEditing(false); setSaved(false); setError('');
    if (!value) { setViewedRevision(null); setForm(fieldsFrom(context.record)); return; }
    const version = history.find(item => item.revision === Number(value));
    if (version) { setViewedRevision(version.revision); setForm(fieldsFrom(version)); }
  }
  function numberField(key: NumberField, label: string, unit?: string, min = 0, max = 100, step = '0.1') {
    return <label>{label}<span className="ortho-unit"><input type="number" value={form[key] ?? ''} min={min} max={max} step={step}
      onChange={event => setValue(key, event.target.value === '' ? null : event.target.valueAsNumber)} />{unit && <span>{unit}</span>}</span></label>;
  }
  function choices(key: ChoiceField, label: string, options: readonly Choice[], className = '') {
    return <fieldset className={`ortho-choice ${className}`}><legend>{label}</legend><div>
      {options.map(([value, text, illustration], index) => <label key={value}>{illustration && <FacialIllustration kind={illustration} variant={index} />}
        <span><input type="radio" name={`ortho-${key}`} checked={form[key] === value} onChange={() => setValue(key, value as OrthodonticFields[ChoiceField])} />{text}</span></label>)}
    </div>{editing && form[key] !== null && <button type="button" className="ortho-reset" aria-label={`Dejar sin registrar: ${label}`} onClick={() => setValue(key, null)}>Sin registrar</button>}</fieldset>;
  }
  if (loading) return <section className="orthodontics-panel" aria-label="Ortodoncia"><p role="status">Cargando historia de ortodoncia…</p></section>;
  return <article className="orthodontics-panel" aria-labelledby="ortho-title">
    <header className="ortho-heading"><div><Icon kind="braces" /><div><h1 id="ortho-title">Ortodoncia – Historia clínica y análisis facial</h1><p>Registro ortodóncico completo, antecedentes médicos y evaluación facial.</p></div></div>
      <div className="ortho-toolbar">{canEdit && viewedRevision === null && <button type="button" className="secondary" disabled={saving || !!error && !editing} onClick={() => { if (editing) setConfirming(true); else { setEditing(true); setSaved(false); } }}>{editing ? 'Guardar cambios' : 'Habilitar edición'}</button>}
        {canPrint && <button type="button" className="secondary" onClick={() => window.print()}>Imprimir</button>}</div>
    </header>
    {error && <div role="alert" className="ortho-error">{error}{!editing && <button type="button" className="secondary" onClick={() => setReload(value => value + 1)}>Reintentar carga</button>}</div>}
    {saved && <p role="status" className="ortho-success">Cambios guardados. Versión {context.record?.revision}.</p>}
    <section className="ortho-summary" aria-label="Resumen del paciente"><span className="ortho-avatar" aria-hidden="true">{patient.firstName[0]}{patient.lastName[0]}</span>
      <div className="ortho-patient"><strong>{fullName}</strong><p>Documento {documentLabel(patient)} <span>Edad {ageLabel}</span> <span>Sexo {gender}</span></p><p>{display(patient.phone)} <span>{display(activeAdmission?.contactEmail ?? patient.email)}</span></p></div>
      <dl><div><dt>Expediente</dt><dd>{display(activeAdmission?.recordIdentifier)}</dd></div><div><dt>Estado</dt><dd>{activeAdmission?.status === 'COMPLETE' ? 'Activo' : activeAdmission?.status === 'DRAFT' ? 'Borrador' : 'No registrado'}</dd></div><div><dt>Primera consulta</dt><dd>{display(patient.firstConsultationDate ?? activeAdmission?.firstConsultationDate)}</dd></div></dl>
      <label className="ortho-reason">Motivo ortodóntico<textarea disabled={disabled} value={form.orthodonticReason ?? ''} maxLength={8000} onChange={event => setValue('orthodonticReason', event.target.value || null)} placeholder="Evaluación y plan de tratamiento ortodóntico." /></label>
    </section>
    <p className="ortho-stage-note">Historia clínica y análisis facial · Etapa 1</p>
    {context.record && !editing && <div className="ortho-history"><button type="button" className="secondary" disabled={historyBusy} onClick={() => void loadHistory()}>{historyBusy ? 'Cargando versiones…' : 'Consultar versiones anteriores'}</button>
      {history.length > 0 && <label>Versión del registro<select value={viewedRevision ?? ''} onChange={event => showRevision(event.target.value)}><option value="">Versión actual · {context.record.revision}</option>{history.map(value => <option key={value.id} value={value.revision}>Versión {value.revision} · {new Date(value.updatedAt).toLocaleString('es-BO')}</option>)}</select></label>}
      {viewedRevision !== null && <button type="button" className="secondary" onClick={() => showRevision('')}>Volver a la versión actual</button>}</div>}
    {viewedRevision !== null && <p className="ortho-history-notice">Versión {viewedRevision} de solo lectura. Los datos personales, el tratamiento médico actual y los medicamentos son información vigente compartida con Admisión y antecedentes médicos.</p>}
    <form onSubmit={event => { event.preventDefault(); if (!disabled) setConfirming(true); }} noValidate>
      <fieldset className="ortho-editable" disabled={disabled}>
        <div className="ortho-general-layout">
          <Card title="Datos generales del paciente"><div className="ortho-two-fields">
            <label>Fecha de inicio<input type="date" value={form.startDate ?? ''} onChange={event => setValue('startDate', event.target.value || null)} /></label>
            <label>Fecha de terminación<input type="date" value={form.endDate ?? ''} onChange={event => setValue('endDate', event.target.value || null)} /></label>
            <label className="ortho-span-two">Nombre del paciente<input value={fullName} readOnly /></label>
            <label>Fecha de nacimiento<input type="date" value={patient.birthDate ?? ''} readOnly /></label><label>Estado civil<input value={display(activeAdmission?.maritalStatus)} readOnly /></label>
            <label className="ortho-span-two">Dirección<input value={display(patient.address)} readOnly /></label><label className="ortho-span-two">Ocupación<input value={display(activeAdmission?.occupation)} readOnly /></label>
            {numberField('heightM', 'Talla (estatura)', 'm', .3, 2.5, '.01')}{numberField('weightKg', 'Peso', 'kg', 1, 400, '.1')}
          </div><p className="ortho-source-note">Datos personales actuales de Ficha del paciente / Admisión. La edad se calcula desde el nacimiento.</p></Card>
          <Card title="Datos familiares y médicos" icon="family"><div className="ortho-family-fields">
            <label>Nombre del padre<input value={form.relatives.find(value => value.role === 'FATHER')?.name ?? ''} maxLength={200} onChange={event => relative('FATHER', 'name', event.target.value || null)} /></label>
            <label>Nombre de la madre<input value={form.relatives.find(value => value.role === 'MOTHER')?.name ?? ''} maxLength={200} onChange={event => relative('MOTHER', 'name', event.target.value || null)} /></label>
            <label>Parecido facial con un miembro de la familia<select value={form.facialResemblance ?? ''} onChange={event => setValue('facialResemblance', event.target.value as OrthodonticFields['facialResemblance'] || null)}><option value="">No registrado</option><option value="FATHER">Padre</option><option value="MOTHER">Madre</option><option value="OTHER">Otro familiar</option></select></label>
            <BooleanAnswer label="¿Algún miembro de la familia recibió tratamiento de ortodoncia?" value={form.familyOrthodonticTreatment} onChange={value => setValue('familyOrthodonticTreatment', value)} />
            {numberField('brothersCount', 'N.º de hermanos varones', undefined, 0, 50, '1')}{numberField('sistersCount', 'N.º de hermanas mujeres', undefined, 0, 50, '1')}
          </div><h3 className="ortho-subheading"><Icon kind="medical" />Historia médica <small>(marque según corresponda)</small></h3>
          <div className="ortho-medical-history">{medicalConditions.map(([code, label]) => <BooleanAnswer key={code} label={label} value={form.medicalHistory.find(value => value.code === code)?.answer ?? null} onChange={value => medicalAnswer(code, value)} />)}</div>
          <div className="ortho-medical-treatment"><div><BooleanAnswer label="Tratamiento médico actual" value={currentTreatment} onChange={value => { setCurrentTreatment(value); setSaved(false); }} />
            <label><span className="sr-only">Detalle del tratamiento médico</span><textarea maxLength={8000} value={form.medicalTreatmentDetails ?? ''} onChange={event => setValue('medicalTreatmentDetails', event.target.value || null)} placeholder="Especifique el tratamiento…" /></label></div>
            <label>Medicamentos<textarea value={medications} maxLength={20000} onChange={event => { setMedications(event.target.value); setSaved(false); }} placeholder="Un medicamento por línea" /></label></div>
          <p className="ortho-source-note">Tratamiento médico actual y medicamentos: datos actuales compartidos de Admisión y antecedentes médicos. Las respuestas de historia médica son antecedentes de esta evaluación, no diagnósticos activos.</p>
          </Card>
        </div>
        <Card title="Otros antecedentes relevantes" className="ortho-other"><div className="ortho-other-fields">
          {numberField('menarcheAge', 'Edad de comienzo de menstruación', 'años', 1, 30, '1')}
          <div className="ortho-voice"><BooleanAnswer label="Cambio de voz" value={form.voiceChanged} onChange={value => setValue('voiceChanged', value)} /><label>¿Cuándo?<input value={form.voiceChangeDetails ?? ''} maxLength={200} onChange={event => setValue('voiceChangeDetails', event.target.value || null)} placeholder="A los 15 años" /></label></div>
          {(['MOTHER', 'FATHER'] as const).map(role => <label key={role}>Altura {role === 'MOTHER' ? 'de la madre' : 'del padre'}<span className="ortho-unit"><input type="number" min=".3" max="2.5" step=".01" value={form.relatives.find(value => value.role === role)?.heightM ?? ''} onChange={event => relative(role, 'heightM', event.target.value === '' ? null : event.target.valueAsNumber)} /><span>m</span></span></label>)}
        </div></Card>
        <Card title="Análisis de perfil y cara" icon="face"><div className="ortho-facial-top">
          {choices('cephalicProportion', 'Proporciones cefálicas', [['MESOCEPHALIC', 'Mesocéfalo', 'meso'], ['BRACHYCEPHALIC', 'Braquicéfalo', 'brachy'], ['DOLICHOCEPHALIC', 'Dolicocéfalo', 'dolicho']], 'ortho-heads')}
          <section className="ortho-measures"><h3>Medida de tercios faciales</h3><div><FacialIllustration kind="thirds" /><div>{numberField('upperThirdPercent', 'Tercio superior', '%')}{numberField('middleThirdPercent', 'Tercio medio', '%')}{numberField('lowerThirdPercent', 'Tercio inferior', '%')}</div></div></section>
          <div className="ortho-face-choice"><FacialIllustration kind="symmetric" />{choices('facialSymmetry', 'Simetría facial', [['SYMMETRIC', 'Simétrico'], ['ASYMMETRIC', 'Asimétrico']])}</div>
          {choices('facialConvexity', 'Convexidad facial', [['ORTHOGNATHIC', 'Ortognática', 'profile'], ['CONCAVE', 'Cóncavo', 'concave'], ['CONVEX', 'Convexo', 'convex']], 'ortho-profiles')}
          {choices('facialDivergence', 'Divergencia facial', [['STRAIGHT', 'Recto', 'profile'], ['ANTERIOR', 'Anterior', 'anterior'], ['POSTERIOR', 'Posterior', 'posterior']], 'ortho-profiles')}
        </div><div className="ortho-facial-bottom">
          {choices('lipPosture', 'Postura labial', [['COMPETENT', 'Competente', 'lips'], ['INCOMPETENT', 'Incompetente', 'lips'], ['NORMAL', 'Labios normales', 'lips'], ['LOWER_PROTRUSIVE', 'Labio inferior protrusivo', 'lips'], ['LOWER_EVERTED', 'Labio inferior evertido', 'lips'], ['UPPER_EVERTED', 'Labio superior evertido', 'lips'], ['SHORT_UPPER', 'Labio superior corto', 'lips'], ['TONGUE_INTERPOSITION', 'Lengua interpuesta', 'lips'], ['BIPROTRUSIVE', 'Biprotrusión labial', 'lips']], 'ortho-lips')}
          <div className="ortho-facial-details">
            {choices('perioralMuscleTone', 'Tono de músculos periorales', [['NORMAL', 'Normal'], ['HYPOTONIC', 'Hipotónicos'], ['HYPERTONIC', 'Hipertónicos']])}
            {choices('noseType', 'Tamaño relativo de la nariz', [['PROMINENT', 'Prominente', 'nose'], ['SMALL', 'Pequeño', 'nose'], ['LARGE', 'Grande', 'nose'], ['POST_SURGERY', 'Plástica', 'nose']], 'ortho-noses')}
            <div className="ortho-mouth">{numberField('mouthOpeningMm', 'Apertura bucal', 'mm', 0, 100)}<FacialIllustration kind="mouth" /></div>
            <div className="ortho-jaw">{choices('mandibularDeviation', 'Desviación mandibular en apertura', [['NONE', 'Sin desviación'], ['RIGHT', 'Hacia la derecha'], ['LEFT', 'Hacia la izquierda']])}{numberField('mandibularDeviationMm', 'Magnitud de desviación mandibular', 'mm', 0, 30)}<FacialIllustration kind="jaw" /></div>
            <BooleanAnswer label="¿Corresponde con asimetría facial?" value={form.asymmetryCorrespondence} onChange={value => setValue('asymmetryCorrespondence', value)} />
            <section className="ortho-midlines"><h3>Líneas medias con la facial</h3>{(['upperDentalMidline', 'lowerDentalMidline'] as const).map((key, index) => <label key={key}>Línea media {index === 0 ? 'superior' : 'inferior'}<select value={form[key] ?? ''} onChange={event => setValue(key, event.target.value as OrthodonticFields[typeof key] || null)}><option value="">No registrado</option><option value="COINCIDES">Coincide</option><option value="RIGHT">Derecha</option><option value="LEFT">Izquierda</option></select></label>)}</section>
            <div><BooleanAnswer label="Discrepancia entre R.C. y O.C." value={form.rcOcDiscrepancy} onChange={value => setValue('rcOcDiscrepancy', value)} />{numberField('rcOcMagnitudeMm', 'Magnitud de discrepancia R.C. y O.C.', 'mm', 0, 30)}</div>
          </div>
        </div></Card>
      </fieldset>
    </form>
    {context.record && <p className="ortho-version">Versión {viewedRevision ?? context.record.revision} · Datos clínicos con historial de cambios.</p>}
    {confirming && <ConfirmSave saving={saving} onCancel={() => setConfirming(false)} onConfirm={() => void save()} />}
  </article>;
}
