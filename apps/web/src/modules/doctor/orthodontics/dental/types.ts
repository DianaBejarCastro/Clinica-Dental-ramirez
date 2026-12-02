export type Arch = 'UPPER' | 'LOWER';
export type Crowding = 'NONE' | 'MILD_CROWDING' | 'MODERATE_CROWDING' | 'SEVERE_CROWDING' | 'SPACING';
export type BoltonDiagnosis = 'NORMAL' | 'UPPER_EXCESS' | 'LOWER_EXCESS';
export type ReferralCode = 'PERIODONTICS' | 'ENDODONTICS' | 'OPERATIVE' | 'PROSTHODONTICS' | 'ENT' | 'SPEECH_THERAPY' | 'SURGERY' | 'OTHER';
export interface DentalFields {
  toothWidths: { fdiCode: number; widthMm: number }[];
  arches: { arch: Arch; availableSpaceMm: number | null; diagnosis: Crowding | null; requiredSpaceMm?: number | null; discrepancyMm?: number | null }[];
  boltonAnteriorDiagnosis: BoltonDiagnosis | null; boltonTotalDiagnosis: BoltonDiagnosis | null;
  upperArchShape: 'OVOID' | 'SQUARE' | 'TRIANGULAR' | null; lowerArchShape: 'OVOID' | 'SQUARE' | 'TRIANGULAR' | null;
  archHeight: 'CONTRACTED' | 'NORMAL' | null; archWidth: 'ANCHOR_FLAT' | 'NORMAL' | null;
  overbiteMm: number | null; overjetMm: number | null;
  dentalAlignment: 'ADEQUATE' | 'MILD_CROWDING' | 'MODERATE_CROWDING' | 'SEVERE_CROWDING' | null;
  angleClass: 'CLASS_I' | 'CLASS_II' | 'CLASS_III' | null; angleDivision: 'DIV_1' | 'DIV_2' | null;
  speeCurve: 'FLAT' | 'MODERATE' | 'ACCENTUATED' | null;
  posteriorCrossbite: boolean | null; crossbiteType: 'UNILATERAL' | 'BILATERAL' | null; crossbiteLeft: boolean | null; crossbiteRight: boolean | null;
  intermolarDistanceMm: number | null; intercanineDistanceMm: number | null;
  radiographicFindings: string | null;
  radiographs: { kind: 'PANORAMIC' | 'PERIAPICAL'; radiographId: string }[];
  referrals: { code: ReferralCode; details: string | null }[];
}
export interface DentalInput extends DentalFields { expectedRevision: number | null }
export interface DentalRecord extends DentalFields {
  id: string; revision: number; updatedAt: string; updatedByUserId: string;
  boltonAnteriorPercent: number | null; boltonTotalPercent: number | null;
}
export const upperTeeth = [16, 15, 14, 13, 12, 11, 21, 22, 23, 24, 25, 26];
export const lowerTeeth = [46, 45, 44, 43, 42, 41, 31, 32, 33, 34, 35, 36];
export function archSum(widths: DentalFields['toothWidths'], arch: Arch, anterior = false): number | null {
  const teeth = (arch === 'UPPER' ? upperTeeth : lowerTeeth).filter(code => !anterior || code % 10 <= 3);
  const values = teeth.map(code => widths.find(value => value.fdiCode === code)?.widthMm);
  return values.some(value => value === undefined || !Number.isFinite(value) || value <= 0) ? null : values.reduce<number>((sum, value) => sum + value!, 0);
}
export function boltonRatio(widths: DentalFields['toothWidths'], anterior: boolean): number | null {
  const upper = archSum(widths, 'UPPER', anterior), lower = archSum(widths, 'LOWER', anterior);
  return upper === null || lower === null ? null : lower / upper * 100;
}
export const referralOptions: { code: ReferralCode; label: string }[] = [
  { code: 'PERIODONTICS', label: 'Periodoncia' }, { code: 'ENDODONTICS', label: 'Endodoncia' },
  { code: 'OPERATIVE', label: 'Operatoria' }, { code: 'PROSTHODONTICS', label: 'Prótesis' },
  { code: 'ENT', label: 'Otorrinolaringología' }, { code: 'SPEECH_THERAPY', label: 'Foniatría / Terapia de lenguaje' },
  { code: 'SURGERY', label: 'Cirugía' }, { code: 'OTHER', label: 'Otras' },
];
