import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import OrthodonticDentalPanel from '../modules/doctor/orthodontics/dental/OrthodonticDentalPanel';
import { archSum, boltonRatio, lowerTeeth, upperTeeth, type DentalInput, type DentalRecord } from '../modules/doctor/orthodontics/dental/types';

let stored: DentalRecord | null, writes: DentalInput[], failure: boolean;
const study = { id: 'panoramic', studyType: 'PANORAMIC', acquiredOn: '2026-01-01', uploadedAt: '', uploadedBy: 'doctor', region: null, dentalToothId: null, notes: null, findings: null, clinicalEncounterId: null, files: [] };
beforeEach(() => {
  stored = null; writes = []; failure = false;
  HTMLDialogElement.prototype.showModal = function () { this.setAttribute('open', ''); };
  HTMLDialogElement.prototype.close = function () { this.removeAttribute('open'); };
  vi.stubGlobal('fetch', vi.fn(async (url, init) => {
    if (String(url).includes('/radiographs?')) return Response.json({ items: [study], total: 1, page: 1, pageSize: 100, storageAvailable: true });
    if (String(url).endsWith('/history')) return Response.json(stored ? [{ ...stored, id: 'old', revision: 1, overjetMm: -2 }] : []);
    if (init?.method === 'PUT') {
      if (failure) return Response.json({ title: 'Conflicto' }, { status: 409 });
      const input: DentalInput = JSON.parse(init.body); writes.push(input);
      stored = { ...input, id: 'record', revision: (stored?.revision ?? 0) + 1, updatedAt: '2026-12-02T10:00:00Z', updatedByUserId: 'doctor', boltonAnteriorPercent: boltonRatio(input.toothWidths, true), boltonTotalPercent: boltonRatio(input.toothWidths, false) };
      return Response.json(stored);
    }
    return Response.json({ record: stored });
  }));
});
afterEach(() => vi.unstubAllGlobals());
async function open() {
  const view = render(<OrthodonticDentalPanel patientId="synthetic" canEdit canPrint />);
  await screen.findByRole('heading', { name: 'Análisis de Bolton' });
  await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' })); return view;
}
async function save() {
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Sí' }));
  await screen.findByText(/Cambios guardados\. Versión/);
}
const change = (label: string, value: string) => fireEvent.change(screen.getByLabelText(label, { exact: true }), { target: { value } });

