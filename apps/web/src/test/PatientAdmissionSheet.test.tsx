import { useState } from 'react';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PatientAdmissionSheet, { admissionAge } from '../modules/doctor/clinical/PatientAdmissionSheet';
import type { Admission, AdmissionSaveInput, Context } from '../modules/doctor/clinical/types';
import { ApiError, getSession, setSession } from '../services/api';

vi.mock('../modules/auth/AuthProvider', () => ({ useAuth: () => ({ session: getSession(), loading: false }) }));

const blankAdmission: Admission = {
  id: 'admission', patientProfileId: 'patient', cityOrOrigin: null, officeAddress: 'Dirección histórica', officePhone: '111111',
  maritalStatus: null, occupation: null, birthPlace: null, familyHistory: null, pregnancyStatus: null,
  previousSurgery: null, currentMedicalTreatment: null, currentMedication: null, unusualAnesthesiaReaction: null,
  postInjuryBleeding: null, drugAllergy: null, frequentFainting: null, surgicalRisk: null, medicalAlerts: null,
  referredBy: null, consultationReason: null, status: 'DRAFT', draft: true, updatedAt: '2026-12-01T12:00:00Z',
  completedAt: null, updatedByUserId: 'doctor', contactEmail: null,
};
let stored: Context;
let inputs: AdmissionSaveInput[];
let failure = false;
let saveError: Error | null = null;
const advance = vi.fn();

function Harness({ canEdit = true }: { canEdit?: boolean }) {
  const [context, setContext] = useState(() => structuredClone(stored));
  async function save(input: AdmissionSaveInput) {
    if (saveError) throw saveError;
    if (failure) throw new Error('No se pudo guardar. Vuelve a intentarlo.');
    inputs.push(structuredClone(input));
    stored = {
      ...stored,
      patient: { ...stored.patient, firstName: input.firstName, lastName: input.lastName,
        birthDate: input.birthDate, gender: input.gender, address: input.address, phone: input.phone,
        emergencyContactName: input.emergencyContactName, emergencyContactPhone: input.emergencyContactPhone,
        documentType: input.documentType, documentNumber: input.documentNumber, documentCountryCode: input.documentCountryCode },
      admission: { ...blankAdmission, ...stored.admission, ...input, id: 'admission', patientProfileId: 'patient',
        recordIdentifier: stored.admission?.recordIdentifier ?? 'HC-000001',
        contactEmail: input.email, medicalAlerts: input.medicalAlerts, updatedAt: new Date().toISOString() },
      latestReview: input.medicalReview ? { ...input.medicalReview, id: 'saved-review', stateReviewId: null, reviewedAt: new Date().toISOString() } : stored.latestReview,
    };
    setContext(structuredClone(stored));
  }
  return <PatientAdmissionSheet {...context} admission={context.admission} canEdit={canEdit} canPrint onSave={save} onMedical={advance}
    onNext={advance} onOdontogram={vi.fn()} onTreatments={vi.fn()} />;
}

beforeEach(() => {
  HTMLDialogElement.prototype.showModal = function () { this.setAttribute('open', ''); };
  HTMLDialogElement.prototype.close = function () { this.removeAttribute('open'); };
  stored = {
    patient: { id: 'patient', firstName: 'Ana María', lastName: 'Prueba Pérez', age: 99, birthDate: null,
      phone: '70000000', email: 'contacto@example.test', documentType: 'CI', documentNumber: '0012345', documentCountryCode: 'BO' },
    appointment: { id: 'appointment', date: '2026-12-01', startTime: '09:00', endTime: '09:30', reason: null, center: 'Clínica', status: 'COMPLETED' },
    encounter: null, episodes: [], latestReview: null, plan: null, admission: null,
  };
  inputs = []; failure = false; saveError = null; advance.mockClear();
  setSession({ accessToken: 'synthetic-test-token', expiresAt: '2099-01-01', user: { id: 'doctor', firstName: 'Profesional', lastName: 'Prueba',
    email: 'doctor@example.test', roles: ['DOCTOR'], permissions: ['clinical_history.view', 'clinical_history.update'] } });
  vi.stubGlobal('fetch', vi.fn(async () => new Response(JSON.stringify({ doctors: [{ id: 'dentist', name: 'Profesional Prueba' }] }))));
});
afterEach(() => { cleanup(); setSession(null); vi.unstubAllGlobals(); });

