import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import PlansAndPaymentsPanel from '../modules/doctor/clinical/billing/PlansAndPaymentsPanel';
import { plansPaymentsApi } from '../modules/doctor/clinical/billing/api';
import type { BillingPlan } from '../modules/doctor/clinical/billing/types';
import type { Context } from '../modules/doctor/clinical/types';
import { ApiError } from '../services/api';

const access = vi.hoisted(() => ({ permissions: ['payments.view', 'payments.create', 'treatments.update'] }));
vi.mock('../modules/admin/shared', () => ({ usePermissions: () => (permission: string) => access.permissions.includes(permission) }));
vi.mock('../modules/doctor/clinical/billing/api', () => ({ plansPaymentsApi: { get: vi.fn(), save: vi.fn(), pay: vi.fn(), history: vi.fn() } }));

const patient: Context['patient'] = { id: 'synthetic-patient', firstName: 'Ana', lastName: 'Prueba', age: 99,
  birthDate: '2000-01-01', phone: '70000000', email: 'patient@example.test', documentType: 'CI', documentNumber: '00123' };
function fixture(id = 'plan-a'): BillingPlan {
  return { id, title: id === 'plan-a' ? 'Tratamiento A' : 'Tratamiento B', status: 'IN_PROGRESS', episodeId: 'episode', episodeTitle: 'Consulta',
    doctorId: 'doctor', doctorName: 'Profesional Prueba', doctorLicense: '12345', canEdit: true, canPay: true,
    metadata: { id: 'version', revision: 1, planDate: '2026-01-20', diagnosis: 'Diagnóstico guardado', extractions: null,
      description: 'Plan guardado', signatureName: null, signatureImageData: null,
      installments: [{ number: 1, amount: 50, dueDate: '2026-02-15' }, { number: 2, amount: 50, dueDate: '2026-03-15' }] },
    finance: { accountId: 'account', total: 100, paid: 20, pending: 80, paymentStatus: 'IN_PROGRESS', nextDueDate: '2026-02-15',
      installments: [{ number: 1, amount: 50, dueDate: '2026-02-15', paidAmount: 20, cumulativePaid: 20, paymentIds: ['payment-old'], signatureNames: [] },
        { number: 2, amount: 50, dueDate: '2026-03-15', paidAmount: 0, cumulativePaid: 20, paymentIds: [], signatureNames: [] }],
      payments: [{ id: 'payment-old', amount: 20, effectiveAmount: 20, paidAt: '2026-02-01T12:00:00Z', paymentMethod: 'CASH', reference: 'REC-OLD', signatureName: null, signatureImageData: null }] } };
}
let stored: BillingPlan[];
beforeEach(() => {
  vi.clearAllMocks(); access.permissions = ['payments.view', 'payments.create', 'treatments.update']; stored = [fixture()];
  HTMLDialogElement.prototype.showModal = function () { this.setAttribute('open', ''); };
  HTMLDialogElement.prototype.close = function () { this.removeAttribute('open'); };
  vi.mocked(plansPaymentsApi.get).mockImplementation(async () => ({ plans: structuredClone(stored) }));
  vi.mocked(plansPaymentsApi.save).mockImplementation(async (_patient, planId, input) => {
    const original = stored.find(plan => plan.id === planId)!;
    const next = { ...original, metadata: { ...input, id: 'version-2', revision: 2 } };
    stored = stored.map(plan => plan.id === planId ? next : plan); return structuredClone(next);
  });
  vi.mocked(plansPaymentsApi.pay).mockImplementation(async (_patient, planId, input) => {
    const original = stored.find(plan => plan.id === planId)!;
    const payment = { id: 'payment-new', amount: input.amount, effectiveAmount: input.amount, paidAt: '2026-02-02T12:00:00Z',
      paymentMethod: input.paymentMethod, reference: input.reference, signatureName: input.signatureName, signatureImageData: input.signatureImageData };
    const next = { ...original, finance: { ...original.finance!, paid: original.finance!.paid + input.amount,
      pending: original.finance!.pending - input.amount, payments: [...original.finance!.payments, payment] } };
    stored = stored.map(plan => plan.id === planId ? next : plan); return { plan: structuredClone(next), payment };
  });
  vi.mocked(plansPaymentsApi.history).mockResolvedValue([]);
});
afterEach(() => vi.restoreAllMocks());

async function open() { const view = render(<PlansAndPaymentsPanel patient={patient} admission={null} canPrint />); await screen.findByLabelText('Plan del paciente'); return view; }
it('opens the specific treatment selected from the patient summary without writing data', async () => {
  stored=[fixture(),fixture('plan-b')];
  render(<PlansAndPaymentsPanel patient={patient} admission={null} canPrint initialPlanId="plan-b"/>);
  const selection=await screen.findByLabelText('Plan del paciente');
  expect((selection as HTMLSelectElement).value).toBe('plan-b');
  expect(plansPaymentsApi.save).not.toHaveBeenCalled();
  expect(plansPaymentsApi.pay).not.toHaveBeenCalled();
});
async function edit() { await userEvent.click(screen.getByRole('button', { name: 'Habilitar edición' })); }
async function save() { await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' })); await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Sí' })); }
async function payment(amount = '10') { await userEvent.click(screen.getByRole('button', { name: 'Registrar pago' })); fireEvent.change(screen.getByLabelText('Importe del pago'), { target: { value: amount } }); }
function change(label: string, value: string) { fireEvent.change(screen.getByLabelText(label, { exact: true }), { target: { value } }); }

