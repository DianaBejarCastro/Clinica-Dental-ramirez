import { api } from '../../../../services/api';
import type { DentalInput, DentalRecord } from './types';
const root = (patientId: string) => `/api/doctor/me/patients/${encodeURIComponent(patientId)}/orthodontics/dental-analysis`;
export const dentalAnalysisApi = {
  get: (patientId: string, signal?: AbortSignal) => api<{ record: DentalRecord | null }>(root(patientId), 'GET', undefined, 'json', signal),
  save: (patientId: string, input: DentalInput) => api<DentalRecord>(root(patientId), 'PUT', input),
  history: (patientId: string) => api<DentalRecord[]>(`${root(patientId)}/history`),
};