it('calculates Bolton only from complete exact groups and never substitutes missing measurements', () => {
  const measurements = [...upperTeeth.map(fdiCode => ({ fdiCode, widthMm: 10 })), ...lowerTeeth.map(fdiCode => ({ fdiCode, widthMm: 8 }))];
  expect(archSum(measurements, 'UPPER')).toBe(120); expect(boltonRatio(measurements, true)).toBe(80); expect(boltonRatio(measurements, false)).toBe(80);
  expect(boltonRatio(measurements.filter(item => item.fdiCode !== 16), true)).toBe(80);
  expect(boltonRatio(measurements.filter(item => item.fdiCode !== 16), false)).toBeNull();
  expect(boltonRatio(measurements.filter(item => item.fdiCode !== 11), true)).toBeNull();
});
it('starts locked, requires confirmation and supports incomplete drafts', async () => {
  render(<OrthodonticDentalPanel patientId="synthetic" canEdit canPrint />);
  await screen.findByRole('heading', { name: 'Análisis de Bolton' });
  expect(screen.getByLabelText('Diámetro mesiodistal FDI 16').matches(':disabled')).toBe(true);
  await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' }));
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' })); expect(writes).toHaveLength(0);
  await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'No' })); expect(writes).toHaveLength(0);
  await save(); expect(writes[0].toothWidths).toEqual([]); expect(writes[0].overjetMm).toBeNull();
  expect(screen.getByLabelText('Diámetro mesiodistal FDI 16').matches(':disabled')).toBe(true);
});
it('saves and reloads measurements, referrals and links, then removes them', async () => {
  let view = await open(); await screen.findByRole('option', { name: /2026-01-01/ });
  change('Diámetro mesiodistal FDI 16', '11.5'); change('Overjet (horizontal)', '-2');
  change('Hallazgos radiográficos', 'Hallazgo sintético'); change('Estudio panorámico', 'panoramic');
  await userEvent.click(screen.getByLabelText('Cirugía', { exact: true })); await save();
  expect(writes[0].toothWidths).toEqual([{ fdiCode: 16, widthMm: 11.5 }]); expect(writes[0].radiographs[0].radiographId).toBe('panoramic');
  view.unmount(); view = await open(); expect((screen.getByLabelText('Diámetro mesiodistal FDI 16') as HTMLInputElement).value).toBe('11.5');
  change('Diámetro mesiodistal FDI 16', ''); change('Estudio panorámico', ''); await userEvent.click(screen.getByLabelText('Cirugía', { exact: true })); await save();
  expect(writes[1].toothWidths).toEqual([]); expect(writes[1].radiographs).toEqual([]); expect(writes[1].referrals).toEqual([]);
  view.unmount(); render(<OrthodonticDentalPanel patientId="synthetic" canEdit canPrint />);
  await screen.findByRole('heading', { name: 'Análisis de Bolton' }); expect((screen.getByLabelText('Diámetro mesiodistal FDI 16') as HTMLInputElement).value).toBe('');
});
it('clears conditional crossbite and Angle division fields', async () => {
  await open();
  await userEvent.click(within(screen.getByRole('group', { name: 'Relación molar (Angle)' })).getByLabelText('Clase II'));
  change('División de Clase II', 'DIV_1');
  await userEvent.click(within(screen.getByRole('group', { name: 'Relación molar (Angle)' })).getByLabelText('Clase I'));
  await userEvent.click(within(screen.getByRole('group', { name: 'Mordidas cruzadas posteriores' })).getByLabelText('Sí'));
  await userEvent.click(within(screen.getByRole('group', { name: 'Tipo de mordida cruzada' })).getByLabelText('Unilateral'));
  await userEvent.click(screen.getByLabelText('Lado izquierdo'));
  await userEvent.click(within(screen.getByRole('group', { name: 'Mordidas cruzadas posteriores' })).getByLabelText('No', { exact: true })); await save();
  expect(writes[0]).toMatchObject({ angleDivision: null, posteriorCrossbite: false, crossbiteType: null, crossbiteLeft: null, crossbiteRight: null });
});
it('preserves user input and editing after save failure', async () => {
  await open(); failure = true; change('Hallazgos radiográficos', 'No perder');
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' })); await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Sí' }));
  expect(await screen.findByRole('alert')).toBeTruthy(); expect((screen.getByLabelText('Hallazgos radiográficos') as HTMLTextAreaElement).value).toBe('No perder');
  expect(screen.getByRole('button', { name: 'Guardar cambios' })).toBeTruthy(); expect(writes).toHaveLength(0);
});
it('displays historical versions as read-only without changing current data', async () => {
  await open(); change('Overjet (horizontal)', '3'); await save();
  await userEvent.click(screen.getByRole('button', { name: 'Consultar versiones anteriores' }));
  await screen.findByRole('option', { name: /Versión 1 ·/ }); change('Versión del análisis dental', '1');
  expect((screen.getByLabelText('Overjet (horizontal)') as HTMLInputElement).value).toBe('-2');
  expect(screen.queryByRole('button', { name: 'Habilitar edición' })).toBeNull(); expect(screen.getByLabelText('Overjet (horizontal)').matches(':disabled')).toBe(true);
  change('Versión del análisis dental', ''); expect((screen.getByLabelText('Overjet (horizontal)') as HTMLInputElement).value).toBe('3');
});
it('does not expose editing without write permission', async () => {
  render(<OrthodonticDentalPanel patientId="synthetic" canEdit={false} canPrint />); await screen.findByRole('heading', { name: 'Análisis de Bolton' });
  expect(screen.queryByRole('button', { name: 'Habilitar edición' })).toBeNull(); expect(screen.getByLabelText('Hallazgos radiográficos').matches(':disabled')).toBe(true);
});
