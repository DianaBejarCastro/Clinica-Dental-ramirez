export type SurgicalRole = 'LEAD_SURGEON' | 'SECOND_SURGEON' | 'ASSISTANT' | 'CIRCULATING' | 'APPROVER';
export type SignatureRole = 'PATIENT' | 'PROFESSIONAL' | 'APPROVER';
export interface SurgicalTeamMember { role: SurgicalRole; doctorId: string | null; name: string }
export interface SurgicalSignature { role: SignatureRole; signedName: string; imageData: string | null }
export interface SurgicalFollowUp { date: string; procedure: string; responsibleDoctorId: string | null; responsibleName: string }
export interface ImplantSurgeryInput {
  expectedRevision: number | null;
  consultationReason: string | null; surgicalPlan: string | null; prostheticPlan: string | null;
  surgeryType: string | null; surgeryDescription: string | null;
  authorizationDate: string | null; surgeryDate: string | null; consentDate: string | null;
  consentAccepted: boolean | null; recordsUseAccepted: boolean | null; additionalProceduresAccepted: boolean | null;
  team: SurgicalTeamMember[]; signatures: SurgicalSignature[]; followUps: SurgicalFollowUp[];
}
export interface ImplantSurgeryRecord extends Omit<ImplantSurgeryInput, 'expectedRevision'> {
  id: string; revision: number; updatedAt: string; updatedByUserId: string;
  consentTextVersion?: string;
}
export interface ImplantSurgeryContext { record: ImplantSurgeryRecord | null; doctors: { id: string; name: string }[] }
