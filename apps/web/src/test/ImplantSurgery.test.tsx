import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import ImplantSurgeryPanel from '../modules/doctor/implantSurgery/ImplantSurgeryPanel';
import { admissionAge } from '../modules/doctor/clinical/PatientAdmissionSheet';
import type { Context } from '../modules/doctor/clinical/types';
import type { ImplantSurgeryInput, ImplantSurgeryRecord } from '../modules/doctor/implantSurgery/types';

const patient: Context['patient'] = { id: 'patient-test', firstName: 'Paciente', lastName: 'Sintético', age: 99,
  birthDate: '2000-01-01', gender: 'F', address: 'Dirección de prueba', phone: '70000000', email: 'patient@example.test' };
const doctor = { id: '00000001-1111-4111-8111-111111111111', name: 'Profesional Prueba' };
const homonym = { id: '00000002-1111-4111-8111-111111111111', name: 'Profesional Prueba' };
let stored: ImplantSurgeryRecord | null;
let records: ImplantSurgeryRecord[];
let writes: ImplantSurgeryInput[];
let failure: number;
let fetcher: ReturnType<typeof vi.fn>;

beforeEach(() => {
  stored = null; writes = []; records = []; failure = 0;
  HTMLDialogElement.prototype.showModal = function () { this.setAttribute('open', ''); };
  HTMLDialogElement.prototype.close = function () { this.removeAttribute('open'); };
  fetcher = vi.fn(async (url: string, options?: RequestInit) => {
    if (String(url).endsWith('/history')) return Response.json(structuredClone(records));
    if (options?.method === 'PUT') {
      if (failure) return Response.json({ title: failure === 409 ? 'El registro cambió.' : 'No se pudo completar la solicitud.' }, { status: failure });
      const input = JSON.parse(String(options.body)) as ImplantSurgeryInput;
      writes.push(structuredClone(input));
      const { expectedRevision, ...data } = input;
      stored = { ...data, id: 'record-test', revision: (expectedRevision ?? 0) + 1, updatedAt: '2026-12-02T12:00:00Z', updatedByUserId: 'doctor-test' };
      records.unshift(structuredClone(stored)); return Response.json(stored);
    }
    return Response.json({ record: structuredClone(stored), doctors: [doctor, homonym] });
  });
  vi.stubGlobal('fetch', fetcher);
});
afterEach(() => { cleanup(); vi.unstubAllGlobals(); vi.restoreAllMocks(); });
async function ready(canEdit = true) {
  const view = render(<ImplantSurgeryPanel patient={patient} admission={null} canEdit={canEdit} canPrint />);
  await screen.findByRole('heading', { name: 'Implantología y cirugía' }); return view;
}
async function edit() { await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' })); }
const change = (label: string, value: string) => fireEvent.change(screen.getByLabelText(label, { exact: true }), { target: { value } });
async function save() {
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Sí' }));
  await screen.findByText(/Cambios guardados/);
}

it('loads the saved source data read-only and calculates age only from birth date', async () => {
  await ready();
  expect(screen.getByLabelText('Nombre del paciente')).toHaveProperty('value', 'Paciente Sintético');
  expect(screen.getByLabelText('Dirección')).toHaveProperty('value', 'Dirección de prueba');
  expect(screen.getByLabelText('Edad')).toHaveProperty('value', `${admissionAge(patient.birthDate!)} años`);
  expect(screen.getByLabelText('Edad')).toHaveProperty('readOnly', true);
  expect(screen.getByLabelText('Motivo de consulta').matches(':disabled')).toBe(true);
  expect(screen.getByRole('heading', { name: 'Consentimiento informado' })).toBeTruthy();
  expect(screen.getByRole('heading', { name: 'Seguimiento clínico' })).toBeTruthy();
});

it('does not save until confirmed, persists every section, locks and reloads saved data', async () => {
  const view = await ready(); await edit();
  change('Motivo de consulta', 'Rehabilitación sobre implante'); change('Planificación quirúrgica', 'Zona 3.6 y anestesia local');
  change('Planificación protésica', 'Prótesis unitaria'); change('Tipo de cirugía a realizar', 'Implante dental');
  change('Descripción de la cirugía', 'Procedimiento registrado'); change('Fecha de autorización', '2026-01-01');
  change('Fecha de la cirugía', '2026-01-02'); change('Fecha del consentimiento', '2026-01-01');
  change('Nombre del primer cirujano', 'Profesional Prueba · 00000001'); change('Nombre del segundo cirujano', 'Cirujano externo');
  change('Nombre del profesor asistente', 'Asistente de prueba'); change('Nombre del circulante interno', 'Circulante de prueba');
  change('Aprobado por', 'Profesional Prueba · 00000002');
  change('Firma del paciente', 'Paciente Sintético'); change('Firma del profesional', 'Profesional Prueba'); change('Firma del profesor', 'Aprobador Prueba');
  await userEvent.click(screen.getByLabelText('Acepto la realización del tratamiento implantológico y la cirugía.'));
  const additional = screen.getByLabelText('Acepto la posibilidad de procedimientos adicionales, en caso de ser necesarios para el éxito del tratamiento.');
  await userEvent.click(additional); await userEvent.click(additional);
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  expect(writes).toHaveLength(0);
  await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'No' }));
  expect(writes).toHaveLength(0); expect(screen.getByLabelText('Motivo de consulta')).toHaveProperty('value', 'Rehabilitación sobre implante');
  await save();
  expect(writes[0]).toMatchObject({ expectedRevision: null, surgicalPlan: 'Zona 3.6 y anestesia local', prostheticPlan: 'Prótesis unitaria',
    surgeryType: 'Implante dental', surgeryDescription: 'Procedimiento registrado', authorizationDate: '2026-01-01', surgeryDate: '2026-01-02', consentDate: '2026-01-01',
    consentAccepted: true, recordsUseAccepted: null, additionalProceduresAccepted: false });
  expect(writes[0].team.find(value => value.role === 'APPROVER')).toMatchObject({ doctorId: homonym.id, name: homonym.name });
  expect(writes[0].signatures).toHaveLength(3); expect(writes[0]).not.toHaveProperty('age'); expect(writes[0]).not.toHaveProperty('firstName');
  expect(screen.getByLabelText('Motivo de consulta').matches(':disabled')).toBe(true);
  view.unmount(); await ready();
  expect(screen.getByLabelText('Planificación protésica')).toHaveProperty('value', 'Prótesis unitaria');
  expect(screen.getByLabelText('Firma del paciente')).toHaveProperty('value', 'Paciente Sintético');
  expect(screen.getByLabelText('Fecha del consentimiento')).toHaveProperty('value', '2026-01-01');
});

