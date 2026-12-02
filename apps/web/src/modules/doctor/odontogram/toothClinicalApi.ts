import { api } from '../../../services/api';
import type { Dentition, Detail, Finding, FindingMetadata } from './api';

export interface ToothClinicalContext { toothId: number; fdiCode: number; detail: Detail | null; canRecord: boolean; readOnlyReason: string | null }
export interface ToothClinicalInput {
  expectedExamId: string | null; expectedRevision: number | null; dentitionMode: Dentition;
  findings: ({ findingTypeId: number; surfaceIds: number[]; observation: string | null } & FindingMetadata)[];
}
export interface ToothHistoryEntry {
  id: string; recordedAt: string; clinicalDate: string; doctorName: string; doctorId: string;
  action: 'CHANGED' | 'REMOVED' | 'NO_CHANGE' | 'LEGACY_EXAM'; source: 'RECORDED' | 'LEGACY_EXAM';
  examId: string; examStatus: string; findings: Finding[]; beforeFindings: Finding[];
}
export interface ToothHistoryPage { items: ToothHistoryEntry[]; total: number; page: number; pageSize: number }
const root = (patient: string, tooth: number) => `/api/doctor/patients/${encodeURIComponent(patient)}/odontogram-teeth/${tooth}`;
export const toothClinicalApi = {
  saveBatch: (patient: string, input: Omit<ToothClinicalInput,'findings'> & { teeth: { toothId:number; findings:ToothClinicalInput['findings'] }[] }) => api<Detail>(`/api/doctor/patients/${encodeURIComponent(patient)}/odontogram-teeth`, 'PUT', input),
  get: (patient: string, tooth: number, signal?: AbortSignal) => api<ToothClinicalContext>(root(patient, tooth), 'GET', undefined, 'json', signal),
  save: (patient: string, tooth: number, input: ToothClinicalInput) => api<Detail>(root(patient, tooth), 'PUT', input),
  history: (patient: string, tooth: number, from: string, to: string, page: number, signal?: AbortSignal) => {
    const query = new URLSearchParams({ page: String(page), pageSize: '20' });
    if (from) query.set('from', from); if (to) query.set('to', to);
    return api<ToothHistoryPage>(`${root(patient, tooth)}/history?${query}`, 'GET', undefined, 'json', signal);
  },
};