const change = (label: string, value: string) => fireEvent.change(screen.getByLabelText(label, { exact: true }), { target: { value } });
const renderEditable = () => { const view = render(<Harness />); fireEvent.click(screen.getByRole('button', { name: 'Habilitar edición' })); return view; };
const saveChanges = async () => { await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' })); await userEvent.click(screen.getByRole('button', { name: 'Sí' })); await screen.findByRole('status'); };

it('starts locked without patient search and saves only after confirmation, then locks again', async () => {
  const view = render(<Harness />);
  expect(screen.queryByRole('searchbox')).toBeNull();
  expect(screen.queryByRole('button', { name: 'Guardar borrador' })).toBeNull();
  expect(screen.getByLabelText('Dirección').matches(':disabled')).toBe(true);
  await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' }));
  expect(screen.getByLabelText('Dirección').matches(':disabled')).toBe(false);
  change('Dirección', 'Dirección confirmada');
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  const dialog = screen.getByRole('dialog', { name: '¿Estás seguro de que deseas guardar estos cambios?' });
  expect(inputs).toHaveLength(0);
  await userEvent.click(within(dialog).getByRole('button', { name: 'No' }));
  expect(inputs).toHaveLength(0);
  expect(screen.queryByRole('dialog')).toBeNull();
  expect((screen.getByLabelText('Dirección') as HTMLInputElement).value).toBe('Dirección confirmada');
  await saveChanges();
  expect(inputs).toHaveLength(1);
  expect(inputs[0].address).toBe('Dirección confirmada');
  expect(screen.getByLabelText('Dirección').matches(':disabled')).toBe(true);
  expect(screen.getByRole('button', { name: 'Habilitar edición' })).toBeTruthy();
  view.unmount(); render(<Harness />);
  expect((screen.getByLabelText('Dirección') as HTMLInputElement).value).toBe('Dirección confirmada');
  expect(screen.getByLabelText('Dirección').matches(':disabled')).toBe(true);
});

it('preserves editing and input when a confirmed save fails', async () => {
  renderEditable(); failure = true;
  change('Dirección', 'Entrada sin perder');
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  await userEvent.click(screen.getByRole('button', { name: 'Sí' }));
  expect(await screen.findByRole('alert')).toHaveProperty('textContent', 'No se pudo guardar. Vuelve a intentarlo.');
  expect(screen.getByLabelText('Dirección').matches(':disabled')).toBe(false);
  expect((screen.getByLabelText('Dirección') as HTMLInputElement).value).toBe('Entrada sin perder');
  expect(screen.getByRole('button', { name: 'Guardar cambios' })).toBeTruthy();
  failure = false; await saveChanges(); expect(inputs).toHaveLength(1);
});

it('opens confirmation on form submit and does not write when leaving a locked sheet', async () => {
  render(<Harness />);
  await userEvent.click(screen.getByRole('button', { name: 'Siguiente' }));
  expect(advance).toHaveBeenCalledTimes(1); expect(inputs).toHaveLength(0);
  await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' }));
  fireEvent.submit(screen.getByLabelText('Dirección').closest('form')!);
  expect(screen.getByRole('dialog')).toBeTruthy(); expect(inputs).toHaveLength(0);
  fireEvent(screen.getByRole('dialog'), new Event('cancel', { cancelable: true }));
  expect(screen.queryByRole('dialog')).toBeNull(); expect(inputs).toHaveLength(0);
});

it('prevents duplicate saves and keeps the sheet locked while saving', async () => {
  let finish!: () => void;
  const onSave = vi.fn(() => new Promise<void>(resolve => { finish = resolve; }));
  render(<PatientAdmissionSheet {...stored} admission={stored.admission} canEdit canPrint onSave={onSave} onMedical={advance}
    onNext={advance} onOdontogram={vi.fn()} onTreatments={vi.fn()} />);
  await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' }));
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  const confirm = screen.getByRole('button', { name: 'Sí' });
  fireEvent.click(confirm); fireEvent.click(confirm);
  expect(onSave).toHaveBeenCalledTimes(1);
  expect(screen.getByLabelText('Dirección').matches(':disabled')).toBe(true);
  expect(screen.getByRole('button', { name: 'No' }).matches(':disabled')).toBe(true);
  finish();
  await screen.findByRole('button', { name: 'Habilitar edición' });
  expect(screen.queryByRole('dialog')).toBeNull();
});

it('closes confirmation and locks the form when switching patients', async () => {
  const props = { ...stored, admission: stored.admission, canEdit: true, canPrint: true, onSave: vi.fn(), onMedical: advance,
    onNext: advance, onOdontogram: vi.fn(), onTreatments: vi.fn() };
  const view = render(<PatientAdmissionSheet {...props} />);
  await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' }));
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  view.rerender(<PatientAdmissionSheet {...props} patient={{ ...stored.patient, id: 'another-patient', firstName: 'Otra' }} />);
  expect(screen.queryByRole('dialog')).toBeNull();
  expect(screen.getByRole('button', { name: 'Habilitar edición' })).toBeTruthy();
  expect(screen.getByLabelText('Nombres').matches(':disabled')).toBe(true);
  expect(props.onSave).not.toHaveBeenCalled();
});

it.each([
  ['2000-12-02', '2026-12-01', 25], ['2000-12-01', '2026-12-01', 26], ['2000-12-01', '2026-11-30', 25],
  ['2000-02-29', '2025-02-28', 25], ['2000-02-29', '2025-02-27', 24], ['', '2026-12-01', null],
  ['2027-01-01', '2026-12-01', null], ['2001-02-29', '2026-12-01', null],
])('calculates completed age from date only: %s at %s', (birth, today, expected) => {
  expect(admissionAge(birth, today)).toBe(expected);
});

it('recalculates read-only age and document summary without using stale patient.age', () => {
  renderEditable();
  expect((screen.getByLabelText('Edad') as HTMLInputElement).value).toBe('No registrado');
  change('Fecha de nacimiento', '2000-01-01');
  expect((screen.getByLabelText('Edad') as HTMLInputElement).readOnly).toBe(true);
  expect((screen.getByLabelText('Edad') as HTMLInputElement).value).toBe(String(admissionAge('2000-01-01')));
  const summary = screen.getByRole('heading', { name: 'Resumen del paciente' }).closest('section')!;
  expect(summary.textContent).toContain(`${admissionAge('2000-01-01')} años`);
  change('Tipo de documento', 'PASSPORT'); change('Número de documento', '000AB123');
  expect(summary.textContent).toContain('Pasaporte 000AB123');
  expect(screen.queryByLabelText('Dirección de oficina')).toBeNull();
  expect(screen.queryByLabelText('Teléfono de oficina')).toBeNull();
});

it('persists incomplete draft and all personal/contact/record fields then reloads them', async () => {
  const view = renderEditable();
  await screen.findByRole('option', { name: 'Profesional Prueba' });
  change('Apellidos', ''); change('Dirección', 'Calle sintética 12'); change('Ciudad de residencia', 'La Paz'); change('Ciudad natal', 'Potosí');
  change('Teléfono fijo', '2222222'); change('Celular', '71111111'); change('Correo electrónico', 'nuevo@example.test');
  change('Estado civil', 'Otro'); change('Ocupación', 'Profesional'); change('Sexo', 'OTHER');
  change('Odontólogo asignado', 'dentist');
  change('Nombre del contacto', 'Contacto sintético'); change('Teléfono del contacto', '72222222');
  change('Antecedentes familiares', 'Antecedente familiar de prueba');
  const surgery = screen.getByRole('group', { name: '¿Ha tenido intervenciones quirúrgicas previas?' });
  await userEvent.click(within(surgery).getByLabelText('No', { exact: true }));
  await saveChanges();
  expect(inputs[0]).toMatchObject({ lastName: '', birthDate: null, cityOrOrigin: 'La Paz', birthPlace: 'Potosí', landline: '2222222',
    status: 'DRAFT', draft: true, previousSurgery: false, frequentFainting: null });
  expect(inputs[0]).not.toHaveProperty('age'); expect(inputs[0]).not.toHaveProperty('officeAddress');
  expect(inputs[0]).not.toHaveProperty('admissionDate'); expect(inputs[0]).not.toHaveProperty('historicalFirstConsultationDate');
  expect(inputs[0]).not.toHaveProperty('recordIdentifier');
  view.unmount(); renderEditable();
  expect((screen.getByLabelText('Ciudad de residencia') as HTMLInputElement).value).toBe('La Paz');
  expect((screen.getByLabelText('Ciudad natal') as HTMLInputElement).value).toBe('Potosí');
  expect((screen.getByLabelText('Teléfono fijo') as HTMLInputElement).value).toBe('2222222');
  expect((screen.getByLabelText('Correo electrónico') as HTMLInputElement).value).toBe('nuevo@example.test');
  expect((screen.getByLabelText('Fecha de nacimiento') as HTMLInputElement).value).toBe('');
  expect((screen.getByLabelText('Identificador del expediente') as HTMLInputElement).value).toBe('HC-000001');
  expect((screen.getByLabelText('Identificador del expediente') as HTMLInputElement).readOnly).toBe(true);
  expect(screen.queryByLabelText('Fecha de admisión')).toBeNull();
  expect((within(screen.getByRole('group', { name: '¿Ha tenido intervenciones quirúrgicas previas?' })).getByLabelText('No', { exact: true }) as HTMLInputElement).checked).toBe(true);
});

it('adds, edits, removes and reloads medical lists without conflating notes and medical alerts', async () => {
  let view = renderEditable();
  await userEvent.click(screen.getByRole('button', { name: 'Agregar alergia' })); change('Alergias activas 1', 'Penicilina');
  await userEvent.click(screen.getByRole('button', { name: 'Agregar enfermedad' })); change('Enfermedades activas 1', 'Asma');
  await userEvent.click(screen.getByRole('button', { name: 'Agregar medicamento' })); change('Medicamentos activos 1', 'Tratamiento sintético');
  await userEvent.click(screen.getByRole('button', { name: 'Agregar alerta médica' })); change('Alerta médica 1', 'Alerta clínica sintética');
  change('Notas importantes', 'Primera nota\nSegunda nota');
  await saveChanges();
  expect(inputs[0].medicalReview?.allergies[0].name).toBe('Penicilina');
  expect(inputs[0].medicalAlerts).toBe('Alerta clínica sintética');
  expect(inputs[0].medicalReview?.notes).toBe('Primera nota\nSegunda nota');
  expect(screen.getByRole('button', { name: /Notas importantes/ }).textContent).toContain('2');
  await userEvent.click(screen.getByRole('button', { name: /Alergias\s+Penicilina/ }));
  expect(document.activeElement?.id).toBe('admission-allergies');
  view.unmount(); view = renderEditable();
  expect((screen.getByLabelText('Medicamentos activos 1') as HTMLInputElement).value).toBe('Tratamiento sintético');
  change('Enfermedades activas 1', 'Asma actualizada');
  await userEvent.click(screen.getByRole('button', { name: 'Quitar alergias activas 1' }));
  await userEvent.click(screen.getByRole('button', { name: 'Quitar medicamentos activos 1' }));
  await userEvent.click(screen.getByRole('button', { name: 'Quitar alerta médica 1' }));
  await saveChanges(); view.unmount(); renderEditable();
  expect(screen.queryByLabelText('Alergias activas 1')).toBeNull(); expect(screen.queryByLabelText('Medicamentos activos 1')).toBeNull();
  expect(screen.queryByLabelText('Alerta médica 1')).toBeNull();
  expect((screen.getByLabelText('Enfermedades activas 1') as HTMLInputElement).value).toBe('Asma actualizada');
});

it('hides inactive medical records but preserves them when editing active ones', async () => {
  stored.latestReview = { id: 'review', stateReviewId: null, reviewedAt: '2026-12-01T12:00:00Z', noKnownAllergies: false, notes: null,
    allergies: [{ name: 'Activa', reaction: 'Reacción previa', severity: null, isCurrentlyActive: true }, { name: 'Inactiva', reaction: null, severity: null, isCurrentlyActive: false }], conditions: [], medications: [] };
  renderEditable(); expect(screen.queryByDisplayValue('Inactiva')).toBeNull();
  change('Alergias activas 1', 'Activa editada'); await saveChanges();
  expect(inputs[0].medicalReview?.allergies).toEqual([{ name: 'Activa editada', reaction: 'Reacción previa', severity: null, isCurrentlyActive: true }, { name: 'Inactiva', reaction: null, severity: null, isCurrentlyActive: false }]);
});

it('displays the automatic first consultation without resubmitting legacy historical data', async () => {
  stored.admission = { ...blankAdmission, historicalFirstConsultationDate: '2025-12-01', firstConsultationDate: '2026-01-10', firstConsultationDateDerived: true };
  renderEditable();
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).value).toBe('2026-01-10');
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).readOnly).toBe(true);
  await saveChanges(); expect(inputs[0]).not.toHaveProperty('historicalFirstConsultationDate');
  expect(stored.admission?.historicalFirstConsultationDate).toBe('2025-12-01');
});

