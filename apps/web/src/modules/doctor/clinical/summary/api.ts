import { api } from '../../../../services/api';
import type { RadiographPage } from '../radiographs/RadiographsPanel';

export interface SummaryConsultation {
  id: string; appointmentId: string; clinicalDate: string; title: string; reason: string | null;
  doctorName: string; odontogramCount: number; radiographCount: number; noteCount: number;
  procedureCount: number | null;
}
export interface SummaryTreatment {
  id: string; title: string; status: string; completedItems: number; totalItems: number; progressPercent: number | null;
}
export interface PatientSummary {
  consultationCount: number; activeTreatmentCount: number | null; canViewTreatments: boolean;
  consultations: SummaryConsultation[]; treatments: SummaryTreatment[];
}
const radiographs = (patientId: string) => `/api/doctor/patients/${encodeURIComponent(patientId)}/radiographs`;
export const patientSummaryApi = {
  get: (patientId: string, signal: AbortSignal) => api<PatientSummary>(`/api/doctor/me/patients/${encodeURIComponent(patientId)}/summary`, 'GET', undefined, 'json', signal),
  radiographs: (patientId: string, signal: AbortSignal) => api<RadiographPage>(`${radiographs(patientId)}?page=1&pageSize=2`, 'GET', undefined, 'json', signal),
  file: (patientId: string, studyId: string, fileId: string, signal: AbortSignal) => api<Blob>(`${radiographs(patientId)}/${encodeURIComponent(studyId)}/files/${encodeURIComponent(fileId)}/content?download=false`, 'GET', undefined, 'blob', signal),
};
