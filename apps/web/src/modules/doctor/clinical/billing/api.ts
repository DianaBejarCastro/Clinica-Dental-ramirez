import { api } from '../../../../services/api';
import type { BillingContext, BillingPlan, PaymentInput, PaymentResult, PlanMetadata, PlanMetadataInput } from './types';

const root = (patientId: string) => `/api/doctor/me/patients/${encodeURIComponent(patientId)}/plans-payments`;
export const plansPaymentsApi = {
  get: (patientId: string, signal?: AbortSignal) => api<BillingContext>(root(patientId), 'GET', undefined, 'json', signal),
  save: (patientId: string, planId: string, input: PlanMetadataInput) => api<BillingPlan>(`${root(patientId)}/${encodeURIComponent(planId)}`, 'PUT', input),
  pay: (patientId: string, planId: string, input: PaymentInput) => api<PaymentResult>(`${root(patientId)}/${encodeURIComponent(planId)}/payments`, 'POST', input),
  history: (patientId: string, planId: string) => api<PlanMetadata[]>(`${root(patientId)}/${encodeURIComponent(planId)}/history`),
};
