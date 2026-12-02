import { useClinicalDraft } from '../../../services/useClinicalDraft';
import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react';
import { api, apiUrl, ApiError, getSession } from '../../../services/api';
import { documentTypes, issuingCountries } from '../../../components/IdentityDocumentFields';
import { usePermissions } from '../../admin/shared';
import type { AdmissionSaveInput, Allergy, Condition, Context, Medication, ReviewInput } from './types';
import './patient-admission-sheet.css';

function display(value: unknown): string {
  return value == null || String(value).trim() === '' || String(value).trim().toUpperCase() === 'UNKNOWN'
    ? 'No registrado' : String(value);
}
const yesNo = (value: boolean | null | undefined) => value === true ? 'Sí' : value === false ? 'No' : 'No registrado';
const lines = (value: string | null | undefined) => (value ?? '').split(/\r?\n/).map(x => x.trim()).filter(Boolean);

function admissionError(error: unknown, operation: 'save' | 'doctors'): string {
  const saving = operation === 'save';
  const action = saving ? 'guardar la ficha' : 'cargar el catálogo de odontólogos';
  const recovery = saving ? 'Tus cambios se conservan. Vuelve a intentarlo; si continúa, solicita revisar el servicio y las migraciones de la ficha.'
    : 'Puedes seguir editando los demás datos. Vuelve a abrir la ficha para reintentar la carga.';
  if (error instanceof ApiError) {
    if (error.status === 401) return `Tu sesión venció. Inicia sesión de nuevo para ${action}.`;
    if (error.status === 403) return `No tienes permiso para ${action}. Solicita acceso al administrador.`;
    if (error.status === 404 || error.status === 405) return `El servicio para ${action} no está disponible. Solicita actualizar la API y aplicar las migraciones pendientes de la ficha. ${saving ? 'Tus cambios se conservan.' : 'Puedes seguir editando los demás datos.'}`;
    if (error.status >= 500) return `El servidor no pudo ${action}. ${recovery}`;
  }
  const message = error instanceof Error ? error.message.trim() : '';
  return message && message !== 'No se pudo completar la solicitud.' && message !== 'Failed to fetch'
    ? message : `No fue posible ${action}. ${recovery}`;
}

function SheetIcon({ kind, size = 16, className }: { kind: 'save' | 'print' | 'form' | 'camera' | 'allergy' | 'pregnancy' | 'medication' | 'risk' | 'note'; size?: number; className?: string }) {
  return <svg className={className} width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" aria-hidden="true">
    {kind === 'save' ? <path d="M5 3h12l2 2v16H5zM8 3v6h8V3M8 21v-7h8v7" /> :
      kind === 'print' ? <><path d="M6 9V3h12v6M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2M6 14h12v7H6z" /><path d="M18 12h.01" /></> :
      kind === 'camera' ? <><path d="M4 7h4l2-3h4l2 3h4v13H4z" /><circle cx="12" cy="13" r="4" /></> :
      kind === 'allergy' ? <><path d="M12 3 3 20h18Z" /><path d="M12 9v5m0 3h.01" /></> :
      kind === 'pregnancy' ? <><circle cx="12" cy="5" r="3" /><path d="M12 8c-4 4-4 9 0 13M12 11h5v5" /></> :
      kind === 'medication' ? <><rect x="8" y="3" width="8" height="18" rx="4" /><path d="M8 12h8" /></> :
      kind === 'risk' ? <path d="M12 3v18M3 12h18" /> :
      <><rect x="5" y="3" width="14" height="18" rx="2" /><path d="M9 7h6M9 11h6M9 15h4" /></>}
  </svg>;
}

export function admissionAge(birthDate: string, today = new Intl.DateTimeFormat('en-CA', {
  timeZone: 'America/La_Paz', year: 'numeric', month: '2-digit', day: '2-digit',
}).format(new Date())): number | null {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(birthDate) || birthDate > today) return null;
  const [year, month, day] = birthDate.split('-').map(Number);
  const [currentYear, currentMonth, currentDay] = today.split('-').map(Number);
  const date = new Date(Date.UTC(year, month - 1, day));
  if (date.getUTCFullYear() !== year || date.getUTCMonth() !== month - 1 || date.getUTCDate() !== day) return null;
  const anniversaryDay = month === 2 && day === 29 && new Date(Date.UTC(currentYear, 2, 0)).getUTCDate() === 28 ? 28 : day;
  return currentYear - year - (currentMonth < month || currentMonth === month && currentDay < anniversaryDay ? 1 : 0);
}

