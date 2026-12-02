export interface PlanInstallment { number: number; amount: number; dueDate: string }
export interface PlanMetadata {
  id: string; revision: number; planDate: string | null; diagnosis: string | null; extractions: boolean | null;
  description: string | null; signatureName: string | null; signatureImageData: string | null;
  installments: PlanInstallment[];
}
export interface PlanMetadataInput extends Omit<PlanMetadata, 'id' | 'revision'> { expectedRevision: number | null }
export interface SavedPayment {
  id: string; amount: number; effectiveAmount: number; paidAt: string; paymentMethod: string | null;
  reference: string | null; signatureName: string | null; signatureImageData: string | null;
}
export interface InstallmentBalance extends PlanInstallment {
  paidAmount: number; cumulativePaid: number; paymentIds: string[]; signatureNames: string[];
}
export interface BillingPlan {
  id: string; title: string; status: string; episodeId: string; episodeTitle: string;
  doctorId: string; doctorName: string; doctorLicense: string | null; canEdit: boolean; canPay: boolean;
  metadata: PlanMetadata | null;
  finance: null | { accountId: string; total: number; paid: number; pending: number; paymentStatus: string;
    nextDueDate: string | null; installments: InstallmentBalance[]; payments: SavedPayment[] };
}
export interface BillingContext { plans: BillingPlan[] }
export interface PaymentInput {
  idempotencyKey: string; amount: number; paymentMethod: string | null; reference: string | null; notes: string | null;
  signatureName: string | null; signatureImageData: string | null;
}
export interface PaymentResult { plan: BillingPlan; payment: SavedPayment }