it('keeps missing first consultation missing and does not offer admission date or a manual record number', () => {
  stored.admission = { ...blankAdmission, historicalFirstConsultationDate: '2025-12-01',
    firstConsultationDate: '2025-12-01', firstConsultationDateDerived: false };
  renderEditable();
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).value).toBe('');
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).readOnly).toBe(true);
  expect((screen.getByLabelText('Identificador del expediente') as HTMLInputElement).readOnly).toBe(true);
  expect(screen.queryByLabelText('Fecha de admisión')).toBeNull();
  expect(screen.queryByText('Fecha de admisión')).toBeNull();
  expect(screen.getByText(/La fecha aparecerá automáticamente/)).toBeTruthy();
});

it('replaces generic save errors with recovery guidance while preserving the entered values', async () => {
  saveError = new ApiError(500, 'No se pudo completar la solicitud.'); renderEditable();
  change('Dirección', 'Entrada recuperable');
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  await userEvent.click(screen.getByRole('button', { name: 'Sí' }));
  const alert = await screen.findByRole('alert');
  expect(alert.textContent).toContain('El servidor no pudo guardar la ficha.');
  expect(alert.textContent).toContain('Tus cambios se conservan.');
  expect(alert.textContent).not.toContain('No se pudo completar la solicitud.');
  expect((screen.getByLabelText('Dirección') as HTMLInputElement).value).toBe('Entrada recuperable');
  expect(screen.getByRole('button', { name: 'Guardar cambios' })).toBeTruthy();
});

