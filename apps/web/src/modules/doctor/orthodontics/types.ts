import type { Admission, Review, ReviewInput } from '../clinical/types';

export type RelativeRole = 'FATHER' | 'MOTHER';
export interface OrthodonticRelative { role: RelativeRole; name: string | null; heightM: number | null }
export interface OrthodonticMedicalAnswer { code: string; answer: boolean | null }
export interface OrthodonticFields {
  startDate: string | null; endDate: string | null; orthodonticReason: string | null;
  heightM: number | null; weightKg: number | null; relatives: OrthodonticRelative[];
  familyOrthodonticTreatment: boolean | null; facialResemblance: 'FATHER' | 'MOTHER' | 'OTHER' | null;
  brothersCount: number | null; sistersCount: number | null; medicalHistory: OrthodonticMedicalAnswer[];
  medicalTreatmentDetails: string | null; menarcheAge: number | null; voiceChanged: boolean | null; voiceChangeDetails: string | null;
  cephalicProportion: 'MESOCEPHALIC' | 'BRACHYCEPHALIC' | 'DOLICHOCEPHALIC' | null;
  upperThirdPercent: number | null; middleThirdPercent: number | null; lowerThirdPercent: number | null;
  facialSymmetry: 'SYMMETRIC' | 'ASYMMETRIC' | null;
  facialConvexity: 'ORTHOGNATHIC' | 'CONCAVE' | 'CONVEX' | null;
  facialDivergence: 'STRAIGHT' | 'ANTERIOR' | 'POSTERIOR' | null;
  lipPosture: 'COMPETENT' | 'INCOMPETENT' | 'NORMAL' | 'LOWER_PROTRUSIVE' | 'LOWER_EVERTED' | 'UPPER_EVERTED' | 'SHORT_UPPER' | 'TONGUE_INTERPOSITION' | 'BIPROTRUSIVE' | null;
  perioralMuscleTone: 'NORMAL' | 'HYPOTONIC' | 'HYPERTONIC' | null;
  noseType: 'PROMINENT' | 'SMALL' | 'LARGE' | 'POST_SURGERY' | null;
  mouthOpeningMm: number | null; mandibularDeviation: 'NONE' | 'RIGHT' | 'LEFT' | null;
  mandibularDeviationMm: number | null; asymmetryCorrespondence: boolean | null;
  upperDentalMidline: 'COINCIDES' | 'RIGHT' | 'LEFT' | null; lowerDentalMidline: 'COINCIDES' | 'RIGHT' | 'LEFT' | null;
  rcOcDiscrepancy: boolean | null; rcOcMagnitudeMm: number | null;
}
export interface OrthodonticInput extends OrthodonticFields {
  expectedRevision: number | null; expectedAdmissionUpdatedAt: string | null;
  currentMedicalTreatment: boolean | null; medicalReview: ReviewInput | null;
}
export interface OrthodonticRecord extends OrthodonticFields {
  id: string; revision: number; updatedAt: string; updatedByUserId: string;
}
export interface OrthodonticContext { record: OrthodonticRecord | null; admission: Admission | null; latestReview: Review | null }

export const medicalConditions = [
  ['DIPHTHERIA', 'Difteria'], ['TUBERCULOSIS', 'Tuberculosis'], ['TETANUS', 'Tétanos'], ['MEASLES', 'Sarampión'],
  ['CHICKENPOX', 'Varicela'], ['HEPATITIS', 'Hepatitis'], ['SCARLET_FEVER', 'Escarlatina'], ['DIABETES', 'Diabetes'],
  ['RHEUMATIC_FEVER', 'Fiebre reumática'], ['MUMPS', 'Parotiditis (paperas)'], ['ALLERGIES', 'Alergias'],
] as const;
