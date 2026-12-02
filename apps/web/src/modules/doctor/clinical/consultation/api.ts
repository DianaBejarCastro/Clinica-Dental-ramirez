import { api } from '../../../../services/api';
import type { Soap } from '../types';

export type ConsultationType = 'INITIAL' | 'CONTROL' | 'URGENCY' | 'PROCEDURE';
export interface ConsultationTreatment { encounterId: string; episodeId: string; title: string; status: string; description?: string | null }
export interface PatientConsultationSession {
  id: string; patientId: string; doctorId: string; doctorName: string; centerId: string; centerName: string;
  specialtyId: string | null; specialtyName: string | null; consultationType: ConsultationType;
  reason: string; clinicalAt: string; startedAt: string; endedAt: string | null; status: 'OPEN' | 'COMPLETED';
  revision: number; activeEncounterId: string | null; treatments: ConsultationTreatment[]; activeSoap: Soap | null;
}
export interface PatientConsultationOptions {
  doctor: { id: string; name: string }; centers: { id: string; name: string }[];
  specialties: { id: string; name: string }[]; episodes: { id: string; title: string; description?: string | null }[];
  activeSession: PatientConsultationSession | null;
}
export interface TreatmentSelection { episodeId?: string | null; title?: string | null; description?: string | null }
export interface StartConsultationInput {
  centerId: string; specialtyId: string | null; consultationType: ConsultationType; reason: string;
  clinicalDate: string; clinicalTime: string; treatments: TreatmentSelection[]; activeTreatmentIndex: number; idempotencyKey: string;
}
export interface ConsultationSoapInput { encounterId: string; expectedRevision: number; revision: number; subjective: string; objective: string; assessment: string; plan: string; sign: boolean }
const path = (patientId: string) => `/api/doctor/me/patients/${encodeURIComponent(patientId)}/consultations`;
export const patientConsultationApi = {
  options: (patientId: string, signal?: AbortSignal) => api<PatientConsultationOptions>(`${path(patientId)}/options`, 'GET', undefined, 'json', signal),
  active: (patientId: string, signal?: AbortSignal) => api<PatientConsultationSession | null>(`${path(patientId)}/active`, 'GET', undefined, 'json', signal),
  get: (patientId: string, id: string) => api<PatientConsultationSession>(`${path(patientId)}/${encodeURIComponent(id)}`),
  start: (patientId: string, input: StartConsultationInput) => api<PatientConsultationSession>(path(patientId), 'POST', input),
  add: (patientId: string, id: string, input: TreatmentSelection & { expectedRevision: number }) => api<PatientConsultationSession>(`${path(patientId)}/${encodeURIComponent(id)}/treatments`, 'POST', input),
  select: (patientId: string, id: string, encounterId: string, expectedRevision: number) => api<PatientConsultationSession>(`${path(patientId)}/${encodeURIComponent(id)}/active-treatment`, 'PUT', { encounterId, expectedRevision }),
  complete: (patientId: string, id: string, expectedRevision: number) => api<PatientConsultationSession>(`${path(patientId)}/${encodeURIComponent(id)}/complete`, 'POST', { expectedRevision }),
  soap: (patientId: string, id: string, input: ConsultationSoapInput) => api<PatientConsultationSession>(`${path(patientId)}/${encodeURIComponent(id)}/soap`, 'PUT', input),
};
