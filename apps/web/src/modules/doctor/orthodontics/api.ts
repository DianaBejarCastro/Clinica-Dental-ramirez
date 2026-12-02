import { api } from '../../../services/api';
import type { OrthodonticContext, OrthodonticInput, OrthodonticRecord } from './types';

const path = (patientId: string) => `/api/doctor/me/patients/${encodeURIComponent(patientId)}/orthodontics`;
export const orthodonticsApi = {
  get: (patientId: string, signal?: AbortSignal) => api<OrthodonticContext>(path(patientId), 'GET', undefined, 'json', signal),
  save: (patientId: string, input: OrthodonticInput) => api<OrthodonticContext>(path(patientId), 'PUT', input),
  history: (patientId: string) => api<OrthodonticRecord[]>(`${path(patientId)}/history`),
};