it('loads existing plans and switches their persisted metadata without inventing a plan', async () => {
  stored.push({ ...fixture('plan-b'), metadata: { ...fixture('plan-b').metadata!, diagnosis: 'Segundo diagnóstico' } });
  await open(); expect((screen.getByLabelText('Diagnóstico') as HTMLInputElement).value).toBe('Diagnóstico guardado');
  expect(screen.getByLabelText('Diagnóstico').matches(':disabled')).toBe(true);
  change('Plan del paciente', 'plan-b'); expect((screen.getByLabelText('Diagnóstico') as HTMLInputElement).value).toBe('Segundo diagnóstico');
  expect(plansPaymentsApi.save).not.toHaveBeenCalled(); expect(screen.queryByRole('button', { name: 'Crear plan' })).toBeNull();
});

it('confirms metadata changes, saves a new revision, and reloads the saved values', async () => {
  const view = await open(); await edit(); change('Diagnóstico', 'Diagnóstico editado');
  await userEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  expect(plansPaymentsApi.save).not.toHaveBeenCalled(); await userEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'No' }));
  expect(plansPaymentsApi.save).not.toHaveBeenCalled(); await save(); await screen.findByText('Plan y calendario guardados.');
  expect(plansPaymentsApi.save).toHaveBeenCalledWith(patient.id, 'plan-a', expect.objectContaining({ expectedRevision: 1, diagnosis: 'Diagnóstico editado' }));
  expect(screen.getByLabelText('Diagnóstico').matches(':disabled')).toBe(true);
  view.unmount(); await open(); expect((screen.getByLabelText('Diagnóstico') as HTMLInputElement).value).toBe('Diagnóstico editado');
});

it('preserves entered metadata and editing after a save failure', async () => {
  vi.mocked(plansPaymentsApi.save).mockRejectedValueOnce(new ApiError(409, 'La revisión cambió.'));
  await open(); await edit(); change('Diagnóstico', 'Entrada conservada'); await save(); await screen.findByRole('alert');
  expect((screen.getByLabelText('Diagnóstico') as HTMLInputElement).value).toBe('Entrada conservada');
  expect(screen.getByRole('button', { name: 'Guardar cambios' })).toBeTruthy();
});

it('keeps one idempotency key for a failed payment retry and changes it when the payload changes', async () => {
  vi.mocked(plansPaymentsApi.pay).mockRejectedValue(new ApiError(400, 'Referencia inválida.'));
  await open(); await payment(); await userEvent.click(screen.getByRole('button', { name: 'Confirmar pago' })); await screen.findByRole('alert');
  expect((screen.getByLabelText('Importe del pago') as HTMLInputElement).value).toBe('10');
  await userEvent.click(screen.getByRole('button', { name: 'Confirmar pago' })); await waitFor(() => expect(plansPaymentsApi.pay).toHaveBeenCalledTimes(2));
  const first = vi.mocked(plansPaymentsApi.pay).mock.calls[0][2], second = vi.mocked(plansPaymentsApi.pay).mock.calls[1][2];
  expect(second).toEqual(first); expect(first.idempotencyKey).toBeTruthy();
  change('Referencia', 'Otra referencia'); await userEvent.click(screen.getByRole('button', { name: 'Confirmar pago' }));
  await waitFor(() => expect(plansPaymentsApi.pay).toHaveBeenCalledTimes(3));
  expect(vi.mocked(plansPaymentsApi.pay).mock.calls[2][2].idempotencyKey).not.toBe(first.idempotencyKey);
});

it('preserves an uncertain payment and its key across closing and reopening until a retry resolves it', async () => {
  vi.mocked(plansPaymentsApi.pay).mockRejectedValueOnce(new TypeError('Failed to fetch'));
  await open(); await payment('10'); change('Referencia', 'RETRY-REF');
  await userEvent.click(screen.getByRole('button', { name: 'Confirmar pago' })); await screen.findByRole('alert');
  const original = vi.mocked(plansPaymentsApi.pay).mock.calls[0][2];
  expect(screen.getByLabelText('Importe del pago').matches(':disabled')).toBe(true);
  expect(screen.getByLabelText('Referencia').matches(':disabled')).toBe(true);
  await userEvent.click(screen.getByRole('button', { name: 'Cancelar' }));
  expect(screen.getByLabelText('Plan del paciente').matches(':disabled')).toBe(true);
  await userEvent.click(screen.getByRole('button', { name: /Registrar pago|Reintentar pago|Resolver pago/ }));
  expect((screen.getByLabelText('Importe del pago') as HTMLInputElement).value).toBe('10');
  expect((screen.getByLabelText('Referencia') as HTMLInputElement).value).toBe('RETRY-REF');
  await userEvent.click(screen.getByRole('button', { name: /Confirmar pago|Reintentar pago|Reintentar confirmación/ }));
  await screen.findByText('Pago registrado. El comprobante está disponible.');
  expect(vi.mocked(plansPaymentsApi.pay).mock.calls[1][2]).toEqual(original);
  expect(screen.getByLabelText('Plan del paciente').matches(':disabled')).toBe(false);
});

