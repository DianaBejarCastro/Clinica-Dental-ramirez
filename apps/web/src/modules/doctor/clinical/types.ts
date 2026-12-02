export interface Anamnesis { chiefComplaint:string; painSince:string; isPainConstant:boolean|null; coldSensitivity:boolean|null; heatSensitivity:boolean|null; painWhenChewing:boolean|null; wakesFromPain:boolean|null; painMedicationTaken:string|null; painIntensity:number|null; initialObservations:string|null }
export interface Allergy { name:string; reaction:string|null; severity:string|null; isCurrentlyActive:boolean }
export interface Condition { conditionName:string; details:string|null; isCurrentlyActive:boolean }
export interface Medication { medicationName:string; dose:string|null; frequency:string|null; reason:string|null; isCurrentlyActive:boolean }
export interface Review { id:string; stateReviewId:string|null; reviewedAt:string; noKnownAllergies:boolean; notes:string|null; allergies:Allergy[]; conditions:Condition[]; medications:Medication[] }
export interface ReviewInput { noChanges:boolean; expectedReviewId:string|null; noKnownAllergies:boolean; notes:string|null; allergies:Allergy[]; conditions:Condition[]; medications:Medication[] }
export interface Episode { id:string; title:string; status:string; startedAt:string; anamnesis:Anamnesis|null; anamnesisRecordedAt:string|null }
export interface Soap { id:string; subjective:string; objective:string; assessment:string; plan:string; status:string; revision:number; signedAt:string|null; signedByUserId:string|null }
export interface Plan { id:string; title:string; status:string; total:number; items:{id:string; procedureName:string; description:string|null; toothNumber:number|null; toothSurface:string|null; unitPrice:number; quantity:number; status:string; displayOrder:number}[]; finance:{id:string; agreedTotal:number; paidTotal:number; pendingBalance:number; paymentStatus:string; payments:{id:string;amount:number;paidAt:string;paymentMethod:string|null;reference:string|null}[]}|null }
export interface Admission {
  id:string; patientProfileId:string; cityOrOrigin:string|null; officeAddress:string|null; officePhone:string|null;
  maritalStatus:string|null; occupation:string|null; birthPlace:string|null; familyHistory:string|null;
  pregnancyStatus:boolean|null; previousSurgery:boolean|null; currentMedicalTreatment:boolean|null;
  currentMedication:boolean|null; unusualAnesthesiaReaction:boolean|null; postInjuryBleeding:boolean|null;
  drugAllergy:boolean|null; frequentFainting:boolean|null; surgicalRisk:boolean|null;
  medicalAlerts:string|null; referredBy:string|null; consultationReason:string|null;
  status:'DRAFT'|'COMPLETE'; draft:boolean; updatedAt:string; completedAt:string|null; updatedByUserId:string;
  landline?:string|null; recordIdentifier?:string|null; assignedDentistId?:string|null;
  admissionDate?:string|null; historicalFirstConsultationDate?:string|null; firstConsultationDate?:string|null;
  firstConsultationDateDerived?:boolean; referralKind?:'SELF'|'PROFESSIONAL'|null; referredByDoctorId?:string|null;
  contactEmail?:string|null;
}
export interface AdmissionSaveInput {
  firstName:string; lastName:string; birthDate:string|null; gender:string|null; address:string|null;
  phone:string|null; email:string|null; emergencyContactName:string; emergencyContactPhone:string;
  bloodType:string; notes:string|null; cityOrOrigin:string|null; officeAddress?:string|null; officePhone?:string|null;
  maritalStatus:string|null; occupation:string|null; birthPlace:string|null; familyHistory:string|null;
  pregnancyStatus:boolean|null; previousSurgery:boolean|null; currentMedicalTreatment:boolean|null;
  currentMedication:boolean|null; unusualAnesthesiaReaction:boolean|null; postInjuryBleeding:boolean|null;
  drugAllergy:boolean|null; frequentFainting:boolean|null; surgicalRisk:boolean|null;
  medicalAlerts:string|null; referredBy:string|null; consultationReason:string|null;
  status:'DRAFT'|'COMPLETE'; draft:boolean;
  documentType?:string|null; documentNumber?:string|null; documentCountryCode?:string|null; landline?:string|null;
  recordIdentifier?:string|null; assignedDentistId?:string|null; admissionDate?:string|null;
  historicalFirstConsultationDate?:string|null; referralKind?:'SELF'|'PROFESSIONAL'|null; referredByDoctorId?:string|null;
  medicalReview?:ReviewInput|null; expectedAdmissionUpdatedAt?:string|null;
  updateIdentityDocument?:boolean;
}
export interface Context {
  patient:{id:string; userId?:string; firstName:string; lastName:string; age:number|null; birthDate?:string|null;
  address?:string|null; emergencyContactName?:string|null; emergencyContactPhone?:string|null;
  gender?:string|null; documentType?:string|null; documentNumber?:string|null; documentCountryCode?:string|null;
  phone:string|null; email:string|null; bloodType?:string|null; firstConsultationDate?:string|null};
  appointment:{id:string;date:string;startTime:string;endTime:string;reason:string|null;center:string;status:string};
  encounter:{id:string;treatmentEpisodeId:string;status:string;startedAt:string;soap:Soap}|null;
  episodes:Episode[]; latestReview:Review|null; plan:Plan|null; admission?:Admission|null;
}
export interface History { medicalReviews:Review[]; episodes:Episode[]; events:{id:string;type:string;at:string;title:string;content:string|null}[] }
