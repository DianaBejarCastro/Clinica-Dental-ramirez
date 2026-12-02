import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { StartConsultationForm, ActiveConsultationBanner } from '../modules/doctor/clinical/consultation/ConsultationForms';
import ConsultationSoap from '../modules/doctor/clinical/consultation/ConsultationSoap';
import usePatientConsultation from '../modules/doctor/clinical/consultation/usePatientConsultation';
import { patientConsultationApi, type PatientConsultationSession, type PatientConsultationOptions } from '../modules/doctor/clinical/consultation/api';
import { flushClinicalDrafts, registerClinicalDraft } from '../services/clinicalWriteScope';
import { ApiError } from '../services/api';

const session: PatientConsultationSession = { id: 'consultation', patientId: 'patient', doctorId: 'doctor', doctorName: 'Dra. Actual', centerId: 'center', centerName: 'Central', specialtyId: null, specialtyName: null, consultationType: 'CONTROL', reason: 'Control clínico', clinicalAt: '2026-12-02T14:00:00Z', startedAt: '2026-12-02T14:00:00Z', endedAt: null, status: 'OPEN', revision: 2, activeEncounterId: 'encounter-a', treatments: [{ encounterId: 'encounter-a', episodeId: 'episode-a', title: 'Restauración', status: 'OPEN' }, { encounterId: 'encounter-b', episodeId: 'episode-b', title: 'Ortodoncia', status: 'OPEN' }], activeSoap: { id: 'soap', subjective: '', objective: '', assessment: '', plan: '', revision: 0, status: 'DRAFT', signedAt: null, signedByUserId: null } };
const options: PatientConsultationOptions = { doctor: { id: 'doctor', name: 'Dra. Actual' }, centers: [{ id: 'center', name: 'Central' }], specialties: [{ id: 'specialty', name: 'Odontología' }], episodes: [{ id: 'existing', title: 'Tratamiento previo' }], activeSession: null };
beforeEach(() => {
  vi.spyOn(patientConsultationApi, 'options').mockResolvedValue(structuredClone(options));
  vi.spyOn(patientConsultationApi, 'active').mockResolvedValue(structuredClone(session));
  vi.spyOn(patientConsultationApi, 'select').mockImplementation(async (_, __, encounterId) => ({ ...structuredClone(session), activeEncounterId: encounterId, revision: 3 }));
  vi.spyOn(patientConsultationApi, 'complete').mockResolvedValue({ ...structuredClone(session), status: 'COMPLETED', endedAt: '2026-12-02T15:00:00Z', revision: 3 });
  vi.spyOn(patientConsultationApi, 'soap').mockResolvedValue({ ...structuredClone(session), revision: 3, activeSoap: { ...session.activeSoap!, subjective: 'Datos de la nota', revision: 1 } });
  HTMLDialogElement.prototype.showModal = function () { this.setAttribute('open', ''); };
  HTMLDialogElement.prototype.close = function () { this.removeAttribute('open'); };
});
afterEach(() => { cleanup(); vi.restoreAllMocks(); });
it('collects authoritative doctor and clinic, editable date/time, multiple treatments and explicit initial selection', async () => {
  const start = vi.fn().mockResolvedValue(session);
  render(<StartConsultationForm patientId="patient" patientName="Paciente Sintético" busy={false} error="" onStart={start} onCancel={vi.fn()}/>);
  await screen.findByDisplayValue('Dra. Actual');
  expect((screen.getByLabelText('Odontólogo responsable') as HTMLInputElement).readOnly).toBe(true);
  fireEvent.change(screen.getByLabelText('Fecha'), { target: { value: '2026-12-01' } });
  fireEvent.change(screen.getByLabelText('Hora'), { target: { value: '08:30' } });
  fireEvent.change(screen.getByLabelText('Motivo de consulta'), { target: { value: 'Revisión integral' } });
  fireEvent.change(screen.getByLabelText('Nombre del tratamiento'), { target: { value: 'Restauración nueva' } });
  fireEvent.change(screen.getByLabelText('Descripción'), { target: { value: 'Restauración de pieza' } });
  fireEvent.click(screen.getByRole('button', { name: 'Agregar tratamiento' }));
  fireEvent.change(screen.getByLabelText('Tratamiento'), { target: { value: 'existing' } });
  fireEvent.click(screen.getByRole('button', { name: 'Agregar tratamiento' }));
  fireEvent.click(screen.getByRole('button', { name: 'Iniciar consulta' }));
  expect(start).not.toHaveBeenCalled();
  fireEvent.click(screen.getByRole('radio', { name: 'Tratamiento previo' }));
  fireEvent.click(screen.getByRole('button', { name: 'Empezar consulta' }));
  await waitFor(() => expect(start).toHaveBeenCalledWith(expect.objectContaining({ centerId: 'center', specialtyId: 'specialty', clinicalDate: '2026-12-01', clinicalTime: '08:30', reason: 'Revisión integral', activeTreatmentIndex: 1, treatments: [{ title: 'Restauración nueva', description: 'Restauración de pieza' }, { episodeId: 'existing' }], idempotencyKey: expect.any(String) })));
});
it('preserves start input and idempotency key when a save fails and is retried', async () => {
  const start = vi.fn().mockResolvedValue(null);
  render(<StartConsultationForm patientId="patient" patientName="Paciente" busy={false} error="Error controlado" onStart={start} onCancel={vi.fn()}/>);
  await screen.findByDisplayValue('Dra. Actual');
  fireEvent.change(screen.getByLabelText('Motivo de consulta'), { target: { value: 'Persistir texto' } });
  fireEvent.change(screen.getByLabelText('Nombre del tratamiento'), { target: { value: 'Plan' } });
  fireEvent.click(screen.getByRole('button', { name: 'Agregar tratamiento' }));
  fireEvent.click(screen.getByRole('button', { name: 'Iniciar consulta' }));
  fireEvent.click(screen.getByRole('button', { name: 'Empezar consulta' }));
  await waitFor(() => expect(start).toHaveBeenCalledTimes(1));
  fireEvent.click(screen.getByRole('button', { name: 'Empezar consulta' }));
  await waitFor(() => expect(start).toHaveBeenCalledTimes(2));
  expect(start.mock.calls[0][0].idempotencyKey).toBe(start.mock.calls[1][0].idempotencyKey);
  expect((screen.getByLabelText('Motivo de consulta') as HTMLTextAreaElement).value).toBe('Persistir texto');
});
it('requires explicit confirmation to finish and preserves the open consultation on failure', async () => {
  const complete = vi.fn().mockResolvedValue(null);
  render(<ActiveConsultationBanner session={session} busy={false} error="" onSelect={vi.fn()} onAdd={vi.fn()} onComplete={complete} onReload={vi.fn()}/>);
  expect(screen.getByText('Dra. Actual', { exact: false })).toBeTruthy();
  fireEvent.click(screen.getByRole('button', { name: 'Finalizar consulta' }));
  expect(screen.getByText('¿Estás seguro de que deseas finalizar esta consulta?')).toBeTruthy();
  expect(complete).not.toHaveBeenCalled();
  fireEvent.click(screen.getByRole('button', { name: 'Sí, finalizar consulta' }));
  await waitFor(() => expect(complete).toHaveBeenCalledOnce());
  expect(screen.getByRole('dialog')).toBeTruthy();
  expect(screen.getByText('Consulta en curso')).toBeTruthy();
});
it('preserves a new treatment name and description when adding it to the open consultation fails', async () => {
  const add = vi.fn().mockResolvedValue(null);
  render(<ActiveConsultationBanner session={session} busy={false} error="Error controlado" onSelect={vi.fn()} onAdd={add} onComplete={vi.fn()} onReload={vi.fn()}/>);
  fireEvent.click(screen.getByRole('button', { name: 'Agregar tratamiento' }));
  const dialog = screen.getByRole('dialog');
  await within(dialog).findByLabelText('Nombre del tratamiento');
  fireEvent.change(within(dialog).getByLabelText('Nombre del tratamiento'), { target: { value: 'Cirugía pendiente' } });
  fireEvent.change(within(dialog).getByLabelText('Descripción'), { target: { value: 'Texto que debe conservarse' } });
  fireEvent.click(within(dialog).getByRole('button', { name: 'Agregar tratamiento' }));
  await waitFor(() => expect(add).toHaveBeenCalledOnce());
  expect((within(dialog).getByLabelText('Nombre del tratamiento') as HTMLInputElement).value).toBe('Cirugía pendiente');
  expect((within(dialog).getByLabelText('Descripción') as HTMLTextAreaElement).value).toBe('Texto que debe conservarse');
});
it('resumes a saved consultation, blocks switching when a dirty module cannot save, and clears only after server completion', async () => {
  const done = vi.fn();
  function Harness() { const state = usePatientConsultation('patient', true, done); return state.session ? <ActiveConsultationBanner session={state.session} busy={state.busy} error={state.error} onSelect={state.select} onAdd={state.add} onComplete={state.complete} onReload={state.reload}/> : <p>No session</p>; }
  const remove = registerClinicalDraft({ key: 'blocked-test', isDirty: () => true, save: async () => { throw new Error('Guarda el hallazgo pendiente.'); } });
  render(<Harness/>); await screen.findByText('Consulta en curso');
  fireEvent.change(screen.getByLabelText('Tratamiento activo'), { target: { value: 'encounter-b' } });
  fireEvent.click(screen.getByRole('button', { name: 'Cambiar tratamiento' }));
  await screen.findAllByText('Guarda el hallazgo pendiente.');
  expect(patientConsultationApi.select).not.toHaveBeenCalled();
  remove();
  fireEvent.click(screen.getByRole('button', { name: 'Cambiar tratamiento' }));
  await waitFor(() => expect(patientConsultationApi.select).toHaveBeenCalledWith('patient', 'consultation', 'encounter-b', 2));
  await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  fireEvent.click(screen.getByRole('button', { name: 'Finalizar consulta' }));
  fireEvent.click(screen.getByRole('button', { name: 'Sí, finalizar consulta' }));
  await screen.findByText('No session');
  expect(done).toHaveBeenCalledOnce();
});
it('autosaves SOAP for only the selected child and does not lose input on failure', async () => {
  vi.mocked(patientConsultationApi.soap).mockRejectedValueOnce(new ApiError(409, 'private exception'));
  const saved = vi.fn(); render(<ConsultationSoap session={session} canEdit onSaved={saved}/>);
  fireEvent.change(screen.getByLabelText('S — Subjetivo'), { target: { value: 'Datos de la nota' } });
  await expect(flushClinicalDrafts()).rejects.toThrow('Guarda la nota clínica');
  expect((screen.getByLabelText('S — Subjetivo') as HTMLTextAreaElement).value).toBe('Datos de la nota');
  fireEvent.click(screen.getByRole('button', { name: 'Guardar nota' }));
  await waitFor(() => expect(saved).toHaveBeenCalledOnce());
  expect(patientConsultationApi.soap).toHaveBeenLastCalledWith('patient', 'consultation', expect.objectContaining({ encounterId: 'encounter-a', expectedRevision: 2, revision: 0, subjective: 'Datos de la nota', sign: false }));
});
it('does not show another patient’s late active consultation', async () => {
  let resolve: (value: PatientConsultationSession) => void = () => undefined;
  vi.mocked(patientConsultationApi.active).mockImplementationOnce(() => new Promise(done => { resolve = done; })).mockResolvedValueOnce(null);
  function Harness({ patientId }: { patientId: string }) { const state = usePatientConsultation(patientId, true, vi.fn()); return <p>{state.session?.doctorName ?? 'No session'}</p>; }
  const { rerender } = render(<Harness patientId="old-patient"/>);
  rerender(<Harness patientId="new-patient"/>);
  resolve(session);
  await waitFor(() => expect(screen.queryByText('Dra. Actual')).toBeNull());
});
