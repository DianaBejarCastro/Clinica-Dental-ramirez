import { useClinicalDraft } from '../../../../services/useClinicalDraft';
import { useEffect, useRef, useState, type ReactNode } from 'react';
import { ApiError } from '../../../../services/api';
import { documentLabel } from '../../../../components/IdentityDocumentFields';
import { usePermissions } from '../../../admin/shared';
import SignatureField from '../../implantSurgery/SignatureField';
import { admissionAge } from '../PatientAdmissionSheet';
import type { Context } from '../types';
import { plansPaymentsApi } from './api';
import type { BillingPlan, PaymentInput, PlanMetadata, PlanMetadataInput } from './types';
import './plans-payments.css';

const currency = (value: number) => `Bs. ${value.toLocaleString('es-BO', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
const date = (value: string | null | undefined) => value ? new Date(value.length === 10 ? `${value}T12:00:00-04:00` : value).toLocaleDateString('es-BO', { timeZone: 'America/La_Paz' }) : 'No registrado';
const display = (value: string | null | undefined) => value?.trim() || 'No registrado';
const statuses: Record<string, string> = { PAID: 'Pagado', PENDING: 'Pendiente', PARTIAL: 'En curso', DRAFT: 'Borrador', PROPOSED: 'Propuesto', ACCEPTED: 'Aceptado', IN_PROGRESS: 'En curso', COMPLETED: 'Completado', CANCELLED: 'Cancelado' };
function formFrom(value: PlanMetadata | null): PlanMetadataInput {
  return { expectedRevision: value?.revision ?? null, planDate: value?.planDate ?? null, diagnosis: value?.diagnosis ?? null,
    extractions: value?.extractions ?? null, description: value?.description ?? null, signatureName: value?.signatureName ?? null,
    signatureImageData: value?.signatureImageData ?? null, installments: value?.installments.map(row => ({ ...row })) ?? [] };
}
function errorMessage(error: unknown, saving = false) {
  const recovery = saving ? 'Tus datos se conservan. Puedes volver a intentarlo.' : 'Vuelve a intentar la carga.';
  if (error instanceof ApiError) {
    if ([404, 405].includes(error.status)) return `El servicio de planes y pagos no está disponible. Solicita actualizar la API y aplicar su migración. ${recovery}`;
    if (error.status === 403) return 'No tienes permiso para realizar esta operación.';
    if (error.status === 409) return `${error.message === 'No se pudo completar la solicitud.' ? 'La información financiera cambió. Consulta la versión actual antes de continuar.' : error.message} ${recovery}`;
    if (error.status < 500 && error.message !== 'No se pudo completar la solicitud.') return `${error.message} ${recovery}`;
  }
  return `No fue posible ${saving ? 'guardar la operación' : 'cargar los planes y pagos'}. ${recovery}`;
}
function Icon({ kind = 'plan' }: { kind?: 'plan' | 'paid' | 'balance' | 'status' | 'date' | 'payment' | 'print' }) {
  return <svg className="billing-icon" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" aria-hidden="true">
    {kind === 'paid' ? <><ellipse cx="10" cy="5" rx="7" ry="3" /><path d="M3 5v5c0 4 14 4 14 0V5M3 10v5c0 4 14 4 14 0v-5M8 19c4 3 12 1 12-2V9" /></> : kind === 'status' ? <><circle cx="12" cy="12" r="9" /><path d="m7 12 3 3 7-7" /></> : kind === 'date' ? <><rect x="3" y="5" width="18" height="16" rx="2" /><path d="M7 2v6m10-6v6M3 10h18m-14 5h3m4 0h3" /></> : kind === 'payment' ? <><circle cx="12" cy="12" r="9" /><path d="M6 12h12m-6-6v12" /></> : kind === 'print' ? <><path d="M6 9V3h12v6M6 18H3V9h18v9h-3M6 14h12v7H6Z" /></> : <><rect x="2" y="4" width="20" height="16" rx="3" /><path d="M2 9h20M6 15h5m5 0h2" /></>}
  </svg>;
}
function Card({ title, children, className = '' }: { title: string; children: ReactNode; className?: string }) {
  return <section className={`billing-card ${className}`}><h2><Icon />{title}</h2><div className="billing-card-body">{children}</div></section>;
}
function Modal({ title, busy, onClose, children }: { title: string; busy: boolean; onClose: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => { const previous = document.activeElement as HTMLElement | null; const dialog = ref.current; dialog?.showModal(); return () => { dialog?.close(); previous?.focus(); }; }, []);
  return <dialog ref={ref} className="billing-dialog" aria-label={title} onCancel={event => { event.preventDefault(); if (!busy) onClose(); }}><h2>{title}</h2>{children}</dialog>;
}

export default function PlansAndPaymentsPanel({ patient, admission, canPrint, initialPlanId }: {
  patient: Context['patient']; admission: Context['admission']; canPrint: boolean; initialPlanId?: string;
}) {
  const permissions = usePermissions();
  const [plans, setPlans] = useState<BillingPlan[]>([]); const [selectedId, setSelectedId] = useState('');
  const [form, setForm] = useState<PlanMetadataInput>(() => formFrom(null));
  const [loading, setLoading] = useState(true); const [error, setError] = useState('');
  const [editing, setEditing] = useState(false); const [busy, setBusy] = useState(false); const [confirmation, setConfirmation] = useState(false);
  const [saved, setSaved] = useState(''); const [refresh, setRefresh] = useState(0);
  const [activeCard, setActiveCard] = useState<'payments' | 'plan'>('payments');
  const [history, setHistory] = useState<PlanMetadata[]>([]); const [viewedVersion, setViewedVersion] = useState<number | null>(null);
  const [historyBusy, setHistoryBusy] = useState(false);
  const [paymentOpen, setPaymentOpen] = useState(false); const [paymentError, setPaymentError] = useState('');
  const [paymentUncertain, setPaymentUncertain] = useState(false);
  const [paymentForm, setPaymentForm] = useState({ amount: '', paymentMethod: '', reference: '', notes: '', signatureName: '', signatureImageData: null as string | null });
  const [receiptId, setReceiptId] = useState(''); const [printing, setPrinting] = useState(false);
  const paymentKey = useRef(''); const busyRef = useRef(false); const currentPatient = useRef(patient.id); currentPatient.current = patient.id;
  const selectedRef = useRef(selectedId); selectedRef.current = selectedId;
  const paymentCard = useRef<HTMLElement>(null); const planCard = useRef<HTMLElement>(null);
  const selected = plans.find(plan => plan.id === selectedId) ?? null;
  const finance = permissions('payments.view') ? selected?.finance ?? null : null;
  const writable = !!selected?.canEdit && permissions('treatments.update') && viewedVersion === null;
  const canPay = !!selected?.canPay && permissions('payments.create') && permissions('payments.view') && (finance?.pending ?? 0) > 0;
  useClinicalDraft('billing-plan', editing || paymentOpen, async () => { throw new Error('Guarda o cancela los cambios de esta sección antes de cambiar de tratamiento o finalizar la consulta.'); });
  const disabled = !writable || !editing || busy;
  const receipt = finance?.payments.find(payment => payment.id === receiptId) ?? finance?.payments[0] ?? null;
  useEffect(() => {
    const controller = new AbortController(); setLoading(true); setError(''); setPlans([]); setSelectedId(''); setForm(formFrom(null));
    setEditing(false); setConfirmation(false); setPaymentOpen(false); setPaymentError(''); setPaymentUncertain(false); setHistory([]); setViewedVersion(null); setSaved(''); setReceiptId('');
    void plansPaymentsApi.get(patient.id, controller.signal).then(value => {
      if (controller.signal.aborted) return;
      setPlans(value.plans); const first = value.plans.find(plan => plan.id === initialPlanId) ?? value.plans[0]; setSelectedId(first?.id ?? ''); setForm(formFrom(first?.metadata ?? null));
    }).catch(reason => { if (!controller.signal.aborted) setError(errorMessage(reason)); }).finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [patient.id, refresh, initialPlanId]);
  function choosePlan(id: string) {
    const plan = plans.find(value => value.id === id); setSelectedId(id); setForm(formFrom(plan?.metadata ?? null)); setEditing(false);
    setError(''); setSaved(''); setHistory([]); setViewedVersion(null); setReceiptId('');
  }
  function replacePlan(value: BillingPlan) { setPlans(current => current.map(plan => plan.id === value.id ? value : plan)); }
  async function savePlan() {
    if (!selected || !writable || !editing || busyRef.current) return;
    const patientId = patient.id, planId = selected.id;
    if (form.installments.some(row => !row.dueDate || !Number.isFinite(row.amount) || row.amount <= 0 || Math.abs(row.amount * 100 - Math.round(row.amount * 100)) > .00001)) {
      setConfirmation(false); setError('Cada cuota debe tener una fecha y un importe positivo con hasta dos decimales.'); return;
    }
    busyRef.current = true; setBusy(true); setError(''); setSaved('');
    try {
      const value = await plansPaymentsApi.save(patientId, planId, { ...form, installments: form.installments.map((row, index) => ({ ...row, number: index + 1 })) });
      if (currentPatient.current === patientId && selectedRef.current === planId) { replacePlan(value); setForm(formFrom(value.metadata)); setEditing(false); setHistory([]); setSaved('Plan y calendario guardados.'); }
    } catch (reason) { if (currentPatient.current === patientId && selectedRef.current === planId) setError(errorMessage(reason, true)); }
    finally { busyRef.current = false; setBusy(false); setConfirmation(false); }
  }
  function setText(key: 'planDate' | 'diagnosis' | 'description', value: string) { setForm(current => ({ ...current, [key]: value || null })); setSaved(''); }
  function openPayment() {
    if (!canPay || editing || busyRef.current) return;
    if (paymentUncertain) { setPaymentOpen(true); return; }
    paymentKey.current = crypto.randomUUID(); setPaymentForm({ amount: '', paymentMethod: '', reference: '', notes: '', signatureName: '', signatureImageData: null }); setPaymentError(''); setPaymentOpen(true);
  }
  function changePayment(patch: Partial<typeof paymentForm>) {
    if (paymentUncertain) return;
    paymentKey.current = crypto.randomUUID(); setPaymentForm(current => ({ ...current, ...patch })); setPaymentError('');
  }
  async function recordPayment() {
    if (!selected || !canPay || busyRef.current) return;
    const amount = Number(paymentForm.amount);
    if (!paymentForm.amount.trim() || !Number.isFinite(amount) || amount <= 0 || amount > (finance?.pending ?? 0) || Math.abs(amount * 100 - Math.round(amount * 100)) > .00001) {
      setPaymentError('Introduce un importe positivo, con hasta dos decimales, que no supere el saldo pendiente.'); return;
    }
    const input: PaymentInput = { idempotencyKey: paymentKey.current, amount, paymentMethod: paymentForm.paymentMethod || null,
      reference: paymentForm.reference || null, notes: paymentForm.notes || null, signatureName: paymentForm.signatureName || null, signatureImageData: paymentForm.signatureImageData };
    const patientId = patient.id, planId = selected.id; busyRef.current = true; setBusy(true); setPaymentError('');
    try {
      const value = await plansPaymentsApi.pay(patientId, planId, input);
      if (currentPatient.current === patientId && selectedRef.current === planId) { replacePlan(value.plan); setReceiptId(value.payment.id); setPaymentUncertain(false); setPaymentOpen(false); setSaved('Pago registrado. El comprobante está disponible.'); }
    } catch (reason) { if (currentPatient.current === patientId && selectedRef.current === planId) {
      const uncertain = !(reason instanceof ApiError) || reason.status >= 500;
      setPaymentUncertain(uncertain);
      setPaymentError(uncertain ? 'No se pudo confirmar la respuesta del pago. Reintenta con estos mismos datos para comprobar su registro sin duplicarlo.' : errorMessage(reason, true));
    } }
    finally { busyRef.current = false; setBusy(false); }
  }
  async function loadHistory() {
    if (!selected) return; const patientId = patient.id, planId = selected.id; setHistoryBusy(true);
    try { const value = await plansPaymentsApi.history(patientId, planId); if (currentPatient.current === patientId && selectedRef.current === planId) setHistory(value); }
    catch (reason) { if (currentPatient.current === patientId && selectedRef.current === planId) setError(errorMessage(reason)); }
    finally { setHistoryBusy(false); }
  }
  function version(value: string) {
    if (!value) { setViewedVersion(null); setForm(formFrom(selected?.metadata ?? null)); return; }
    const record = history.find(item => item.revision === Number(value)); if (record) { setViewedVersion(record.revision); setForm(formFrom(record)); }
  }
  function focusCard(card: 'payments' | 'plan') {
    setActiveCard(card); (card === 'payments' ? paymentCard : planCard).current?.scrollIntoView?.({ block: 'nearest', behavior: 'smooth' });
  }
  async function printReceipt() {
    if (!receipt || !canPrint || !finance) return;
    setPrinting(true); await new Promise<void>(resolve => requestAnimationFrame(() => resolve()));
    try { window.print(); } finally { setPrinting(false); }
  }
  const age = admissionAge(patient.birthDate ?? '');
  const gender = ({ F: 'Femenino', FEMALE: 'Femenino', M: 'Masculino', MALE: 'Masculino', OTHER: 'Otro' } as Record<string, string>)[patient.gender ?? ''] || display(patient.gender);
  const fullName = `${patient.firstName} ${patient.lastName}`.trim() || 'No registrado';
  if (loading) return <section className="plans-payments-panel"><p role="status">Cargando planes y pagos…</p></section>;
  return <article className="plans-payments-panel" aria-labelledby="plans-payments-title">
    <header className="billing-heading"><div><Icon /><div><h1 id="plans-payments-title">Planes y pagos</h1><p>Gestión de planes de tratamiento, control de cuotas y pagos del paciente.</p></div></div></header>
    {error && <div role="alert" className="billing-error">{error}{!editing && <button type="button" className="secondary" onClick={() => setRefresh(value => value + 1)}>Reintentar carga</button>}</div>}
    {saved && <p role="status" className="billing-success">{saved}</p>}
    <section className="billing-summary" aria-label="Resumen del paciente"><span className="billing-avatar" aria-hidden="true">{patient.firstName[0]}{patient.lastName[0]}</span>
      <div className="billing-patient"><strong>{fullName}</strong><p>{documentLabel(patient)} <span>Edad {age === null ? 'No registrado' : `${age} años`}</span><span>Sexo {gender}</span></p><p>{display(patient.phone)} <span>{display(admission?.contactEmail ?? patient.email)}</span></p></div>
      <dl><div><dt>Expediente</dt><dd>{display(admission?.recordIdentifier)}</dd></div><div><dt>Estado</dt><dd>{admission?.status === 'COMPLETE' ? 'Activo' : admission?.status === 'DRAFT' ? 'Borrador' : 'No registrado'}</dd></div><div><dt>Tratamiento actual</dt><dd>{selected?.title ?? 'No registrado'}</dd></div><div><dt>Primera consulta</dt><dd>{date(patient.firstConsultationDate ?? admission?.firstConsultationDate)}</dd></div></dl>
    </section>
    {!plans.length ? <p className="billing-note">No hay planes registrados para este paciente. Crea un plan desde una consulta propia en «Mis citas → Consulta actual»; los planes existentes aparecerán aquí.</p> : <>
      <label className="billing-selector">Plan del paciente<select value={selectedId} disabled={editing || busy || paymentOpen || paymentUncertain} onChange={event => choosePlan(event.target.value)}>{plans.map(plan => <option key={plan.id} value={plan.id}>{plan.title} · {plan.doctorName} · {statuses[plan.status] ?? plan.status}</option>)}</select></label>
      <div className="billing-metrics" aria-label="Resumen financiero">
        {([{ title: 'Total del plan', value: finance ? currency(finance.total) : 'No disponible', icon: 'plan' }, { title: 'Saldo depositado', value: finance ? currency(finance.paid) : 'No disponible', icon: 'paid' },
          { title: 'Saldo pendiente', value: finance ? currency(finance.pending) : 'No disponible', icon: 'balance' }, { title: 'Estado de pago', value: finance ? statuses[finance.paymentStatus] ?? finance.paymentStatus : 'No disponible', icon: 'status' },
          { title: 'Próxima cuota', value: date(finance?.nextDueDate), icon: 'date' }] as const).map(metric => <div className={`billing-metric${metric.title === 'Saldo pendiente' ? ' billing-metric--pending' : ''}`} key={metric.title}><Icon kind={metric.icon} /><div><span>{metric.title}</span><strong>{metric.value}</strong></div></div>)}
        <div className="billing-payment-actions">{canPay && <button type="button" className="primary-action" disabled={busy || editing} onClick={openPayment}><Icon kind="payment" />Registrar pago</button>}
          {canPrint && finance && <button type="button" className="secondary" disabled={!receipt || busy} onClick={() => void printReceipt()}><Icon kind="print" />Imprimir comprobante</button>}</div>
      </div>
      {!finance && <p className="billing-note">{permissions('payments.view') ? 'Este plan aún no tiene una cuenta financiera. La aceptación del plan y su importe se gestionan desde la consulta; no se generarán cobros automáticamente.' : 'No tienes permiso para consultar la información financiera.'}</p>}
      <nav className="billing-tabs" aria-label="Vistas de planes y pagos"><button type="button" aria-pressed={activeCard === 'payments'} onClick={() => focusCard('payments')}><Icon />Pagos de tratamiento</button><button type="button" aria-pressed={activeCard === 'plan'} onClick={() => focusCard('plan')}><Icon />Plan de tratamiento</button></nav>
      <div className="billing-columns">
        <section ref={paymentCard} aria-label="Control de pagos"><Card title={`${selected?.title ?? 'Tratamiento'} – Control de pagos`} className={activeCard === 'payments' ? 'billing-card--active' : ''}>
          <p className="billing-total">Total <strong>{finance ? currency(finance.total) : 'No disponible'}</strong></p>
          {finance && finance.installments.length > 0 ? <div className="billing-table-scroll" tabIndex={0} role="region" aria-label="Calendario de cuotas"><table><thead><tr><th>N.º de cuota</th><th>Monto</th><th>Fecha</th><th>Total monto depositado</th><th>Firma</th></tr></thead><tbody>{finance.installments.map(row => <tr key={row.number} className={row.dueDate === finance.nextDueDate && row.paidAmount < row.amount ? 'billing-next' : undefined}><td>{row.number}</td><td>{currency(row.amount)}</td><td>{date(row.dueDate)}</td><td>{row.paidAmount > 0 ? currency(row.cumulativePaid) : '—'}</td><td>{row.signatureNames.length ? <span className="billing-signature-name">{row.signatureNames.join(', ')}</span> : '—'}</td></tr>)}</tbody></table></div> : <p className="billing-note">No hay un calendario de cuotas registrado.</p>}
          <p className="billing-note">Las cuotas son fechas previstas. Los depósitos y firmas se muestran únicamente a partir de pagos registrados; un pago parcial no significa que la cuota esté cancelada.</p>
          {finance && finance.payments.length > 0 && <><label>Comprobante de pago<select value={receipt?.id ?? ''} onChange={event => setReceiptId(event.target.value)}>{finance.payments.map(payment => <option key={payment.id} value={payment.id}>{date(payment.paidAt)} · {currency(payment.effectiveAmount)} · {payment.reference ?? payment.id.slice(0, 8)}</option>)}</select></label><p className="billing-note">{finance.payments.length} pagos registrados. Las correcciones contables conservan los importes originales y se gestionan desde Cobros.</p></>}
        </Card></section>
        <section ref={planCard} aria-label="Detalle del plan"><Card title="Plan de tratamiento" className={activeCard === 'plan' ? 'billing-card--active' : ''}>
          <div className="billing-form-actions">{writable && <button type="button" className="secondary" disabled={busy || paymentOpen} onClick={() => { if (editing) setConfirmation(true); else { setEditing(true); setSaved(''); } }}>{editing ? 'Guardar cambios' : 'Habilitar edición'}</button>}</div>
          {selected?.metadata && !editing && <div className="billing-history"><button type="button" className="secondary" disabled={historyBusy || busy} onClick={() => void loadHistory()}>{historyBusy ? 'Cargando versiones…' : 'Consultar versiones anteriores'}</button>{history.length > 0 && <label>Versión del plan<select value={viewedVersion ?? ''} onChange={event => version(event.target.value)}><option value="">Versión actual · {selected.metadata.revision}</option>{history.map(item => <option key={item.id} value={item.revision}>Versión {item.revision}</option>)}</select></label>}{viewedVersion !== null && <button type="button" className="secondary" onClick={() => version('')}>Volver a la versión actual</button>}</div>}
          {viewedVersion !== null && <p className="billing-note">Versión {viewedVersion} de solo lectura. Los datos personales y saldos financieros son los actuales.</p>}
          <form onSubmit={event => { event.preventDefault(); if (!disabled) setConfirmation(true); }} noValidate><fieldset className="billing-form-fields" disabled={disabled}>
            <label>Día<input type="date" value={form.planDate ?? ''} onChange={event => setText('planDate', event.target.value)} /></label><label>Paciente<input value={fullName} readOnly /></label>
            <label>Teléfono<input value={display(patient.phone)} readOnly /></label><label>Diagnóstico<input value={form.diagnosis ?? ''} maxLength={1000} onChange={event => setText('diagnosis', event.target.value)} /></label>
            <label>Extracciones<select value={form.extractions === null ? '' : form.extractions ? 'YES' : 'NO'} onChange={event => { const value = event.target.value; setForm(current => ({ ...current, extractions: value === '' ? null : value === 'YES' })); setSaved(''); }}><option value="">No registrado</option><option value="NO">No</option><option value="YES">Sí</option></select></label>
            <label className="billing-wide">Plan de tratamiento<textarea value={form.description ?? ''} maxLength={8000} onChange={event => setText('description', event.target.value)} /></label>
            <div className="billing-wide"><SignatureField label="Firma del Dr." value={{ role: 'PROFESSIONAL', signedName: form.signatureName ?? '', imageData: form.signatureImageData }} disabled={disabled} onChange={value => { setForm(current => ({ ...current, signatureName: value.signedName || null, signatureImageData: value.imageData })); setSaved(''); }} /><p className="billing-note">{selected?.doctorName} · Matrícula {display(selected?.doctorLicense)}. Firma capturada o nombre registrado; no constituye una firma digital certificada.</p></div>
          </fieldset>
          {finance ? <div className="billing-installment-editor" hidden={!editing}><h3>Calendario de cuotas</h3>{form.installments.map((row, index) => <div className="billing-installment-row" key={index}><span>{index + 1}</span><label>Monto de cuota {index + 1}<input type="number" min=".01" step=".01" value={row.amount || ''} disabled={disabled} onChange={event => { const amount = event.target.value === '' ? 0 : event.target.valueAsNumber; setForm(current => ({ ...current, installments: current.installments.map((item, i) => i === index ? { ...item, amount } : item) })); setSaved(''); }} /></label><label>Fecha de cuota {index + 1}<input type="date" value={row.dueDate} disabled={disabled} onChange={event => { const dueDate = event.target.value; setForm(current => ({ ...current, installments: current.installments.map((item, i) => i === index ? { ...item, dueDate } : item) })); setSaved(''); }} /></label>{editing && <button type="button" className="secondary" disabled={busy} aria-label={`Quitar cuota ${index + 1}`} onClick={() => { setForm(current => ({ ...current, installments: current.installments.filter((_, i) => i !== index).map((item, i) => ({ ...item, number: i + 1 })) })); setSaved(''); }}>Quitar</button>}</div>)}
            {editing && <button type="button" className="secondary" disabled={busy || form.installments.length >= 120} onClick={() => { setForm(current => ({ ...current, installments: [...current.installments, { number: current.installments.length + 1, amount: 0, dueDate: '' }] })); setSaved(''); }}>Agregar cuota</button>}
            <p className="billing-note">El calendario no cambia el total acordado ni crea pagos. Cuando se registre, sus importes deben corresponder al importe financiero vigente.</p>
          </div> : <p className="billing-note">El calendario de cuotas requiere acceso financiero y un plan aceptado desde Consulta actual.</p>}</form>
          {!selected?.canEdit && <p className="billing-note">Solo el profesional responsable con permiso para modificar tratamientos puede editar este plan.</p>}
        </Card></section>
      </div>
    </>}
    {confirmation && <Modal title="¿Deseas guardar los cambios del plan y su calendario?" busy={busy} onClose={() => setConfirmation(false)}><p>Se conservará una nueva versión; los pagos registrados no se modificarán.</p><div className="billing-dialog-actions"><button type="button" className="secondary" disabled={busy} autoFocus onClick={() => setConfirmation(false)}>No</button><button type="button" className="primary-action" disabled={busy} onClick={() => void savePlan()}>{busy ? 'Guardando…' : 'Sí'}</button></div></Modal>}
    {paymentOpen && <Modal title="Registrar pago" busy={busy} onClose={() => setPaymentOpen(false)}><p>Saldo pendiente: {finance ? currency(finance.pending) : 'No disponible'}. El pago se registrará en la cuenta existente.</p>{paymentError && <p role="alert" className="billing-error">{paymentError}</p>}
      <form onSubmit={event => { event.preventDefault(); void recordPayment(); }}><label>Importe del pago<input type="number" min=".01" step=".01" max={finance?.pending} value={paymentForm.amount} disabled={busy || paymentUncertain} onChange={event => changePayment({ amount: event.target.value })} required autoFocus /></label><label>Método de pago<select value={paymentForm.paymentMethod} disabled={busy || paymentUncertain} onChange={event => changePayment({ paymentMethod: event.target.value })}><option value="">No registrado</option><option value="CASH">Efectivo</option><option value="TRANSFER">Transferencia</option><option value="CARD">Tarjeta</option><option value="QR">QR</option><option value="OTHER">Otro</option></select></label><label>Referencia<input value={paymentForm.reference} maxLength={200} disabled={busy || paymentUncertain} onChange={event => changePayment({ reference: event.target.value })} /></label><label>Notas del pago<textarea value={paymentForm.notes} maxLength={2000} disabled={busy || paymentUncertain} onChange={event => changePayment({ notes: event.target.value })} /></label>
        <SignatureField label="Firma del pago" value={{ role: 'PATIENT', signedName: paymentForm.signatureName, imageData: paymentForm.signatureImageData }} disabled={busy || paymentUncertain} onChange={value => changePayment({ signatureName: value.signedName, signatureImageData: value.imageData })} /><p className="billing-note">La firma o el nombre se conservan con este pago; no constituyen una firma digital certificada.</p>
        <div className="billing-dialog-actions"><button type="button" className="secondary" disabled={busy} onClick={() => setPaymentOpen(false)}>Cancelar</button><button type="submit" className="primary-action" disabled={busy}>{busy ? 'Registrando…' : paymentUncertain ? 'Reintentar confirmación' : 'Confirmar pago'}</button></div></form>
    </Modal>}
    {receipt && selected && <section className="billing-receipt" data-printing={printing} aria-label="Comprobante del pago registrado"><h1>Comprobante de pago</h1><p>Paciente: {fullName}</p><p>Expediente: {display(admission?.recordIdentifier)}</p><p>Tratamiento: {selected.title}</p><p>N.º de pago: {receipt.id}</p><p>Fecha registrada: {date(receipt.paidAt)}</p><p>Importe original: {currency(receipt.amount)}</p><p>Importe vigente: {currency(receipt.effectiveAmount)}</p><p>Método: {display(receipt.paymentMethod)} · Referencia: {display(receipt.reference)}</p>{receipt.signatureImageData ? <img src={receipt.signatureImageData} alt="Firma registrada con el pago" /> : <p>Firma: {display(receipt.signatureName)}</p>}<p>Este comprobante corresponde a un pago registrado, no a una cuota prevista ni a una factura fiscal.</p></section>}
  </article>;
}