it('adds, edits, removes follow-ups and reloads without losing previous versions', async () => {
  let view = await ready(); await edit();
  await userEvent.click(screen.getByRole('button', { name: 'Agregar seguimiento' }));
  change('Fecha del seguimiento 1', '2026-01-03'); change('Procedimiento del seguimiento 1', 'Control posoperatorio');
  change('Responsable del seguimiento 1', 'Profesional Prueba · 00000002');
  await save(); expect(writes[0].followUps[0].responsibleDoctorId).toBe(homonym.id);
  view.unmount(); view = await ready(); await edit();
  change('Procedimiento del seguimiento 1', 'Control y retiro de sutura'); await save();
  expect(writes[1].expectedRevision).toBe(1); expect(writes[1].followUps[0].procedure).toBe('Control y retiro de sutura');
  await edit(); await userEvent.click(screen.getByRole('button', { name: 'Quitar seguimiento 1' })); await save();
  expect(writes[2].followUps).toEqual([]); expect(records).toHaveLength(3);
  expect(records[1].followUps[0].procedure).toBe('Control y retiro de sutura');
  view.unmount(); await ready(); expect(screen.getByText('Sin seguimientos registrados.')).toBeTruthy();
});

it('shows history as read-only and returns to the latest version before editing', async () => {
  await ready(); await edit(); change('Planificación quirúrgica', 'Primera versión'); await save();
  await edit(); change('Planificación quirúrgica', 'Versión actual'); await save();
  await userEvent.click(screen.getByRole('button', { name: 'Consultar versiones anteriores' }));
  const versions = await screen.findByLabelText('Versión del registro');
  fireEvent.change(versions, { target: { value: '1' } });
  expect(screen.getByLabelText('Planificación quirúrgica')).toHaveProperty('value', 'Primera versión');
  expect(screen.queryByRole('button', { name: 'Habilitar edición' })).toBeNull();
  expect(screen.getByLabelText('Planificación quirúrgica').matches(':disabled')).toBe(true);
  await userEvent.click(screen.getByRole('button', { name: 'Volver a versión actual' }));
  expect(screen.getByLabelText('Planificación quirúrgica')).toHaveProperty('value', 'Versión actual');
  expect(screen.getByRole('button', { name: 'Habilitar edición' })).toBeTruthy();
});

