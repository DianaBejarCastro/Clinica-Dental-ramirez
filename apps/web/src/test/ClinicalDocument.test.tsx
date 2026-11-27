import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import ClinicalDocumentActions from '../modules/doctor/clinical/document/ClinicalDocumentActions';
import { api } from '../services/api';

vi.mock('../services/api', () => ({ api: vi.fn() }));
const pdf = vi.hoisted(() => ({ destroy: vi.fn(), cancel: vi.fn(), getPage: vi.fn() }));
vi.mock('pdfjs-dist', () => ({ GlobalWorkerOptions: {}, getDocument: () => ({ destroy: pdf.destroy, promise: Promise.resolve({ numPages: 2, getPage: pdf.getPage }) }) }));
const create = vi.fn(() => 'blob:clinical'), revoke = vi.fn();
const original = new Blob(['%PDF-original'], { type: 'application/pdf' });
beforeEach(() => {
  vi.clearAllMocks();
  Object.defineProperty(original, 'arrayBuffer', { configurable: true, value: async () => new ArrayBuffer(20) });
  vi.mocked(api).mockResolvedValue(original);
  vi.stubGlobal('URL', class extends URL { static createObjectURL = create; static revokeObjectURL = revoke; });
  HTMLDialogElement.prototype.showModal = function () { this.setAttribute('open', ''); };
  vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined);
  pdf.getPage.mockResolvedValue({ getViewport: () => ({ width: 595, height: 842 }), render: () => ({ promise: Promise.resolve(), cancel: pdf.cancel }), getTextContent: async () => ({ items: [{ str: 'Historia de prueba' }] }) });
});
afterEach(() => { cleanup(); vi.unstubAllGlobals(); vi.restoreAllMocks(); });
it('previews multiple pages, exposes text, audits and downloads the same bytes, then cleans up', async () => {
  render(<ClinicalDocumentActions patientId="patient"/>);
  fireEvent.click(screen.getByText('Ver documento'));
  await screen.findByText('Historia de prueba');
  fireEvent.click(screen.getByText('Siguiente'));
  await waitFor(() => expect(pdf.getPage).toHaveBeenCalledWith(2));
  expect(screen.getByText('Página 2 de 2')).toBeTruthy();
  fireEvent.change(screen.getByLabelText('Zoom'), { target: { value: '200' } });
  expect(document.querySelector('canvas')?.style.width).toBe('200%');
  fireEvent.click(within(screen.getByRole('dialog')).getByText('Descargar PDF'));
  await waitFor(() => expect(api).toHaveBeenCalledTimes(2));
  expect(vi.mocked(api).mock.calls[1].slice(0, 3)).toEqual(['/api/doctor/patients/patient/history/document/events', 'POST', { action: 'download' }]);
  expect(create).toHaveBeenCalledTimes(1); expect(create).toHaveBeenCalledWith(original);
  await waitFor(() => expect(HTMLAnchorElement.prototype.click).toHaveBeenCalledTimes(1));
  fireEvent.click(screen.getByLabelText('Cerrar'));
  expect(revoke).toHaveBeenCalledWith('blob:clinical'); expect(pdf.destroy).toHaveBeenCalled();
});
it('ignores a response after closing and aborts its request', async () => {
  let resolve!: (value: Blob) => void;
  vi.mocked(api).mockReturnValue(new Promise<Blob>(done => { resolve = done; }));
  render(<ClinicalDocumentActions patientId="patient"/>);
  fireEvent.click(screen.getByText('Ver documento'));
  const signal = vi.mocked(api).mock.calls[0][4] as AbortSignal;
  fireEvent.click(screen.getByLabelText('Cerrar')); resolve(original);
  await waitFor(() => expect(signal.aborted).toBe(true)); expect(create).not.toHaveBeenCalled();
});
it('does not download if the audit request fails and displays a generic error', async () => {
  render(<ClinicalDocumentActions patientId="patient"/>); fireEvent.click(screen.getByText('Ver documento'));
  await screen.findByText('Historia de prueba'); vi.mocked(api).mockRejectedValueOnce(new Error('private details'));
  fireEvent.click(within(screen.getByRole('dialog')).getByText('Descargar PDF'));
  expect((await screen.findByRole('alert')).textContent).not.toContain('private details');
  expect(HTMLAnchorElement.prototype.click).not.toHaveBeenCalled();
});
it('uses the audited direct download endpoint and rejects non-PDF content', async () => {
  vi.mocked(api).mockResolvedValueOnce(new Blob(['html'], { type: 'text/html' }));
  render(<ClinicalDocumentActions patientId="patient"/>); fireEvent.click(screen.getByText('Descargar PDF'));
  await screen.findByRole('alert'); expect(create).not.toHaveBeenCalled();
  expect(vi.mocked(api).mock.calls[0][0]).toContain('?download=true');
});
it('audits printing before printing the existing blob frame', async () => {
  render(<ClinicalDocumentActions patientId="patient"/>); fireEvent.click(screen.getByText('Ver documento'));
  await screen.findByText('Historia de prueba');
  const frame = screen.getByTitle('Documento para impresión') as HTMLIFrameElement;
  const print = vi.spyOn(frame.contentWindow!, 'print').mockImplementation(() => undefined);
  fireEvent.load(frame); fireEvent.click(screen.getByText('Imprimir'));
  await waitFor(() => expect(print).toHaveBeenCalledTimes(1));
  expect(vi.mocked(api).mock.calls[1][2]).toEqual({ action: 'print' });
  expect(create).toHaveBeenCalledTimes(1);
});
it('reports page rendering errors without exposing details and still permits downloading', async () => {
  pdf.getPage.mockRejectedValueOnce(new Error('sensitive text'));
  render(<ClinicalDocumentActions patientId="patient"/>); fireEvent.click(screen.getByText('Ver documento'));
  expect((await screen.findByRole('alert')).textContent).toContain('No se pudo mostrar esta página');
  fireEvent.click(within(screen.getByRole('dialog')).getByText('Descargar PDF'));
  await waitFor(() => expect(HTMLAnchorElement.prototype.click).toHaveBeenCalledTimes(1));
});
it('discards the previous patient document before switching patients', async () => {
  const view = render(<ClinicalDocumentActions patientId="first"/>);
  fireEvent.click(screen.getByText('Ver documento')); await screen.findByText('Historia de prueba');
  view.rerender(<ClinicalDocumentActions patientId="second"/>);
  expect(screen.queryByRole('dialog')).toBeNull(); expect(revoke).toHaveBeenCalledWith('blob:clinical');
  fireEvent.click(screen.getByText('Descargar PDF'));
  await waitFor(() => expect(api).toHaveBeenCalledTimes(2));
  expect(vi.mocked(api).mock.calls[1][0]).toBe('/api/doctor/patients/second/history/document?download=true');
  expect(vi.mocked(api).mock.calls[1][1]).toBe('GET');
});
