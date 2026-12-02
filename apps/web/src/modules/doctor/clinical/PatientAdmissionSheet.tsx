import { useEffect, useRef, useState, type ChangeEvent, type FormEvent } from 'react';
import { api, apiUrl, getSession } from '../../../services/api';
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

function SheetIcon({ kind, size = 16, className }: { kind: 'search' | 'save' | 'print' | 'form' | 'camera' | 'allergy' | 'pregnancy' | 'medication' | 'risk' | 'note'; size?: number; className?: string }) {
  return <svg className={className} width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" aria-hidden="true">
    {kind === 'search' ? <><circle cx="11" cy="11" r="6" /><path d="m16 16 5 5" /></> :
      kind === 'save' ? <path d="M5 3h12l2 2v16H5zM8 3v6h8V3M8 21v-7h8v7" /> :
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
    recordIdentifier: admission?.recordIdentifier ?? '', assignedDentistId: admission?.assignedDentistId ?? '',
    admissionDate: admission?.admissionDate ?? '', historicalFirstConsultationDate: admission?.historicalFirstConsultationDate ?? '',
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

export default function PatientAdmissionSheet({ patient, admission, latestReview, canEdit, canPrint, onSave, onMedical }: {
  patient: Context['patient']; appointment: Context['appointment']; admission: Context['admission']; latestReview: Context['latestReview'];
  canEdit: boolean; canPrint: boolean; onSave: (input: AdmissionSaveInput) => Promise<void>;
  onNext: () => void; onMedical: () => void; onOdontogram: () => void; onTreatments: () => void;
}) {
  const permissions = usePermissions();
  const [form, setForm] = useState(() => initialForm(patient, admission));
  const [medical, setMedical] = useState(() => reviewForm(latestReview));
  const [search, setSearch] = useState('');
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
  useEffect(() => { setError(''); setSaved(false); }, [patient.id]);
  useEffect(() => {
    let live = true;
    setOptionsError('');
    void api<{ doctors: { id: string; name: string }[] }>('/api/doctor/me/patients/admission-options')
      .then(value => { if (live) setDoctors(value.doctors ?? []); })
      .catch(e => { if (live) setOptionsError(e instanceof Error ? e.message : 'No se pudo cargar el catálogo de odontólogos.'); });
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
    consultationReason: form.consultationReason || null, recordIdentifier: form.recordIdentifier || null,
    assignedDentistId: form.assignedDentistId || null, admissionDate: form.admissionDate || null,
    historicalFirstConsultationDate: admission?.firstConsultationDateDerived || patient.firstConsultationDate ? admission?.historicalFirstConsultationDate ?? null : form.historicalFirstConsultationDate || null,
    expectedAdmissionUpdatedAt: admission?.updatedAt ?? null, medicalReview: unchanged ? null : persistedReview,
    status, draft: status === 'DRAFT',
    });
  };

  async function save(status: 'DRAFT' | 'COMPLETE'): Promise<boolean> {
    if (!canEdit || savingRef.current) return false;
    if (status === 'COMPLETE' && (!form.firstName.trim() || !form.lastName.trim())) {
      setError('Nombre y apellidos son obligatorios para completar la admisión.'); return false;
    }
    savingRef.current = true; setSaving(true); setError(''); setSaved(false);
    try { await onSave(payload(status)); setSaved(true); return true; }
    catch (e) { setError(e instanceof Error ? e.message : 'No se pudo guardar la ficha. Tus cambios se conservan.'); return false; }
    finally { savingRef.current = false; setSaving(false); }
  }
  function submitDraft(event: FormEvent) { event.preventDefault(); void save('DRAFT'); }
  async function next() { if (await save(form.status)) onMedical(); }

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
    return <fieldset className="admission-list-editor" id={`admission-${kind}`} tabIndex={-1} disabled={!canEdit || saving}>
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
  const firstConsultationDerived = admission?.firstConsultationDateDerived || !!patient.firstConsultationDate;
  const firstConsultationDate = firstConsultationDerived ? admission?.firstConsultationDate ?? patient.firstConsultationDate ?? '' : form.historicalFirstConsultationDate;
  const alerts = [
    { title: 'Alergias', value: savedAllergies.join(', ') || (latestReview?.noKnownAllergies ? 'Sin alergias conocidas' : 'No registrado'), id: 'admission-allergies' },
    { title: 'Embarazo', value: yesNo(admission?.pregnancyStatus), id: 'admission-pregnancy' },
    { title: 'Medicación actual', value: savedMedications.join(', ') || yesNo(admission?.currentMedication), id: 'admission-medications' },
    { title: 'Riesgo quirúrgico', value: yesNo(admission?.surgicalRisk), id: 'admission-surgical-risk' },
    { title: 'Notas importantes', value: savedNotes.length ? String(savedNotes.length) : 'No registrado', id: 'admission-important-notes' },
  ];

  return <article className="patient-admission-sheet" aria-labelledby="clinical-admission-title">
    <header className="patient-admission-toolbar">
      <form className="patient-admission-search" onSubmit={event => { event.preventDefault(); if (search.trim()) window.location.hash = `#/doctor/patients?q=${encodeURIComponent(search.trim())}`; }}>
        <span className="patient-admission-search-icon"><SheetIcon kind="search" size={18} /></span>
        <label><span className="sr-only">Buscar paciente por nombre, CI o expediente</span><input type="search" value={search} onChange={event => setSearch(event.target.value)} placeholder="Buscar paciente por nombre, CI o expediente…" maxLength={200} /></label>
      </form>
      <div className="patient-admission-toolbar-actions" aria-label="Acciones de la ficha">
        <span className="patient-admission-form-label"><SheetIcon kind="form" size={17} />Formulario digital</span>
        {canEdit && <button type="button" className="secondary" disabled={saving} onClick={() => void save('DRAFT')}><SheetIcon kind="save" />Guardar borrador</button>}
        {canPrint && <button type="button" className="secondary" onClick={() => window.print()}><SheetIcon kind="print" />Imprimir</button>}
        <button type="button" className="primary-action" disabled={saving || !canEdit} onClick={() => void next()}>Siguiente <span aria-hidden="true">→</span></button>
      </div>
    </header>
    <header className="patient-admission-page-header"><span className="patient-admission-page-icon"><SheetIcon kind="form" size={22} /></span>
      <div><h1 id="clinical-admission-title">Ficha del paciente / Admisión</h1><p>Registro inicial, datos personales y antecedentes de salud.</p></div>
    </header>
    {error && <p className="patient-admission-error" role="alert">{error}</p>}
    {saved && <p className="admission-save-status" role="status">Ficha guardada.</p>}
    <form className="patient-admission-layout" onSubmit={submitDraft} noValidate>
      <div className="patient-admission-top">
        <div className="patient-admission-left">
          <section className="patient-admission-card patient-admission-summary"><h3>Resumen del paciente</h3><div className="patient-admission-profile">
            <div className="patient-admission-avatar-wrap">{photoUrl ? <img className="patient-admission-avatar" src={photoUrl} alt={`Foto de ${fullName}`} /> : <span className="patient-admission-avatar" aria-hidden="true">{initials}</span>}
              {permissions('users.update') && <label className="patient-admission-camera" title="Cambiar foto"><SheetIcon kind="camera" size={12} /><span className="sr-only">Cambiar foto</span><input type="file" accept="image/png,image/jpeg,image/webp" disabled={!canEdit || saving} onChange={event => { const file = event.target.files?.[0]; event.target.value = ''; if (file) void uploadPhoto(file); }} /></label>}
            </div>
            <div className="patient-admission-summary-main"><strong>{fullName}</strong><dl>
              <div><dt>Documento</dt><dd>{form.documentNumber ? `${form.documentType === 'PASSPORT' ? 'Pasaporte' : form.documentType === 'CI' ? 'CI' : 'Documento'} ${form.documentNumber}` : 'No registrado'}</dd></div>
              <div><dt>Edad</dt><dd>{age === null ? 'No registrado' : `${age} años`}</dd></div><div><dt>Sexo</dt><dd>{genderLabel}</dd></div>
            </dl><div className="patient-admission-contact-summary"><span><b>Celular</b>{display(form.phone)}</span><span><b>Email</b>{display(form.email)}</span></div></div>
            <dl className="patient-admission-expediente"><div><dt>Expediente</dt><dd>{display(form.recordIdentifier)}</dd></div>
              <div><dt>Estado</dt><dd>{admission?.status === 'COMPLETE' ? 'Activo' : admission?.status === 'DRAFT' ? 'Borrador' : 'No registrado'}</dd></div>
              <div><dt>Odontólogo asignado</dt><dd>{display(doctors.find(x => x.id === form.assignedDentistId)?.name)}</dd></div>
              <div><dt>Fecha de admisión</dt><dd>{display(form.admissionDate)}</dd></div></dl>
          </div>{photoError && <p role="alert" className="patient-admission-error">{photoError}</p>}</section>

          <section className="patient-admission-card patient-admission-personal"><h3>Datos personales</h3><fieldset className="admission-editable-fields" disabled={!canEdit || saving}>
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

          <section className="patient-admission-card"><h3>Expediente</h3><fieldset className="admission-editable-fields" disabled={!canEdit || saving}>
            {optionsError && <p role="alert">{optionsError}</p>}
            <div className="admission-personal-row admission-personal-row--three">
              <label>Identificador del expediente<input value={form.recordIdentifier} onChange={setText('recordIdentifier')} maxLength={100} /></label>
              <label>Estado del expediente<select value={form.status} onChange={setText('status')}><option value="DRAFT">Borrador</option><option value="COMPLETE">Activo</option></select></label>
              <label>Odontólogo asignado<select value={form.assignedDentistId} onChange={setText('assignedDentistId')} disabled={!!optionsError}><option value="">No registrado</option>{doctors.map(x => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>
            </div>
            <div className="admission-personal-row admission-personal-row--three">
              <label>Fecha de admisión<input type="date" value={form.admissionDate} onChange={setText('admissionDate')} /></label>
              <label>Primera consulta<input type="date" value={firstConsultationDate} readOnly={firstConsultationDerived} onChange={setText('historicalFirstConsultationDate')} /></label>
            </div>
            <p className="muted">{firstConsultationDerived ? 'Primera consulta registrada en una cita completada.' : 'Sin consulta previa registrada: puede indicar una fecha histórica.'}</p>
          </fieldset></section>
        </div>

        <aside className="patient-admission-alerts"><h3>Alertas rápidas</h3><div className="patient-admission-alert-list">
          {alerts.map(({ title, value, id }) => <button type="button" key={id} aria-controls={id} aria-expanded={activeEditor === id} onClick={() => openEditor(id)}>
            <SheetIcon className="admission-alert-icon" kind={title === 'Alergias' ? 'allergy' : title === 'Embarazo' ? 'pregnancy' : title === 'Medicación actual' ? 'medication' : title === 'Riesgo quirúrgico' ? 'risk' : 'note'} />
            <strong>{title}</strong><span className={value === 'No registrado' ? 'admission-status admission-status--empty' : 'admission-status'}>{value}</span><b aria-hidden="true">›</b>
          </button>)}
        </div></aside>
      </div>

      <div className="patient-admission-bottom">
        <section className="patient-admission-card"><h3>Contacto de emergencia</h3><fieldset className="admission-editable-fields admission-two-fields" disabled={!canEdit || saving}>
          <label>Nombre del contacto<input value={form.emergencyContactName} onChange={setText('emergencyContactName')} maxLength={200} /></label>
          <label>Teléfono del contacto<input value={form.emergencyContactPhone} onChange={setText('emergencyContactPhone')} maxLength={30} type="tel" /></label>
        </fieldset></section>
        <section className="patient-admission-card"><h3>Antecedentes familiares</h3><label className="admission-editable-fields"><span className="sr-only">Antecedentes familiares</span><textarea className="admission-family-textarea" value={form.familyHistory} onChange={setText('familyHistory')} disabled={!canEdit || saving} maxLength={8000} placeholder="Registre enfermedades relevantes en la familia." /></label></section>
        <section className="patient-admission-card"><h3>Antecedentes personales patológicos</h3><div className="admission-boolean-list">
          <BooleanRow label="¿Ha tenido intervenciones quirúrgicas previas?" value={form.previousSurgery} onChange={setBool('previousSurgery')} disabled={!canEdit || saving} />
          <BooleanRow label="¿Toma tratamiento médico actualmente?" value={form.currentMedicalTreatment} onChange={setBool('currentMedicalTreatment')} disabled={!canEdit || saving} />
          <BooleanRow label="¿Toma medicamentos actualmente?" value={form.currentMedication} onChange={setBool('currentMedication')} disabled={!canEdit || saving} />
          <BooleanRow label="¿Ha tenido reacción inusual a la anestesia?" value={form.unusualAnesthesiaReaction} onChange={setBool('unusualAnesthesiaReaction')} disabled={!canEdit || saving} />
          <BooleanRow label="¿Presenta hemorragias tras heridas o exodoncias?" value={form.postInjuryBleeding} onChange={setBool('postInjuryBleeding')} disabled={!canEdit || saving} />
          <BooleanRow label="¿Tiene alergia a medicamentos?" value={form.drugAllergy} onChange={setBool('drugAllergy')} disabled={!canEdit || saving} />
          <BooleanRow label="¿Tiene desmayos frecuentes?" value={form.frequentFainting} onChange={setBool('frequentFainting')} disabled={!canEdit || saving} />
        </div></section>
        <section className="patient-admission-card admission-complementary"><h3>Datos complementarios</h3><div className="admission-complementary-grid admission-persistence-editors">
          {medicalList('allergies', 'Alergias activas')}{medicalList('conditions', 'Enfermedades activas')}{medicalList('medications', 'Medicamentos activos')}
          <fieldset className="admission-list-editor" disabled={!canEdit || saving}><legend>Alertas médicas</legend>
            {form.medicalAlerts.map((value, index) => <div className="admission-list-item" key={index}><label><span className="sr-only">Alerta médica {index + 1}</span><input value={value} maxLength={1000} onChange={event => { const value = event.target.value; setSaved(false); setForm(current => ({ ...current, medicalAlerts: current.medicalAlerts.map((x, i) => i === index ? value : x) })); }} /></label>
              <button type="button" className="secondary" aria-label={`Quitar alerta médica ${index + 1}`} onClick={() => { setSaved(false); setForm(current => ({ ...current, medicalAlerts: current.medicalAlerts.filter((_, i) => i !== index) })); }}>Quitar</button></div>)}
            {!form.medicalAlerts.length && <p className="muted">No registrado</p>}
            <button type="button" className="secondary" onClick={() => { setSaved(false); setForm(current => ({ ...current, medicalAlerts: [...current.medicalAlerts, ''] })); }}>Agregar alerta médica</button>
          </fieldset>
          <div className="admission-quick-editor" id="admission-pregnancy" tabIndex={-1}><BooleanRow label="Embarazo" value={form.pregnancyStatus} onChange={setBool('pregnancyStatus')} disabled={!canEdit || saving} /></div>
          <div className="admission-quick-editor" id="admission-surgical-risk" tabIndex={-1}><BooleanRow label="Riesgo quirúrgico" value={form.surgicalRisk} onChange={setBool('surgicalRisk')} disabled={!canEdit || saving} /></div>
          <label className="admission-important-notes" id="admission-important-notes" tabIndex={-1}>Notas importantes<textarea value={medical.notes ?? ''} maxLength={8000} disabled={!canEdit || saving} onChange={event => { const notes = event.target.value; setSaved(false); setMedical(current => ({ ...current, notes })); }} /></label>
          <label>Referido por<select value={form.referralKind} onChange={setText('referralKind')} disabled={!canEdit || saving}><option value="">No registrado</option><option value="SELF">Por cuenta propia</option><option value="PROFESSIONAL">Profesional</option></select></label>
          {form.referralKind === 'PROFESSIONAL' && <label>Profesional que refiere<select value={form.referredByDoctorId} onChange={setText('referredByDoctorId')} disabled={!canEdit || saving || !!optionsError}><option value="">Seleccionar profesional</option>{doctors.map(x => <option key={x.id} value={x.id}>{x.name}</option>)}</select></label>}
          {!form.referralKind && admission?.referredBy && <p className="muted">Referencia histórica: {admission.referredBy}</p>}
          <label className="admission-consultation">Motivo de consulta<textarea value={form.consultationReason} onChange={setText('consultationReason')} disabled={!canEdit || saving} maxLength={8000} /></label>
        </div></section>
      </div>
    </form>
  </article>;
}