it.each([500, 409])('keeps input and editing when the server rejects saving with %s', async status => {
  await ready(); await edit(); change('Motivo de consulta', 'Entrada que se conserva'); failure = status;
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Sí' }));
  const error = await screen.findByRole('alert'); expect(error.textContent).toContain('Tus cambios se conservan.');
  expect(error.textContent).not.toContain('No se pudo completar la solicitud.');
  expect(screen.getByLabelText('Motivo de consulta')).toHaveProperty('value', 'Entrada que se conserva');
  expect(screen.getByLabelText('Motivo de consulta').matches(':disabled')).toBe(false); expect(writes).toHaveLength(0);
});

it('does not offer write actions without permission and never posts on form submit', async () => {
  await ready(false);
  expect(screen.queryByRole('button', { name: 'Habilitar edición' })).toBeNull();
  fireEvent.submit(screen.getByLabelText('Motivo de consulta').closest('form')!);
  expect(screen.queryByRole('dialog')).toBeNull(); expect(writes).toHaveLength(0);
});

it('validates incomplete follow-ups before sending and supports an incomplete treatment draft', async () => {
  await ready(); await edit(); await userEvent.click(screen.getByRole('button', { name: 'Agregar seguimiento' }));
  change('Procedimiento del seguimiento 1', 'Pendiente de fecha');
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Sí' }));
  expect((await screen.findByRole('alert')).textContent).toContain('fecha, el procedimiento y el responsable'); expect(writes).toHaveLength(0);
  await userEvent.click(screen.getByRole('button', { name: 'Quitar seguimiento 1' })); await save();
  expect(writes[0].team).toEqual([]); expect(writes[0].signatures).toEqual([]); expect(writes[0].consentAccepted).toBeNull();
});

it('does not link an ambiguous manually typed name to an arbitrary doctor', async () => {
  await ready(); await edit(); change('Nombre del primer cirujano', 'Profesional Prueba'); await save();
  expect(writes[0].team[0]).toEqual({ role: 'LEAD_SURGEON', doctorId: null, name: 'Profesional Prueba' });
});

it('explains a missing endpoint and allows retrying the initial load', async () => {
  fetcher.mockResolvedValueOnce(new Response(null, { status: 404 }));
  await ready(); expect((await screen.findByRole('alert')).textContent).toContain('actualizar la API');
  expect(screen.getByRole('button', { name: 'Habilitar edición' }).matches(':disabled')).toBe(true);
  await userEvent.click(screen.getByRole('button', { name: 'Reintentar carga' }));
  await waitFor(() => expect(screen.queryByRole('alert')).toBeNull());
  expect(screen.getByRole('button', { name: 'Habilitar edición' }).matches(':disabled')).toBe(false);
});
