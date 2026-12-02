import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import RadiographsPanel, { type RadiographPage } from '../modules/doctor/clinical/radiographs/RadiographsPanel';
import { setSession } from '../services/api';
import { flushClinicalDrafts } from '../services/clinicalWriteScope';

let data: RadiographPage;
const file = { id: 'file', fileName: 'panoramica.png', mimeType: 'image/png', sizeBytes: 1024, width: 1000, height: 500 };
const mock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit): Promise<Response> => {
  if (String(input).includes('/content')) return new Response(new Blob(['original'], { type: 'image/png' }), { headers: { 'Content-Type': 'image/png' } });
  if (init?.method === 'POST') return Response.json({ id: 'new' }, { status: 201 });
  return Response.json(data);
});
const createUrl = vi.fn(() => 'blob:private-preview'), revokeUrl = vi.fn();
beforeEach(() => {
  mock.mockClear(); createUrl.mockClear(); revokeUrl.mockClear(); vi.stubGlobal('fetch', mock);
  vi.stubGlobal('URL', class extends URL { static createObjectURL = createUrl; static revokeObjectURL = revokeUrl; });
  HTMLDialogElement.prototype.showModal = function () { this.setAttribute('open', ''); };
  setSession({ accessToken: 'test-token', expiresAt: '2099-01-01', user: { id: 'doctor', firstName: 'Doctor', lastName: 'Prueba', email: 'test@example.test', roles: ['DOCTOR'], permissions: ['clinical_history.view', 'clinical_history.create'] } });
  data = { items: [{ id: 'study', studyType: 'PANORAMIC', acquiredOn: '2026-01-02', uploadedAt: '2026-01-10T14:00:00Z', uploadedBy: 'Doctor Prueba', region: 'Maxilar', dentalToothId: null, notes: 'Nota registrada', findings: null, clinicalEncounterId: null, files: [file] }], total: 1, page: 1, pageSize: 20, storageAvailable: true };
});
afterEach(() => { cleanup(); setSession(null); vi.unstubAllGlobals(); vi.restoreAllMocks(); });
async function ready(canUpload = true) { render(<RadiographsPanel patientId="patient" encounterId="encounter" canUpload={canUpload} />); await screen.findByText('panoramica.png'); }
async function fill() {
  await userEvent.click(screen.getByText('Agregar estudio radiográfico'));
  fireEvent.change(screen.getByLabelText('Fecha de adquisición'), { target: { value: '2026-01-02' } });
  await userEvent.upload(screen.getByLabelText('Archivos originales'), [new File(['one'], 'one.png', { type: 'image/png' }), new File(['two'], 'two.jpg', { type: 'image/jpeg' })]);
}
it('keeps a pending study in its original treatment until saved or explicitly cancelled', async () => {
  await ready(); await fill();
  await expect(flushClinicalDrafts()).rejects.toThrow('Guarda el estudio radiográfico');
  expect((screen.getByLabelText('Archivos originales') as HTMLInputElement).files).toHaveLength(2);
  await userEvent.click(screen.getByRole('button',{name:'Cancelar carga'}));
  await expect(flushClinicalDrafts()).resolves.toBeUndefined();
  expect(mock.mock.calls.some(([,init]) => init?.method==='POST')).toBe(false);
});
it('shows acquisition separately from upload metadata and does not fetch clinical images eagerly', async () => {
  await ready(); expect(screen.getByRole('heading', { level: 3 }).textContent).toContain('Panorámica');
  expect(document.querySelector('time[datetime="2026-01-02"]')).toBeTruthy(); expect(document.querySelector('time[datetime="2026-01-10T14:00:00Z"]')).toBeTruthy();
  expect(screen.getByText('Nota registrada')).toBeTruthy(); expect(screen.queryByRole('img')).toBeNull();
  expect(mock.mock.calls.some(([url]) => String(url).includes('/content'))).toBe(false);
});
it('uploads multiple original files and acquisition date as multipart with encounter', async () => {
  await ready(); await fill();
  const form = screen.getByRole('button', { name: 'Guardar estudio' }).closest('form')!;
  // jsdom does not update native required-file validity for user-event's FileList.
  expect((screen.getByLabelText('Archivos originales') as HTMLInputElement).files).toHaveLength(2);
  fireEvent.submit(form);
  await screen.findByText(/Estudio radiográfico registrado/);
  const request = mock.mock.calls.find(([, init]) => init?.method === 'POST')![1]!;
  expect(request.body).toBeInstanceOf(FormData); const body = request.body as FormData;
  expect(body.getAll('Files')).toHaveLength(2); expect(body.get('AcquiredOn')).toBe('2026-01-02'); expect(body.get('ClinicalEncounterId')).toBe('encounter');
  expect((request.headers as Record<string, string>).Authorization).toBe('Bearer test-token'); expect((request.headers as Record<string, string>)['Content-Type']).toBeUndefined();
});
it('does not provide upload controls in read-only mode', async () => {
  await ready(false); expect(screen.queryByText('Agregar estudio radiográfico')).toBeNull(); expect(screen.getByRole('button', { name: 'Ver imagen' })).toBeTruthy();
});
it('previews only authenticated blob content and supports enlarged zoom with reset', async () => {
  await ready(false); await userEvent.click(screen.getByRole('button', { name: 'Ver imagen' }));
  expect((await screen.findByRole('img')).getAttribute('src')).toBe('blob:private-preview');
  const request = mock.mock.calls.find(([url]) => String(url).includes('/content?download=false'))![1]!;
  expect((request.headers as Record<string, string>).Authorization).toBe('Bearer test-token');
  await userEvent.click(screen.getByRole('button', { name: 'Ampliar imagen' })); const dialog = screen.getByRole('dialog');
  fireEvent.change(within(dialog).getByRole('slider', { name: 'Zoom' }), { target: { value: '250' } }); expect(within(dialog).getByText('250%')).toBeTruthy();
  expect(within(dialog).getByRole('img').style.width).toBe('250%'); await userEvent.click(within(dialog).getByRole('button', { name: 'Restablecer zoom' })); expect(within(dialog).getByText('100%')).toBeTruthy();
  fireEvent(dialog, new Event('cancel', { bubbles: true })); expect(screen.queryByRole('dialog')).toBeNull(); cleanup(); expect(revokeUrl).toHaveBeenCalledWith('blob:private-preview');
});
it('downloads original through authenticated endpoint', async () => {
  const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
  await ready(false); await userEvent.click(screen.getByRole('button', { name: 'Descargar original' }));
  await waitFor(() => expect(click).toHaveBeenCalled()); expect(mock.mock.calls.some(([url]) => String(url).includes('/content?download=true'))).toBe(true);
});
it('handles cross-patient access denial without showing server details', async () => {
  mock.mockResolvedValueOnce(Response.json({ title: 'private-storage-key' }, { status: 404 }));
  render(<RadiographsPanel patientId="unrelated" encounterId={null} canUpload={false} />);
  expect((await screen.findByRole('alert')).textContent).toContain('No tienes acceso'); expect(screen.queryByText('private-storage-key')).toBeNull(); expect(screen.queryByText('panoramica.png')).toBeNull();
});
it('rejects unsupported files without posting', async () => {
  await ready(); await userEvent.click(screen.getByText('Agregar estudio radiográfico'));
  fireEvent.change(screen.getByLabelText('Fecha de adquisición'), { target: { value: '2026-01-02' } });
  await userEvent.setup({ applyAccept: false }).upload(screen.getByLabelText('Archivos originales'), new File(['dcm'], 'study.dcm', { type: 'application/dicom' }));
  fireEvent.submit(screen.getByRole('button', { name: 'Guardar estudio' }).closest('form')!);
  expect((await screen.findByRole('alert')).textContent).toContain('Solo se admiten'); expect(mock.mock.calls.some(([, init]) => init?.method === 'POST')).toBe(false);
});
it('rejects more than six files', async () => {
  await ready(); await fill(); await userEvent.upload(screen.getByLabelText('Archivos originales'), Array.from({ length: 7 }, (_, i) => new File(['x'], `${i}.png`, { type: 'image/png' })));
  fireEvent.submit(screen.getByRole('button', { name: 'Guardar estudio' }).closest('form')!); expect((await screen.findByRole('alert')).textContent).toContain('entre 1 y 6');
});
it('disables file actions when private storage is unavailable but keeps metadata', async () => {
  data.storageAvailable = false; await ready(); expect((screen.getByRole('button', { name: 'Ver imagen' }) as HTMLButtonElement).disabled).toBe(true);
  expect((screen.getByRole('button', { name: 'Guardar estudio', hidden: true }).closest('fieldset') as HTMLFieldSetElement).disabled).toBe(true);
  expect(screen.getByText(/almacenamiento privado no está disponible/)).toBeTruthy();
});
it('renders an empty state', async () => {
  data.items = []; data.total = 0; render(<RadiographsPanel patientId="patient" encounterId={null} canUpload={false} />);
  expect(await screen.findByText('No hay estudios radiográficos registrados.')).toBeTruthy();
});
it('requests the next metadata page without eager image requests', async () => {
  data.total = 21; await ready(false); await userEvent.click(screen.getByRole('button', { name: 'Siguiente' }));
  await waitFor(() => expect(mock.mock.calls.some(([url]) => String(url).includes('page=2&pageSize=20'))).toBe(true));
});
it('ignores delayed image responses after unmount', async () => {
  await ready(false); let resolve!: (response: Response) => void; mock.mockImplementationOnce(() => new Promise(done => { resolve = done; }));
  await userEvent.click(screen.getByRole('button', { name: 'Ver imagen' })); cleanup(); resolve(new Response(new Blob(['x'], { type: 'image/png' }), { headers: { 'Content-Type': 'image/png' } }));
  await new Promise(done => setTimeout(done, 0)); expect(createUrl).not.toHaveBeenCalled();
});