it('explains catalog failure without clearing a previously assigned dentist', async () => {
  stored.admission = { ...blankAdmission, assignedDentistId: 'dentist' };
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({}, { status: 500 })));
  renderEditable();
  const alert = await screen.findByRole('alert');
  expect(alert.textContent).toContain('El servidor no pudo cargar el catálogo de odontólogos.');
  expect(alert.textContent).not.toContain('No se pudo completar la solicitud.');
  await saveChanges(); expect(inputs[0].assignedDentistId).toBe('dentist');
});

it('uses completed appointment date even before the first admission exists', () => {
  stored.patient.firstConsultationDate = '2026-01-10'; renderEditable();
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).value).toBe('2026-01-10');
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).readOnly).toBe(true);
});

it('clears all document fields explicitly and keeps missing contact email missing', async () => {
  stored.admission = { ...blankAdmission, contactEmail: null }; const view = renderEditable();
  expect((screen.getByLabelText('Correo electrónico') as HTMLInputElement).value).toBe('');
  change('Tipo de documento', ''); await saveChanges();
  expect(inputs[0]).toMatchObject({ documentType: null, documentNumber: null, documentCountryCode: null, updateIdentityDocument: true });
  view.unmount(); renderEditable(); expect((screen.getByLabelText('Número de documento') as HTMLInputElement).value).toBe('');
});

