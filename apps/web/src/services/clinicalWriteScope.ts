export interface ClinicalWriteScope {
  patientId: string;
  consultationId: string;
  encounterId: string;
  revision: number;
}
let current: Readonly<ClinicalWriteScope> | null = null;
export function setClinicalWriteScope(scope: ClinicalWriteScope | null) {
  current = scope ? Object.freeze({ ...scope }) : null;
}
export function clinicalRequestHeaders(path: string): Record<string, string> {
  const scope = current;
  if (!scope || !path.startsWith('/api/doctor/')) return {};
  return {
    'X-Consultation-Id': scope.consultationId,
    'X-Active-Encounter-Id': scope.encounterId,
    'X-Consultation-Revision': String(scope.revision),
  };
}
interface ClinicalDraft { key: string; isDirty: () => boolean; save: () => Promise<void> }
const drafts = new Map<string, ClinicalDraft>();
export function registerClinicalDraft(draft: ClinicalDraft): () => void {
  drafts.set(draft.key, draft);
  return () => { if (drafts.get(draft.key) === draft) drafts.delete(draft.key); };
}
let flushing: Promise<void> | null = null;
export function flushClinicalDrafts(): Promise<void> {
  if (flushing) return flushing;
  flushing = (async () => {
    for (const draft of [...drafts.values()]) if (draft.isDirty()) await draft.save();
  })().finally(() => { flushing = null; });
  return flushing;
}