function initialForm(patient: Context['patient'], admission: Context['admission']) {
  return {
    firstName: patient.firstName ?? '', lastName: patient.lastName ?? '', birthDate: patient.birthDate ?? '',
    documentType: patient.documentType ?? '', documentNumber: patient.documentNumber ?? '', documentCountryCode: patient.documentCountryCode ?? '',
    gender: patient.gender ?? '', address: patient.address ?? '', phone: patient.phone ?? '', email: admission ? admission.contactEmail ?? '' : patient.email ?? '',
    emergencyContactName: patient.emergencyContactName ?? '', emergencyContactPhone: patient.emergencyContactPhone ?? '',
    bloodType: patient.bloodType ?? '', cityOrOrigin: admission?.cityOrOrigin ?? '', landline: admission?.landline ?? '',
    maritalStatus: admission?.maritalStatus ?? '', occupation: admission?.occupation ?? '', birthPlace: admission?.birthPlace ?? '',
    familyHistory: admission?.familyHistory ?? '', pregnancyStatus: admission?.pregnancyStatus ?? null as boolean | null,
    previousSurgery: admission?.previousSurgery ?? null as boolean | null, currentMedicalTreatment: admission?.currentMedicalTreatment ?? null as boolean | null,
    currentMedication: admission?.currentMedication ?? null as boolean | null, unusualAnesthesiaReaction: admission?.unusualAnesthesiaReaction ?? null as boolean | null,
    postInjuryBleeding: admission?.postInjuryBleeding ?? null as boolean | null, drugAllergy: admission?.drugAllergy ?? null as boolean | null,
    frequentFainting: admission?.frequentFainting ?? null as boolean | null, surgicalRisk: admission?.surgicalRisk ?? null as boolean | null,
    medicalAlerts: lines(admission?.medicalAlerts), consultationReason: admission?.consultationReason ?? '',
    assignedDentistId: admission?.assignedDentistId ?? '',
    referralKind: admission?.referralKind ?? '', referredByDoctorId: admission?.referredByDoctorId ?? '',
    status: admission?.status ?? 'DRAFT' as 'DRAFT' | 'COMPLETE',
  };
}

function reviewForm(review: Context['latestReview']): ReviewInput {
  return { noChanges: false, expectedReviewId: review?.id ?? null, noKnownAllergies: review?.noKnownAllergies ?? false,
    notes: review?.notes ?? null, allergies: review?.allergies.map(x => ({ ...x })) ?? [],
    conditions: review?.conditions.map(x => ({ ...x })) ?? [], medications: review?.medications.map(x => ({ ...x })) ?? [] };
}

function BooleanRow({ label, value, disabled, onChange }: {
  label: string; value: boolean | null; disabled: boolean; onChange: (value: boolean | null) => void;
}) {
  return <fieldset className="admission-boolean-row" disabled={disabled}><legend>{label}</legend>
    <div className="admission-yesno">
      <label><input type="radio" name={label} checked={value === true} onChange={() => onChange(true)} />Sí</label>
      <label><input type="radio" name={label} checked={value === false} onChange={() => onChange(false)} />No</label>
      <label><input type="radio" name={label} checked={value === null} onChange={() => onChange(null)} />No registrado</label>
    </div>
  </fieldset>;
}

type MedicalList = 'allergies' | 'conditions' | 'medications';
const medicalName = (item: Allergy | Condition | Medication) => 'name' in item ? item.name : 'conditionName' in item ? item.conditionName : item.medicationName;

function ConfirmAdmissionChanges({ saving, onCancel, onConfirm }: { saving: boolean; onCancel: () => void; onConfirm: () => void }) {
  const dialog = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const previous = document.activeElement as HTMLElement | null;
    dialog.current?.showModal();
    return () => { dialog.current?.close(); previous?.focus(); };
  }, []);
  return <dialog ref={dialog} className="admission-confirm-dialog" aria-labelledby="admission-confirm-title"
    onCancel={event => { event.preventDefault(); if (!saving) onCancel(); }}>
    <h2 id="admission-confirm-title">¿Estás seguro de que deseas guardar estos cambios?</h2>
    <div className="actions">
      <button type="button" className="secondary" disabled={saving} onClick={onCancel} autoFocus>No</button>
      <button type="button" className="primary-action" disabled={saving} onClick={onConfirm}>{saving ? 'Guardando…' : 'Sí'}</button>
    </div>
  </dialog>;
}

