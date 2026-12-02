import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import PatientRecordSummary from '../modules/doctor/clinical/summary/PatientRecordSummary';
import { patientSummaryApi, type PatientSummary } from '../modules/doctor/clinical/summary/api';
import { odontogramApi, type Catalogs, type Detail } from '../modules/doctor/odontogram/api';
import type { RadiographPage } from '../modules/doctor/clinical/radiographs/RadiographsPanel';

let permissions: Set<string>;
vi.mock('../modules/admin/shared', () => ({ usePermissions: () => (permission: string) => permissions.has(permission) }));
vi.mock('../modules/doctor/odontogram/OdontogramChart', () => ({ OdontogramChart: ({ editable, findings, onTooth }: { editable: boolean; findings: unknown[]; onTooth: (id: number) => void }) => <div data-testid="summary-chart" data-editable={String(editable)} data-findings={findings.length}><button type="button" onClick={() => onTooth(16)}>Diente 16</button></div> }));
const patient = { id: 'patient-a', firstName: 'Paciente', lastName: 'Sintético', birthDate: null, age: 99, phone: null, email: null };
const summary: PatientSummary = {
  consultationCount: 5, activeTreatmentCount: 1, canViewTreatments: true,
  consultations: [{ id: 'encounter-a', appointmentId: 'appointment-a', clinicalDate: '2026-11-24T13:00:00Z', title: 'Consulta de control', reason: 'Revisión de restauración', doctorName: 'Dra. Prueba', odontogramCount: 1, radiographCount: 2, noteCount: 1, procedureCount: null }],
  treatments: [{ id: 'plan-a', title: 'Tratamiento restaurador', status: 'IN_PROGRESS', completedItems: 2, totalItems: 4, progressPercent: 50 }],
};
const catalog: Catalogs = { teeth: [], surfaces: [], findings: [] };
const detail: Detail = { exam: { id: 'exam-a', patientProfileId: patient.id, clinicalEncounterId: null, clinicalDate: '2026-11-24T13:00:00Z', dentitionMode: 'PERMANENT', status: 'DRAFT', createdByDoctorName: 'Dra. Prueba', previousExamId: null, isLatest: true, revision: 1, generalNotes: null, finalizedAt: null, finalizedByDoctorProfileId: null }, findings: [{ dentalToothId: 16, findingTypeId: 3, surfaceIds: [2], observation: 'Guardado' }] };
const emptyRadiographs: RadiographPage = { items: [], total: 0, page: 1, pageSize: 2, storageAvailable: true };
beforeEach(() => {
  permissions = new Set(['clinical_history.view', 'treatments.view']);
  vi.spyOn(patientSummaryApi, 'get').mockResolvedValue(structuredClone(summary));
  vi.spyOn(patientSummaryApi, 'radiographs').mockResolvedValue(structuredClone(emptyRadiographs));
  vi.spyOn(patientSummaryApi, 'file').mockResolvedValue(new Blob(['synthetic image'], { type: 'image/png' }));
  vi.spyOn(odontogramApi, 'catalogs').mockResolvedValue(catalog);
  vi.spyOn(odontogramApi, 'history').mockResolvedValue([detail.exam]);
  vi.spyOn(odontogramApi, 'get').mockResolvedValue(detail);
  Object.defineProperty(URL, 'createObjectURL', { configurable: true, writable: true, value: vi.fn(() => 'blob:synthetic-image') });
  Object.defineProperty(URL, 'revokeObjectURL', { configurable: true, writable: true, value: vi.fn() });
  HTMLDialogElement.prototype.showModal = function () { this.setAttribute('open', ''); };
  HTMLDialogElement.prototype.close = function () { this.removeAttribute('open'); };
});
afterEach(() => { cleanup(); vi.restoreAllMocks(); });
it('shows database counts and real progress, derives missing age only from birth date, and keeps new consultation inactive', async () => {
  render(<PatientRecordSummary patient={patient} onNavigate={vi.fn()}/>);
  await screen.findByText('Consulta de control');
  expect(screen.getByRole('button', { name: 'Consultas 5' })).toBeTruthy();
  expect(screen.getByRole('button', { name: 'Tratamientos activos 1' })).toBeTruthy();
  expect(screen.getByRole('button', { name: 'Radiografías 0' })).toBeTruthy();
  expect(screen.getByText('Edad: No registrada')).toBeTruthy();
  expect(screen.queryByText('99 años')).toBeNull();
  expect((screen.getByRole('button', { name: 'Nueva consulta' }) as HTMLButtonElement).disabled).toBe(true);
  expect((screen.getByRole('progressbar') as HTMLProgressElement).value).toBe(50);
  expect(screen.getByTestId('summary-chart').getAttribute('data-editable')).toBe('false');
  expect(screen.getByTestId('summary-chart').getAttribute('data-findings')).toBe('1');
});
it('opens a consultation detail without jumping to an unrelated appointment and routes the exact treatment plan', async () => {
  const navigate = vi.fn(); render(<PatientRecordSummary patient={patient} onNavigate={navigate}/>);
  fireEvent.click(await screen.findByRole('button', { name: /Consulta de control/ }));
  const dialog = screen.getByRole('dialog');
  expect(within(dialog).getByText('Dra. Prueba')).toBeTruthy();
  expect(navigate).not.toHaveBeenCalled();
  fireEvent.click(within(dialog).getByRole('button', { name: 'Abrir historial completo' }));
  expect(navigate).toHaveBeenCalledWith('Historial');
  fireEvent.click(within(dialog).getByRole('button', { name: 'Cerrar' }));
  fireEvent.click(screen.getByRole('button', { name: 'Ver tratamiento' }));
  expect(navigate).toHaveBeenCalledWith('Plan de tratamiento', 'plan-a');
  fireEvent.click(screen.getByRole('button', { name: 'Diente 16' }));
  expect(navigate).toHaveBeenCalledWith('Odontograma');
});
it('does not fabricate zero counts on failure and supports retry without affecting the chart', async () => {
  vi.mocked(patientSummaryApi.get).mockRejectedValueOnce(new Error('private exception'));
  render(<PatientRecordSummary patient={patient} onNavigate={vi.fn()}/>);
  await screen.findByText('No se pudieron consultar los datos del resumen.');
  expect(screen.getByRole('button', { name: 'Consultas No disponible' })).toBeTruthy();
  expect(screen.queryByText('private exception')).toBeNull();
  fireEvent.click(screen.getByRole('button', { name: 'Reintentar carga' }));
  await screen.findByText('Consulta de control');
  expect(screen.getByRole('button', { name: 'Consultas 5' })).toBeTruthy();
});
it('shows empty states and does not turn an unavailable progress value into a percentage', async () => {
  vi.mocked(patientSummaryApi.get).mockResolvedValue({ ...summary, consultationCount: 0, consultations: [], treatments: [{ ...summary.treatments[0], totalItems: 0, completedItems: 0, progressPercent: null }] });
  vi.mocked(odontogramApi.history).mockResolvedValue([]);
  render(<PatientRecordSummary patient={patient} onNavigate={vi.fn()}/>);
  await screen.findByText('No hay consultas clínicas registradas.');
  await screen.findByText('No hay odontogramas registrados.');
  expect(screen.getByText('Sin procedimientos')).toBeTruthy();
  expect(screen.queryByRole('progressbar')).toBeNull();
  expect(screen.getByText('No hay estudios radiográficos registrados.')).toBeTruthy();
});
it('does not request clinical data without permission and honors server treatment redaction', async () => {
  permissions.clear(); const { rerender } = render(<PatientRecordSummary patient={patient} onNavigate={vi.fn()}/>);
  expect(screen.getByRole('alert').textContent).toContain('No tienes permiso');
  expect(patientSummaryApi.get).not.toHaveBeenCalled(); expect(patientSummaryApi.radiographs).not.toHaveBeenCalled(); expect(odontogramApi.history).not.toHaveBeenCalled();
  permissions.add('clinical_history.view'); vi.mocked(patientSummaryApi.get).mockResolvedValue({ ...summary, activeTreatmentCount: null, canViewTreatments: false, treatments: [] });
  rerender(<PatientRecordSummary patient={patient} onNavigate={vi.fn()}/>);
  await screen.findByText('No tienes permiso para consultar tratamientos.');
  expect((screen.getByRole('button', { name: 'Tratamientos activos Sin permiso' }) as HTMLButtonElement).disabled).toBe(true);
});
it('discards stale patient responses and revokes authenticated image URLs when switching patients', async () => {
  const studies: RadiographPage = { ...emptyRadiographs, total: 1, items: [{ id: 'study-a', studyType: 'PANORAMIC', acquiredOn: '2026-11-24', uploadedAt: '2026-11-24T13:00:00Z', uploadedBy: 'Dra. Prueba', region: null, dentalToothId: null, notes: null, findings: null, clinicalEncounterId: 'encounter-a', files: [{ id: 'file-a', fileName: 'synthetic.png', mimeType: 'image/png', sizeBytes: 15, width: 100, height: 50 }] }] };
  vi.mocked(patientSummaryApi.radiographs).mockResolvedValueOnce(studies);
  let resolveOld: (value: PatientSummary) => void = () => undefined;
  vi.mocked(patientSummaryApi.get).mockImplementationOnce(() => new Promise(resolve => { resolveOld = resolve; }));
  const { rerender } = render(<PatientRecordSummary patient={patient} onNavigate={vi.fn()}/>);
  await screen.findByAltText('Panorámica');
  expect(patientSummaryApi.file).toHaveBeenCalledWith(patient.id, 'study-a', 'file-a', expect.any(AbortSignal));
  rerender(<PatientRecordSummary patient={{ ...patient, id: 'patient-b', firstName: 'Otro' }} onNavigate={vi.fn()}/>);
  await screen.findByText('Consulta de control');
  resolveOld({ ...summary, consultations: [{ ...summary.consultations[0], title: 'Consulta del paciente anterior' }] });
  await waitFor(() => expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:synthetic-image'));
  expect(screen.queryByText('Consulta del paciente anterior')).toBeNull();
  expect(screen.queryByAltText('Panorámica')).toBeNull();
});
