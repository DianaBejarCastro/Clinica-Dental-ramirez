import { useState } from 'react';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PatientAdmissionSheet, { admissionAge } from '../modules/doctor/clinical/PatientAdmissionSheet';
import type { Admission, AdmissionSaveInput, Context } from '../modules/doctor/clinical/types';
import { getSession, setSession } from '../services/api';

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
const advance = vi.fn();

function Harness({ canEdit = true }: { canEdit?: boolean }) {
  const [context, setContext] = useState(() => structuredClone(stored));
  async function save(input: AdmissionSaveInput) {
    if (failure) throw new Error('No se pudo guardar. Vuelve a intentarlo.');
    inputs.push(structuredClone(input));
    stored = {
      ...stored,
      patient: { ...stored.patient, firstName: input.firstName, lastName: input.lastName,
        birthDate: input.birthDate, gender: input.gender, address: input.address, phone: input.phone,
        emergencyContactName: input.emergencyContactName, emergencyContactPhone: input.emergencyContactPhone,
        documentType: input.documentType, documentNumber: input.documentNumber, documentCountryCode: input.documentCountryCode },
      admission: { ...blankAdmission, ...stored.admission, ...input, id: 'admission', patientProfileId: 'patient',
        contactEmail: input.email, medicalAlerts: input.medicalAlerts, updatedAt: new Date().toISOString() },
      latestReview: input.medicalReview ? { ...input.medicalReview, id: 'saved-review', stateReviewId: null, reviewedAt: new Date().toISOString() } : stored.latestReview,
    };
    setContext(structuredClone(stored));
  }
  return <PatientAdmissionSheet {...context} admission={context.admission} canEdit={canEdit} canPrint onSave={save} onMedical={advance}
    onNext={advance} onOdontogram={vi.fn()} onTreatments={vi.fn()} />;
}

beforeEach(() => {
  stored = {
    patient: { id: 'patient', firstName: 'Ana María', lastName: 'Prueba Pérez', age: 99, birthDate: null,
      phone: '70000000', email: 'contacto@example.test', documentType: 'CI', documentNumber: '0012345', documentCountryCode: 'BO' },
    appointment: { id: 'appointment', date: '2026-12-01', startTime: '09:00', endTime: '09:30', reason: null, center: 'Clínica', status: 'COMPLETED' },
    encounter: null, episodes: [], latestReview: null, plan: null, admission: null,
  };
  inputs = []; failure = false; advance.mockClear();
  setSession({ accessToken: 'synthetic-test-token', expiresAt: '2099-01-01', user: { id: 'doctor', firstName: 'Profesional', lastName: 'Prueba',
    email: 'doctor@example.test', roles: ['DOCTOR'], permissions: ['clinical_history.view', 'clinical_history.update'] } });
  vi.stubGlobal('fetch', vi.fn(async () => new Response(JSON.stringify({ doctors: [{ id: 'dentist', name: 'Profesional Prueba' }] }))));
});
afterEach(() => { cleanup(); setSession(null); vi.unstubAllGlobals(); });

const change = (label: string, value: string) => fireEvent.change(screen.getByLabelText(label, { exact: true }), { target: { value } });
const draft = async () => { await userEvent.click(screen.getByRole('button', { name: 'Guardar borrador' })); await screen.findByRole('status'); };

it.each([
  ['2000-12-02', '2026-12-01', 25], ['2000-12-01', '2026-12-01', 26], ['2000-12-01', '2026-11-30', 25],
  ['2000-02-29', '2025-02-28', 25], ['2000-02-29', '2025-02-27', 24], ['', '2026-12-01', null],
  ['2027-01-01', '2026-12-01', null], ['2001-02-29', '2026-12-01', null],
])('calculates completed age from date only: %s at %s', (birth, today, expected) => {
  expect(admissionAge(birth, today)).toBe(expected);
});