it('records a real payment result before exposing its receipt and updated balance', async () => {
  await open(); await payment('30'); change('Referencia', 'REC-NEW');
  await userEvent.click(screen.getByRole('button', { name: 'Confirmar pago' })); await screen.findByText('Pago registrado. El comprobante está disponible.');
  expect(screen.queryByRole('dialog')).toBeNull();
  expect((screen.getByLabelText('Comprobante de pago') as HTMLSelectElement).value).toBe('payment-new');
  expect(screen.getByRole('button', { name: 'Imprimir comprobante' }).matches(':disabled')).toBe(false);
  expect(plansPaymentsApi.pay).toHaveBeenCalledWith(patient.id, 'plan-a', expect.objectContaining({ amount: 30, reference: 'REC-NEW' }));
});

it('rejects zero, negative, over-balance and excessive-precision payment amounts without sending a request', async () => {
  await open(); await payment();
  for (const amount of ['0', '-1', '81', '0.001']) {
    change('Importe del pago', amount);
    fireEvent.submit(screen.getByLabelText('Importe del pago').closest('form')!);
    expect(await screen.findByRole('alert')).toBeTruthy();
    expect(plansPaymentsApi.pay).not.toHaveBeenCalled();
  }
});

it('does not present future installments as payments or issue a receipt for an empty ledger', async () => {
  stored[0].finance = { ...stored[0].finance!, paid: 0, pending: 100, payments: [], installments: stored[0].finance!.installments.map(row => ({ ...row, paidAmount: 0, cumulativePaid: 0, paymentIds: [], signatureNames: [] })) };
  await open(); expect(screen.queryByLabelText('Comprobante de pago')).toBeNull();
  expect(screen.getByRole('button', { name: 'Imprimir comprobante' }).matches(':disabled')).toBe(true);
  expect(within(screen.getByRole('region', { name: 'Calendario de cuotas' })).getAllByText('—')).toHaveLength(4);
});

it('blocks payments when there is no accepted financial account', async () => {
  stored[0] = { ...stored[0], status: 'DRAFT', canPay: false, finance: null };
  await open(); expect(screen.queryByRole('button', { name: 'Registrar pago' })).toBeNull();
  expect(screen.queryByRole('button', { name: 'Imprimir comprobante' })).toBeNull();
  expect(screen.getByText(/aún no tiene una cuenta financiera/)).toBeTruthy();
});

it('hides financial actions and write controls without their permissions', async () => {
  access.permissions = []; stored[0].canEdit = false; stored[0].canPay = false;
  await open(); expect(screen.queryByRole('button', { name: 'Registrar pago' })).toBeNull();
  expect(screen.queryByRole('button', { name: 'Habilitar edición' })).toBeNull();
  expect(screen.queryByRole('button', { name: 'Imprimir comprobante' })).toBeNull();
  expect(screen.queryByRole('region', { name: 'Calendario de cuotas' })).toBeNull();
  expect(screen.queryByLabelText('Monto de cuota 1')).toBeNull();
});

it('clears the prior payment dialog and receipt when the patient changes', async () => {
  const view = await open(); await payment(); change('Referencia', 'Private reference');
  vi.mocked(plansPaymentsApi.get).mockResolvedValueOnce({ plans: [] });
  view.rerender(<PlansAndPaymentsPanel patient={{ ...patient, id: 'other-patient', firstName: 'Otra' }} admission={null} canPrint />);
  await screen.findByText(/No hay planes registrados/);
  expect(screen.queryByRole('dialog')).toBeNull(); expect(screen.queryByText('Private reference')).toBeNull();
  expect(screen.queryByLabelText('Comprobante de pago')).toBeNull();
});

it('loads historical plan revisions as read-only without changing current financial records', async () => {
  stored[0].metadata!.revision = 2;
  const old = { ...stored[0].metadata!, id: 'older', revision: 1, diagnosis: 'Diagnóstico histórico' };
  vi.mocked(plansPaymentsApi.history).mockResolvedValueOnce([old]);
  await open(); await userEvent.click(screen.getByRole('button', { name: 'Consultar versiones anteriores' }));
  await screen.findByLabelText('Versión del plan'); change('Versión del plan', '1');
  expect((screen.getByLabelText('Diagnóstico') as HTMLInputElement).value).toBe('Diagnóstico histórico');
  expect(screen.getByLabelText('Diagnóstico').matches(':disabled')).toBe(true);
  expect(screen.queryByRole('button', { name: 'Habilitar edición' })).toBeNull();
  expect(plansPaymentsApi.save).not.toHaveBeenCalled(); expect(plansPaymentsApi.pay).not.toHaveBeenCalled();
});
