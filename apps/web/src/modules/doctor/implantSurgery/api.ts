import { api } from '../../../services/api';
import type { ImplantSurgeryContext, ImplantSurgeryInput, ImplantSurgeryRecord } from './types';

const path = (patientId: string) => `/api/doctor/me/patients/${encodeURIComponent(patientId)}/implant-surgery`;
export const implantSurgeryApi = {
  get: (patientId: string, signal?: AbortSignal) => api<ImplantSurgeryContext>(path(patientId), 'GET', undefined, 'json', signal),
  save: (patientId: string, input: ImplantSurgeryInput) => api<ImplantSurgeryRecord>(path(patientId), 'PUT', input),
  history: (patientId: string) => api<ImplantSurgeryRecord[]>(`${path(patientId)}/history`),
};