export default function PatientAdmissionSheet({ patient, admission, latestReview, canEdit, canPrint, onSave, onMedical }: {
  patient: Context['patient']; appointment: Context['appointment']; admission: Context['admission']; latestReview: Context['latestReview'];
  canEdit: boolean; canPrint: boolean; onSave: (input: AdmissionSaveInput) => Promise<void>;
  onNext: () => void; onMedical: () => void; onOdontogram: () => void; onTreatments: () => void;
}) {
  const permissions = usePermissions();
  const [form, setForm] = useState(() => initialForm(patient, admission));
  const [medical, setMedical] = useState(() => reviewForm(latestReview));
  const [editing, setEditing] = useState(false);
  const [confirmation, setConfirmation] = useState<{ advance: boolean } | null>(null);
  const [error, setError] = useState('');
  const [saved, setSaved] = useState(false);
  const [saving, setSaving] = useState(false);
  const savingRef = useRef(false);
  const [photoUrl, setPhotoUrl] = useState('');
  const uploadedPhoto = useRef('');
  const [photoError, setPhotoError] = useState('');
  const [doctors, setDoctors] = useState<{ id: string; name: string }[]>([]);
  const [optionsError, setOptionsError] = useState('');
  const [activeEditor, setActiveEditor] = useState('');

  useEffect(() => {
    setForm(initialForm(patient, admission)); setMedical(reviewForm(latestReview));
  }, [patient, admission, latestReview]);
  useEffect(() => { setError(''); setSaved(false); setEditing(false); setConfirmation(null); }, [patient.id]);
  useEffect(() => {
    let live = true;
    setOptionsError('');
    void api<{ doctors: { id: string; name: string }[] }>('/api/doctor/me/patients/admission-options')
      .then(value => { if (live) setDoctors(value.doctors ?? []); })
      .catch(e => { if (live) setOptionsError(admissionError(e, 'doctors')); });
    return () => { live = false; };
  }, [patient.id]);
  useEffect(() => {
    let live = true; let objectUrl = '';
    if (!permissions('users.view') || !patient.userId) { setPhotoUrl(''); return; }
    const controller = new AbortController();
    void fetch(apiUrl(`/api/admin/users/${patient.userId}/profile-photo/content`), {
      headers: { Authorization: `Bearer ${getSession()?.accessToken}` }, credentials: 'include', signal: controller.signal, cache: 'no-store',
    }).then(async response => {
      if (!response.ok) return;
      const blob = await response.blob(); if (!live) return;
      objectUrl = URL.createObjectURL(blob); setPhotoUrl(objectUrl);
    }).catch(() => undefined);
    return () => { live = false; controller.abort(); if (objectUrl) URL.revokeObjectURL(objectUrl); };
  }, [patient.userId, permissions]);
  useEffect(() => () => { if (uploadedPhoto.current) URL.revokeObjectURL(uploadedPhoto.current); }, []);

  const setText = (key: keyof typeof form) => (event: ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) => {
    setSaved(false); setForm(value => ({ ...value, [key]: event.target.value }));
  };
  const setBool = (key: keyof typeof form) => (value: boolean | null) => { setSaved(false); setForm(current => ({ ...current, [key]: value })); };

  const payload = (status: 'DRAFT' | 'COMPLETE'): AdmissionSaveInput => {
    const persistedReview = { ...medical,
      allergies: medical.allergies.filter(x => x.name.trim()),
      conditions: medical.conditions.filter(x => x.conditionName.trim()),
      medications: medical.medications.filter(x => x.medicationName.trim()),
    };
    const unchanged = JSON.stringify(persistedReview) === JSON.stringify(reviewForm(latestReview));
    return ({
    firstName: form.firstName.trim(), lastName: form.lastName.trim(), birthDate: form.birthDate || null,
    gender: form.gender || null, address: form.address || null, phone: form.phone || null, email: form.email || null,
    documentType: form.documentType || null, documentNumber: form.documentType ? form.documentNumber || null : null, updateIdentityDocument: true,
    documentCountryCode: form.documentType === 'CI' ? 'BO' : form.documentType === 'PASSPORT' ? form.documentCountryCode || null : null,
    emergencyContactName: form.emergencyContactName, emergencyContactPhone: form.emergencyContactPhone,
    bloodType: form.bloodType || 'UNKNOWN', notes: null, cityOrOrigin: form.cityOrOrigin || null, landline: form.landline || null,
    maritalStatus: form.maritalStatus || null, occupation: form.occupation || null, birthPlace: form.birthPlace || null,
    familyHistory: form.familyHistory || null, pregnancyStatus: form.pregnancyStatus, previousSurgery: form.previousSurgery,
    currentMedicalTreatment: form.currentMedicalTreatment, currentMedication: form.currentMedication,
    unusualAnesthesiaReaction: form.unusualAnesthesiaReaction, postInjuryBleeding: form.postInjuryBleeding,
    drugAllergy: form.drugAllergy, frequentFainting: form.frequentFainting, surgicalRisk: form.surgicalRisk,
    medicalAlerts: form.medicalAlerts.map(x => x.trim()).filter(Boolean).join('\n') || null,
    referredBy: null, referralKind: form.referralKind === 'SELF' || form.referralKind === 'PROFESSIONAL' ? form.referralKind : null,
    referredByDoctorId: form.referralKind === 'PROFESSIONAL' ? form.referredByDoctorId || null : null,
    consultationReason: form.consultationReason || null,
    assignedDentistId: form.assignedDentistId || null,
    expectedAdmissionUpdatedAt: admission?.updatedAt ?? null, medicalReview: unchanged ? null : persistedReview,
    status, draft: status === 'DRAFT',
    });
  };

  useClinicalDraft('admission', editing, async () => { throw new Error('Guarda o cancela los cambios de esta sección antes de cambiar de tratamiento o finalizar la consulta.'); });
  async function save(status: 'DRAFT' | 'COMPLETE'): Promise<boolean> {
    if (!canEdit || !editing || savingRef.current) return false;
    if (status === 'COMPLETE' && (!form.firstName.trim() || !form.lastName.trim())) {
      setError('Nombre y apellidos son obligatorios para completar la admisión.'); return false;
    }
    savingRef.current = true; setSaving(true); setError(''); setSaved(false);
    try { await onSave(payload(status)); setSaved(true); return true; }
    catch (e) { setError(admissionError(e, 'save')); return false; }
    finally { savingRef.current = false; setSaving(false); }
  }
  function requestSave(advance = false) {
    if (canEdit && editing && !savingRef.current) setConfirmation({ advance });
  }
  function submitChanges(event: FormEvent) { event.preventDefault(); requestSave(); }
  async function confirmChanges() {
    if (!confirmation) return;
    const advance = confirmation.advance;
    const success = await save(form.status);
    setConfirmation(null);
    if (success) { setEditing(false); if (advance) onMedical(); }
  }
  function next() { if (editing) requestSave(true); else if (canEdit) onMedical(); }

  async function uploadPhoto(file: File) {
    if (!permissions('users.update')) return;
    setPhotoError('');
    if (!['image/png', 'image/jpeg', 'image/webp'].includes(file.type) || file.size > 10 * 1024 * 1024) {
      setPhotoError('Selecciona PNG, JPEG o WebP de hasta 10 MB.'); return;
    }
    const body = new FormData(); body.append('file', file, file.name);
    try {
      await api(`/api/admin/users/${patient.userId}/profile-photo`, 'PUT', body);
      window.dispatchEvent(new Event('profile-photo-changed'));
      const response = await fetch(apiUrl(`/api/admin/users/${patient.userId}/profile-photo/content`), {
        headers: { Authorization: `Bearer ${getSession()?.accessToken}` }, credentials: 'include', cache: 'no-store',
      });
      if (response.ok) {
        const blob = await response.blob(); if (uploadedPhoto.current) URL.revokeObjectURL(uploadedPhoto.current);
        uploadedPhoto.current = URL.createObjectURL(blob); setPhotoUrl(uploadedPhoto.current);
      }
    } catch (e) { setPhotoError(e instanceof Error ? e.message : 'No se pudo guardar la foto.'); }
  }

  function editMedical(kind: MedicalList, index: number, value: string) {
    setSaved(false);
    setMedical(current => ({ ...current, noKnownAllergies: kind === 'allergies' ? false : current.noKnownAllergies,
      [kind]: current[kind].map((item, i) => i !== index ? item : { ...item,
        ...('name' in item ? { name: value } : 'conditionName' in item ? { conditionName: value } : { medicationName: value }) }) }));
  }
  function addMedical(kind: MedicalList) {
    const item = kind === 'allergies' ? { name: '', reaction: null, severity: null, isCurrentlyActive: true }
      : kind === 'conditions' ? { conditionName: '', details: null, isCurrentlyActive: true }
      : { medicationName: '', dose: null, frequency: null, reason: null, isCurrentlyActive: true };
    setSaved(false); setMedical(current => ({ ...current, [kind]: [...current[kind], item],
      noKnownAllergies: kind === 'allergies' ? false : current.noKnownAllergies }));
  }
  function removeMedical(kind: MedicalList, index: number) {
    setSaved(false); setMedical(current => ({ ...current, [kind]: current[kind].filter((_, i) => i !== index) }));
  }
  function medicalList(kind: MedicalList, title: string) {
    return <fieldset className="admission-list-editor" id={`admission-${kind}`} tabIndex={-1} disabled={!canEdit || !editing || saving}>
      <legend>{title}</legend>
      {medical[kind].map((item, index) => item.isCurrentlyActive ? <div className="admission-list-item" key={index}>
        <label><span className="sr-only">{title} {index + 1}</span><input value={medicalName(item)} maxLength={200}
          onChange={event => editMedical(kind, index, event.target.value)} /></label>
        <button type="button" className="secondary" aria-label={`Quitar ${title.toLocaleLowerCase('es')} ${index + 1}`} onClick={() => removeMedical(kind, index)}>Quitar</button>
      </div> : null)}
      {!medical[kind].some(x => x.isCurrentlyActive) && <p className="muted">No registrado</p>}
      <button type="button" className="secondary" onClick={() => addMedical(kind)}>Agregar {kind === 'allergies' ? 'alergia' : kind === 'conditions' ? 'enfermedad' : 'medicamento'}</button>
      {kind === 'allergies' && <label className="admission-checkbox"><input type="checkbox" checked={medical.noKnownAllergies} onChange={event => {
        const checked = event.target.checked; setSaved(false); setMedical(current => ({ ...current, noKnownAllergies: checked, allergies: checked ? [] : current.allergies }));
      }} />Sin alergias conocidas</label>}
    </fieldset>;
  }
  function openEditor(id: string) {
    setActiveEditor(id);
    const element = document.getElementById(id);
    element?.scrollIntoView?.({ block: 'nearest', behavior: 'auto' }); element?.focus();
  }

  const age = admissionAge(form.birthDate);
  const fullName = [form.firstName, form.lastName].filter(Boolean).join(' ').trim() || 'No registrado';
  const initials = [form.firstName, form.lastName].map(value => value.trim().charAt(0)).join('').toLocaleUpperCase('es') || 'P';
  const genderLabel = ['F', 'Femenino'].includes(form.gender) ? 'Femenino' : ['M', 'Masculino'].includes(form.gender) ? 'Masculino' : form.gender === 'OTHER' ? 'Otro' : 'No registrado';
  const savedAllergies = latestReview?.allergies.filter(x => x.isCurrentlyActive).map(x => x.name) ?? [];
  const savedMedications = latestReview?.medications.filter(x => x.isCurrentlyActive).map(x => x.medicationName) ?? [];
  const savedNotes = lines(latestReview?.notes);
  const recordIdentifier = admission?.recordIdentifier ?? '';
  const firstConsultationDate = patient.firstConsultationDate
    ?? (admission?.firstConsultationDateDerived ? admission.firstConsultationDate : null) ?? '';
  const alerts = [
    { title: 'Alergias', value: savedAllergies.join(', ') || (latestReview?.noKnownAllergies ? 'Sin alergias conocidas' : 'No registrado'), id: 'admission-allergies', tone: savedAllergies.length ? 'attention' : 'neutral' },
    { title: 'Embarazo', value: yesNo(admission?.pregnancyStatus), id: 'admission-pregnancy', tone: admission?.pregnancyStatus === true ? 'caution' : 'neutral' },
    { title: 'Medicación actual', value: savedMedications.join(', ') || yesNo(admission?.currentMedication), id: 'admission-medications', tone: savedMedications.length || admission?.currentMedication === true ? 'info' : 'neutral' },
    { title: 'Riesgo quirúrgico', value: yesNo(admission?.surgicalRisk), id: 'admission-surgical-risk', tone: admission?.surgicalRisk === true ? 'attention' : 'neutral' },
    { title: 'Notas importantes', value: savedNotes.length ? `${savedNotes.length} ${savedNotes.length === 1 ? 'nota registrada' : 'notas registradas'}` : 'No registrado', id: 'admission-important-notes', tone: savedNotes.length ? 'note' : 'neutral' },
  ];

  return <article className="patient-admission-sheet" aria-labelledby="clinical-admission-title">
    <header className="patient-admission-toolbar">
      <div className="patient-admission-toolbar-actions" aria-label="Acciones de la ficha">
        <span className="patient-admission-form-label"><SheetIcon kind="form" size={17} />Formulario digital</span>
        {canEdit && <button type="button" className="secondary" disabled={saving} onClick={() => {
          if (editing) requestSave(); else { setEditing(true); setSaved(false); }
        }}><SheetIcon kind="save" />{editing ? 'Guardar cambios' : 'Habilitar edición'}</button>}
        {canPrint && <button type="button" className="secondary" onClick={() => window.print()}><SheetIcon kind="print" />Imprimir</button>}
        <button type="button" className="primary-action" disabled={saving || !canEdit} onClick={() => void next()}>Siguiente <span aria-hidden="true">→</span></button>
      </div>
    </header>
    <header className="patient-admission-page-header"><span className="patient-admission-page-icon"><SheetIcon kind="form" size={22} /></span>
      <div><h1 id="clinical-admission-title">Ficha del paciente / Admisión</h1><p>Registro inicial, datos personales y antecedentes de salud.</p></div>
    </header>
    {error && <p className="patient-admission-error" role="alert">{error}</p>}
    {saved && <p className="admission-save-status" role="status">Ficha guardada.</p>}
    <form className="patient-admission-layout" onSubmit={submitChanges} noValidate>
      <div className="patient-admission-top">
        <div className="patient-admission-left">
          <section className="patient-admission-card patient-admission-summary"><h3>Resumen del paciente</h3><div className="patient-admission-profile">
            <div className="patient-admission-avatar-wrap">{photoUrl ? <img className="patient-admission-avatar" src={photoUrl} alt={`Foto de ${fullName}`} /> : <span className="patient-admission-avatar" aria-hidden="true">{initials}</span>}
              {permissions('users.update') && <label className="patient-admission-camera" title="Cambiar foto"><SheetIcon kind="camera" size={12} /><span className="sr-only">Cambiar foto</span><input type="file" accept="image/png,image/jpeg,image/webp" disabled={!canEdit || !editing || saving} onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) void uploadPhoto(file); }} /></label>}
            </div>
            <div className="patient-admission-summary-main"><strong>{fullName}</strong><dl>
              <div><dt>Documento</dt><dd>{form.documentNumber ? `${form.documentType === 'PASSPORT' ? 'Pasaporte' : form.documentType === 'CI' ? 'CI' : 'Documento'} ${form.documentNumber}` : 'No registrado'}</dd></div>
              <div><dt>Edad</dt><dd>{age === null ? 'No registrado' : `${age} años`}</dd></div><div><dt>Sexo</dt><dd>{genderLabel}</dd></div>
            </dl><div className="patient-admission-contact-summary"><span><b>Celular</b>{display(form.phone)}</span><span><b>Email</b>{display(form.email)}</span></div></div>
            <dl className="patient-admission-expediente"><div><dt>Expediente</dt><dd>{recordIdentifier || 'Se generará al guardar'}</dd></div>
              <div><dt>Estado</dt><dd>{admission?.status === 'COMPLETE' ? 'Activo' : admission?.status === 'DRAFT' ? 'Borrador' : 'No registrado'}</dd></div>
              <div><dt>Odontólogo asignado</dt><dd>{display(doctors.find(x => x.id === form.assignedDentistId)?.name)}</dd></div>
              <div><dt>Primera consulta</dt><dd>{display(firstConsultationDate)}</dd></div></dl>
          </div>{editing && permissions('users.update') && <p className="muted">La foto se guarda por separado al seleccionarla.</p>}
          {photoError && <p role="alert" className="patient-admission-error">{photoError}</p>}</section>

          <section className="patient-admission-card patient-admission-personal"><h3>Datos personales</h3><fieldset className="admission-editable-fields" disabled={!canEdit || !editing || saving}>
            <div className="admission-personal-grid">
              <div className="admission-personal-row admission-personal-row--three">
                <label>Nombres<input value={form.firstName} onChange={setText('firstName')} maxLength={100} autoComplete="given-name" /></label>
                <label>Apellidos<input value={form.lastName} onChange={setText('lastName')} maxLength={100} autoComplete="family-name" /></label>
                <label>Dirección<input value={form.address} onChange={setText('address')} maxLength={500} autoComplete="street-address" /></label>
              </div>
              <div className="admission-personal-row admission-personal-row--three">
                <label>Ciudad de residencia<input value={form.cityOrOrigin} onChange={setText('cityOrOrigin')} maxLength={200} /></label>
                <label>Ciudad natal<input value={form.birthPlace} onChange={setText('birthPlace')} maxLength={200} /></label>
                <label>Fecha de nacimiento<input type="date" value={form.birthDate} onChange={setText('birthDate')} /></label>
              </div>
              <div className="admission-personal-row admission-personal-row--four">
                <label>Teléfono fijo<input value={form.landline} onChange={setText('landline')} maxLength={30} type="tel" /></label>
                <label>Celular<input value={form.phone} onChange={setText('phone')} maxLength={30} type="tel" autoComplete="tel" /></label>
                <label>Edad<input value={age === null ? 'No registrado' : String(age)} readOnly /></label>
                <label>Sexo<select value={form.gender} onChange={setText('gender')}><option value="">No registrado</option><option value="F">Femenino</option><option value="M">Masculino</option><option value="OTHER">Otro</option>{['Femenino', 'Masculino'].includes(form.gender) && <option value={form.gender}>{form.gender}</option>}</select></label>
              </div>
              <div className="admission-personal-row admission-personal-row--three">
                <label>Tipo de documento<select value={form.documentType} onChange={event => {
                  const value = event.target.value; setSaved(false); setForm(current => ({ ...current, documentType: value,
                    documentNumber: value ? current.documentNumber : '', documentCountryCode: value === 'CI' ? 'BO' : value ? current.documentCountryCode : '' }));
                }}><option value="">No registrado</option>{documentTypes.map(x => <option key={x.value} value={x.value}>{x.label}</option>)}</select></label>
                <label>Número de documento<input type="text" value={form.documentNumber} onChange={setText('documentNumber')} maxLength={50} /></label>
                {form.documentType === 'PASSPORT' && <label>País emisor<select value={form.documentCountryCode} onChange={setText('documentCountryCode')}><option value="">No registrado</option>
                  {form.documentCountryCode && !issuingCountries.some(([code]) => code === form.documentCountryCode) && <option value={form.documentCountryCode}>{form.documentCountryCode}</option>}
                  {issuingCountries.map(([code, title]) => <option key={code} value={code}>{title}</option>)}</select></label>}
              </div>
              <div className="admission-personal-row admission-personal-row--three">
                <label>Estado civil<select value={form.maritalStatus} onChange={setText('maritalStatus')}><option value="">No registrado</option>{['Soltero/a', 'Casado/a', 'Divorciado/a', 'Viudo/a', 'Otro'].map(x => <option key={x}>{x}</option>)}</select></label>
                <label>Ocupación<input value={form.occupation} onChange={setText('occupation')} maxLength={200} /></label>
                <label>Correo electrónico<input type="email" value={form.email} onChange={setText('email')} maxLength={254} autoComplete="email" /></label>
              </div>
            </div>
          </fieldset></section>

          <section className="patient-admission-card"><h3>Expediente</h3><fieldset className="admission-editable-fields" disabled={!canEdit || !editing || saving}>
            {optionsError && <p role="alert">{optionsError}</p>}
            <div className="admission-personal-row admission-personal-row--three">
              <label>Identificador del expediente<input value={recordIdentifier} readOnly placeholder="Se generará al guardar" /></label>
              <label>Estado del expediente<select value={form.status} onChange={setText('status')}><option value="DRAFT">Borrador</option><option value="COMPLETE">Activo</option></select></label>
              <label>Odontólogo asignado<select value={form.assignedDentistId} onChange={setText('assignedDentistId')} disabled={!!optionsError}><option value="">No registrado</option>{doctors.map(x => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>
            </div>
            <div className="admission-personal-row admission-personal-row--three">
              <label>Primera consulta<input type="date" value={firstConsultationDate} readOnly /></label>
            </div>
            <p className="muted">{firstConsultationDate ? 'Fecha automática de la primera consulta registrada.' : 'Sin consultas registradas. La fecha aparecerá automáticamente después de la primera consulta.'}</p>
          </fieldset></section>
        </div>

        <aside className="patient-admission-alerts" aria-labelledby="admission-alerts-title"><header className="admission-alerts-heading"><SheetIcon kind="allergy" size={22}/><div><h3 id="admission-alerts-title">Alertas rápidas</h3><p>Información clínica esencial</p></div></header><div className="patient-admission-alert-list">
          {alerts.map(({ title, value, id, tone }) => <button type="button" key={id} className={`admission-alert-card admission-alert-card--${tone}`} aria-controls={id} aria-expanded={activeEditor === id} onClick={() => openEditor(id)}>
            <span className="admission-alert-symbol" aria-hidden="true"><SheetIcon className="admission-alert-icon" kind={title === 'Alergias' ? 'allergy' : title === 'Embarazo' ? 'pregnancy' : title === 'Medicación actual' ? 'medication' : title === 'Riesgo quirúrgico' ? 'risk' : 'note'} /></span>
            <span className="admission-alert-copy"><strong>{title}</strong><span className={value === 'No registrado' ? 'admission-status admission-status--empty' : 'admission-status'}>{value}</span></span><b className="admission-alert-chevron" aria-hidden="true">›</b>
          </button>)}
        </div></aside>
      </div>

      <div className="patient-admission-bottom">
        <section className="patient-admission-card"><h3>Contacto de emergencia</h3><fieldset className="admission-editable-fields admission-two-fields" disabled={!canEdit || !editing || saving}>
          <label>Nombre del contacto<input value={form.emergencyContactName} onChange={setText('emergencyContactName')} maxLength={200} /></label>
          <label>Teléfono del contacto<input value={form.emergencyContactPhone} onChange={setText('emergencyContactPhone')} maxLength={30} type="tel" /></label>
        </fieldset></section>
        <section className="patient-admission-card"><h3>Antecedentes familiares</h3><label className="admission-editable-fields"><span className="sr-only">Antecedentes familiares</span><textarea className="admission-family-textarea" value={form.familyHistory} onChange={setText('familyHistory')} disabled={!canEdit || !editing || saving} maxLength={8000} placeholder="Registre enfermedades relevantes en la familia." /></label></section>
        <section className="patient-admission-card"><h3>Antecedentes personales patológicos</h3><div className="admission-boolean-list">
          <BooleanRow label="¿Ha tenido intervenciones quirúrgicas previas?" value={form.previousSurgery} onChange={setBool('previousSurgery')} disabled={!canEdit || !editing || saving} />
          <BooleanRow label="¿Toma tratamiento médico actualmente?" value={form.currentMedicalTreatment} onChange={setBool('currentMedicalTreatment')} disabled={!canEdit || !editing || saving} />
          <BooleanRow label="¿Toma medicamentos actualmente?" value={form.currentMedication} onChange={setBool('currentMedication')} disabled={!canEdit || !editing || saving} />
          <BooleanRow label="¿Ha tenido reacción inusual a la anestesia?" value={form.unusualAnesthesiaReaction} onChange={setBool('unusualAnesthesiaReaction')} disabled={!canEdit || !editing || saving} />
          <BooleanRow label="¿Presenta hemorragias tras heridas o exodoncias?" value={form.postInjuryBleeding} onChange={setBool('postInjuryBleeding')} disabled={!canEdit || !editing || saving} />
          <BooleanRow label="¿Tiene alergia a medicamentos?" value={form.drugAllergy} onChange={setBool('drugAllergy')} disabled={!canEdit || !editing || saving} />
          <BooleanRow label="¿Tiene desmayos frecuentes?" value={form.frequentFainting} onChange={setBool('frequentFainting')} disabled={!canEdit || !editing || saving} />
        </div></section>
        <section className="patient-admission-card admission-complementary"><h3>Datos complementarios</h3><div className="admission-complementary-grid admission-persistence-editors">
          {medicalList('allergies', 'Alergias activas')}{medicalList('conditions', 'Enfermedades activas')}{medicalList('medications', 'Medicamentos activos')}
          <fieldset className="admission-list-editor" disabled={!canEdit || !editing || saving}><legend>Alertas médicas</legend>
            {form.medicalAlerts.map((value, index) => <div className="admission-list-item" key={index}><label><span className="sr-only">Alerta médica {index + 1}</span><input value={value} maxLength={1000} onChange={event => { const value = event.target.value; setSaved(false); setForm(current => ({ ...current, medicalAlerts: current.medicalAlerts.map((x, i) => i === index ? value : x) })); }} /></label>
              <button type="button" className="secondary" aria-label={`Quitar alerta médica ${index + 1}`} onClick={() => { setSaved(false); setForm(current => ({ ...current, medicalAlerts: current.medicalAlerts.filter((_, i) => i !== index) })); }}>Quitar</button></div>)}
            {!form.medicalAlerts.length && <p className="muted">No registrado</p>}
            <button type="button" className="secondary" onClick={() => { setSaved(false); setForm(current => ({ ...current, medicalAlerts: [...current.medicalAlerts, ''] })); }}>Agregar alerta médica</button>
          </fieldset>
          <div className="admission-quick-editor" id="admission-pregnancy" tabIndex={-1}><BooleanRow label="Embarazo" value={form.pregnancyStatus} onChange={setBool('pregnancyStatus')} disabled={!canEdit || !editing || saving} /></div>
          <div className="admission-quick-editor" id="admission-surgical-risk" tabIndex={-1}><BooleanRow label="Riesgo quirúrgico" value={form.surgicalRisk} onChange={setBool('surgicalRisk')} disabled={!canEdit || !editing || saving} /></div>
          <label className="admission-important-notes" id="admission-important-notes" tabIndex={-1}>Notas importantes<textarea value={medical.notes ?? ''} maxLength={8000} disabled={!canEdit || !editing || saving} onChange={event => { const notes = event.target.value; setSaved(false); setMedical(current => ({ ...current, notes })); }} /></label>
          <label>Referido por<select value={form.referralKind} onChange={setText('referralKind')} disabled={!canEdit || !editing || saving}><option value="">No registrado</option><option value="SELF">Por cuenta propia</option><option value="PROFESSIONAL">Profesional</option></select></label>
          {form.referralKind === 'PROFESSIONAL' && <label>Profesional que refiere<select value={form.referredByDoctorId} onChange={setText('referredByDoctorId')} disabled={!canEdit || !editing || saving || !!optionsError}><option value="">Seleccionar profesional</option>{doctors.map(x => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>}
          {!form.referralKind && admission?.referredBy && <p className="muted">Referencia histórica: {admission.referredBy}</p>}
          <label className="admission-consultation">Motivo de consulta<textarea value={form.consultationReason} onChange={setText('consultationReason')} disabled={!canEdit || !editing || saving} maxLength={8000} /></label>
        </div></section>
      </div>
    </form>
    {confirmation && <ConfirmAdmissionChanges saving={saving} onCancel={() => setConfirmation(null)} onConfirm={() => void confirmChanges()} />}
  </article>;
}