it('distinguishes self referral from missing and links a selected professional', async () => {
  renderEditable(); await screen.findByRole('option', { name: 'Profesional Prueba' });
  change('Referido por', 'SELF'); await saveChanges(); expect(inputs[0]).toMatchObject({ referralKind: 'SELF', referredByDoctorId: null });
  await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' }));
  change('Referido por', 'PROFESSIONAL'); change('Profesional que refiere', 'dentist'); await saveChanges();
  expect(inputs[1]).toMatchObject({ referralKind: 'PROFESSIONAL', referredByDoctorId: 'dentist' });
  await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' }));
  change('Referido por', ''); await saveChanges(); expect(inputs[2]).toMatchObject({ referralKind: null, referredByDoctorId: null });
});

it('preserves entered values and blocks next on save failure, then advances after successful save', async () => {
  renderEditable(); change('Dirección', 'Entrada que debe conservarse'); failure = true;
  await userEvent.click(screen.getByRole('button', { name: 'Siguiente' }));
  await userEvent.click(screen.getByRole('button', { name: 'Sí' }));
  expect(await screen.findByRole('alert')).toHaveProperty('textContent', 'No se pudo guardar. Vuelve a intentarlo.');
  expect((screen.getByLabelText('Dirección') as HTMLInputElement).value).toBe('Entrada que debe conservarse'); expect(advance).not.toHaveBeenCalled();
  failure = false; change('Estado del expediente', 'COMPLETE'); await userEvent.click(screen.getByRole('button', { name: 'Siguiente' }));
  await userEvent.click(screen.getByRole('button', { name: 'Sí' }));
  await waitFor(() => expect(advance).toHaveBeenCalledTimes(1)); expect(inputs[0]).toMatchObject({ status: 'COMPLETE', draft: false });
});

it('does not submit a duplicate medical review when only personal data changed', async () => {
  stored.latestReview = { id: 'review', stateReviewId: null, reviewedAt: '2026-12-01T12:00:00Z', noKnownAllergies: false,
    notes: 'Nota guardada', allergies: [], conditions: [], medications: [] };
  renderEditable(); change('Dirección', 'Solo cambia dirección'); await saveChanges(); expect(inputs[0].medicalReview).toBeNull();
});

it('does not offer saving or next without write permission', () => {
  render(<Harness canEdit={false} />);
  expect(screen.queryByRole('button', { name: 'Habilitar edición' })).toBeNull();
  expect((screen.getByRole('button', { name: 'Siguiente' }) as HTMLButtonElement).disabled).toBe(true);
  expect(screen.getByLabelText('Dirección').matches(':disabled')).toBe(true);
});