it('recalculates read-only age and document summary without using stale patient.age', () => {
  render(<Harness />);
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
  const view = render(<Harness />);
  await screen.findByRole('option', { name: 'Profesional Prueba' });
  change('Apellidos', ''); change('Dirección', 'Calle sintética 12'); change('Ciudad de residencia', 'La Paz'); change('Ciudad natal', 'Potosí');
  change('Teléfono fijo', '2222222'); change('Celular', '71111111'); change('Correo electrónico', 'nuevo@example.test');
  change('Estado civil', 'Otro'); change('Ocupación', 'Profesional'); change('Sexo', 'OTHER');
  change('Identificador del expediente', 'EXP-001'); change('Odontólogo asignado', 'dentist');
  change('Fecha de admisión', '2026-11-01'); change('Primera consulta', '2025-01-15');
  change('Nombre del contacto', 'Contacto sintético'); change('Teléfono del contacto', '72222222');
  change('Antecedentes familiares', 'Antecedente familiar de prueba');
  const surgery = screen.getByRole('group', { name: '¿Ha tenido intervenciones quirúrgicas previas?' });
  await userEvent.click(within(surgery).getByLabelText('No', { exact: true }));
  await draft();
  expect(inputs[0]).toMatchObject({ lastName: '', birthDate: null, cityOrOrigin: 'La Paz', birthPlace: 'Potosí', landline: '2222222',
    status: 'DRAFT', draft: true, previousSurgery: false, frequentFainting: null, admissionDate: '2026-11-01', historicalFirstConsultationDate: '2025-01-15' });
  expect(inputs[0]).not.toHaveProperty('age'); expect(inputs[0]).not.toHaveProperty('officeAddress');
  view.unmount(); render(<Harness />);
  expect((screen.getByLabelText('Ciudad de residencia') as HTMLInputElement).value).toBe('La Paz');
  expect((screen.getByLabelText('Ciudad natal') as HTMLInputElement).value).toBe('Potosí');
  expect((screen.getByLabelText('Teléfono fijo') as HTMLInputElement).value).toBe('2222222');
  expect((screen.getByLabelText('Correo electrónico') as HTMLInputElement).value).toBe('nuevo@example.test');
  expect((screen.getByLabelText('Fecha de nacimiento') as HTMLInputElement).value).toBe('');
  expect((within(screen.getByRole('group', { name: '¿Ha tenido intervenciones quirúrgicas previas?' })).getByLabelText('No', { exact: true }) as HTMLInputElement).checked).toBe(true);
});

it('adds, edits, removes and reloads medical lists without conflating notes and medical alerts', async () => {
  let view = render(<Harness />);
  await userEvent.click(screen.getByRole('button', { name: 'Agregar alergia' })); change('Alergias activas 1', 'Penicilina');
  await userEvent.click(screen.getByRole('button', { name: 'Agregar enfermedad' })); change('Enfermedades activas 1', 'Asma');
  await userEvent.click(screen.getByRole('button', { name: 'Agregar medicamento' })); change('Medicamentos activos 1', 'Tratamiento sintético');
  await userEvent.click(screen.getByRole('button', { name: 'Agregar alerta médica' })); change('Alerta médica 1', 'Alerta clínica sintética');
  change('Notas importantes', 'Primera nota\nSegunda nota');
  await draft();
  expect(inputs[0].medicalReview?.allergies[0].name).toBe('Penicilina');
  expect(inputs[0].medicalAlerts).toBe('Alerta clínica sintética');
  expect(inputs[0].medicalReview?.notes).toBe('Primera nota\nSegunda nota');
  expect(screen.getByRole('button', { name: /Notas importantes/ }).textContent).toContain('2');
  await userEvent.click(screen.getByRole('button', { name: /Alergias\s+Penicilina/ }));
  expect(document.activeElement?.id).toBe('admission-allergies');
  view.unmount(); view = render(<Harness />);
  expect((screen.getByLabelText('Medicamentos activos 1') as HTMLInputElement).value).toBe('Tratamiento sintético');
  change('Enfermedades activas 1', 'Asma actualizada');
  await userEvent.click(screen.getByRole('button', { name: 'Quitar alergias activas 1' }));
  await userEvent.click(screen.getByRole('button', { name: 'Quitar medicamentos activos 1' }));
  await userEvent.click(screen.getByRole('button', { name: 'Quitar alerta médica 1' }));
  await draft(); view.unmount(); render(<Harness />);
  expect(screen.queryByLabelText('Alergias activas 1')).toBeNull(); expect(screen.queryByLabelText('Medicamentos activos 1')).toBeNull();
  expect(screen.queryByLabelText('Alerta médica 1')).toBeNull();
  expect((screen.getByLabelText('Enfermedades activas 1') as HTMLInputElement).value).toBe('Asma actualizada');
});

it('hides inactive medical records but preserves them when editing active ones', async () => {
  stored.latestReview = { id: 'review', stateReviewId: null, reviewedAt: '2026-12-01T12:00:00Z', noKnownAllergies: false, notes: null,
    allergies: [{ name: 'Activa', reaction: 'Reacción previa', severity: null, isCurrentlyActive: true }, { name: 'Inactiva', reaction: null, severity: null, isCurrentlyActive: false }], conditions: [], medications: [] };
  render(<Harness />); expect(screen.queryByDisplayValue('Inactiva')).toBeNull();
  change('Alergias activas 1', 'Activa editada'); await draft();
  expect(inputs[0].medicalReview?.allergies).toEqual([{ name: 'Activa editada', reaction: 'Reacción previa', severity: null, isCurrentlyActive: true }, { name: 'Inactiva', reaction: null, severity: null, isCurrentlyActive: false }]);
});

it('preserves the saved historical date while the completed-appointment date is read-only', async () => {
  stored.admission = { ...blankAdmission, historicalFirstConsultationDate: '2025-12-01', firstConsultationDate: '2026-01-10', firstConsultationDateDerived: true };
  render(<Harness />);
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).value).toBe('2026-01-10');
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).readOnly).toBe(true);
  await draft(); expect(inputs[0].historicalFirstConsultationDate).toBe('2025-12-01');
});

it('uses completed appointment date even before the first admission exists', () => {
  stored.patient.firstConsultationDate = '2026-01-10'; render(<Harness />);
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).value).toBe('2026-01-10');
  expect((screen.getByLabelText('Primera consulta') as HTMLInputElement).readOnly).toBe(true);
});

it('clears all document fields explicitly and keeps missing contact email missing', async () => {
  stored.admission = { ...blankAdmission, contactEmail: null }; const view = render(<Harness />);
  expect((screen.getByLabelText('Correo electrónico') as HTMLInputElement).value).toBe('');
  change('Tipo de documento', ''); await draft();
  expect(inputs[0]).toMatchObject({ documentType: null, documentNumber: null, documentCountryCode: null, updateIdentityDocument: true });
  view.unmount(); render(<Harness />); expect((screen.getByLabelText('Número de documento') as HTMLInputElement).value).toBe('');
});

it('distinguishes self referral from missing and links a selected professional', async () => {
  render(<Harness />); await screen.findByRole('option', { name: 'Profesional Prueba' });
  change('Referido por', 'SELF'); await draft(); expect(inputs[0]).toMatchObject({ referralKind: 'SELF', referredByDoctorId: null });
  change('Referido por', 'PROFESSIONAL'); change('Profesional que refiere', 'dentist'); await draft();
  expect(inputs[1]).toMatchObject({ referralKind: 'PROFESSIONAL', referredByDoctorId: 'dentist' });
  change('Referido por', ''); await draft(); expect(inputs[2]).toMatchObject({ referralKind: null, referredByDoctorId: null });
});

it('preserves entered values and blocks next on save failure, then advances after successful save', async () => {
  render(<Harness />); change('Dirección', 'Entrada que debe conservarse'); failure = true;
  await userEvent.click(screen.getByRole('button', { name: 'Siguiente' }));
  expect(await screen.findByRole('alert')).toHaveProperty('textContent', 'No se pudo guardar. Vuelve a intentarlo.');
  expect((screen.getByLabelText('Dirección') as HTMLInputElement).value).toBe('Entrada que debe conservarse'); expect(advance).not.toHaveBeenCalled();
  failure = false; change('Estado del expediente', 'COMPLETE'); await userEvent.click(screen.getByRole('button', { name: 'Siguiente' }));
  await waitFor(() => expect(advance).toHaveBeenCalledTimes(1)); expect(inputs[0]).toMatchObject({ status: 'COMPLETE', draft: false });
});

it('does not submit a duplicate medical review when only personal data changed', async () => {
  stored.latestReview = { id: 'review', stateReviewId: null, reviewedAt: '2026-12-01T12:00:00Z', noKnownAllergies: false,
    notes: 'Nota guardada', allergies: [], conditions: [], medications: [] };
  render(<Harness />); change('Dirección', 'Solo cambia dirección'); await draft(); expect(inputs[0].medicalReview).toBeNull();
});

it('does not offer saving or next without write permission', () => {
  render(<Harness canEdit={false} />);
  expect(screen.queryByRole('button', { name: 'Guardar borrador' })).toBeNull();
  expect((screen.getByRole('button', { name: 'Siguiente' }) as HTMLButtonElement).disabled).toBe(true);
});
