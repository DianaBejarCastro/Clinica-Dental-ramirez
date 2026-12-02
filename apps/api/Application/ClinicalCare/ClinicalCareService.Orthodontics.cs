using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed partial class ClinicalCareService
{
    private IQueryable<OrthodonticVersion> OrthodonticVersions(Guid patientId) => db.Set<OrthodonticVersion>()
        .Where(v => db.Set<OrthodonticPlan>().Any(p => p.Id == v.OrthodonticPlanId && p.PatientProfileId == patientId))
        .Include(v => v.Relatives).Include(v => v.MedicalHistory).AsSplitQuery();

    private static OrthodonticRecord OrthodonticDto(OrthodonticVersion version) => new(
        version.Id, version.Revision, version.UpdatedAt, version.UpdatedByUserId,
        version.StartDate,
        version.EndDate,
        version.OrthodonticReason,
        version.HeightM,
        version.WeightKg,
        version.FamilyOrthodonticTreatment,
        version.FacialResemblance,
        version.BrothersCount,
        version.SistersCount,
        version.MedicalTreatmentDetails,
        version.MenarcheAge,
        version.VoiceChanged,
        version.VoiceChangeDetails,
        version.CephalicProportion,
        version.UpperThirdPercent,
        version.MiddleThirdPercent,
        version.LowerThirdPercent,
        version.FacialSymmetry,
        version.FacialConvexity,
        version.FacialDivergence,
        version.LipPosture,
        version.PerioralMuscleTone,
        version.NoseType,
        version.MouthOpeningMm,
        version.MandibularDeviation,
        version.MandibularDeviationMm,
        version.AsymmetryCorrespondence,
        version.UpperDentalMidline,
        version.LowerDentalMidline,
        version.RcOcDiscrepancy,
        version.RcOcMagnitudeMm,
        version.Relatives.OrderBy(x => x.Role).Select(x => new OrthodonticRelativeInput(x.Role, x.Name, x.HeightM)).ToArray(),
        version.MedicalHistory.OrderBy(x => x.Code).Select(x => new OrthodonticMedicalAnswerInput(x.Code, x.Answer)).ToArray());

    public async Task<OrthodonticContext> GetOrthodontics(Guid patientId)
    {
        if (!await Can("clinical_history.view")) throw new ApiException(403, "No tienes permiso para consultar esta ficha.");
        await new ChartingAccess(db, support).SharedPatient(patientId);
        return await OrthodonticContextData(patientId);
    }

    private async Task<OrthodonticContext> OrthodonticContextData(Guid patientId)
    {
        var latest = await (await ConsultationVersions(patientId, OrthodonticVersions(patientId))).AsNoTracking().OrderByDescending(x => x.Revision).FirstOrDefaultAsync();
        var admission = await db.PatientAdmissions.AsNoTracking().SingleOrDefaultAsync(x => x.PatientProfileId == patientId);
        var medical = await Latest(patientId);
        return new(latest is null ? null : OrthodonticDto(latest), await AdmissionDto(admission, patientId),
            medical is null ? null : await ReviewDto(medical));
    }

    public async Task<OrthodonticRecord[]> GetOrthodonticHistory(Guid patientId)
    {
        if (!await Can("clinical_history.view")) throw new ApiException(403, "No tienes permiso para consultar esta ficha.");
        await new ChartingAccess(db, support).SharedPatient(patientId);
        return (await (await ConsultationVersions(patientId, OrthodonticVersions(patientId))).AsNoTracking().OrderByDescending(x => x.Revision).ToArrayAsync()).Select(OrthodonticDto).ToArray();
    }

    private static void OrthodonticChoice(string? value, string field, params string[] allowed)
    {
        if (value is not null && !allowed.Contains(value))
            throw new ApiException(400, $"Valor inválido en {field}.");
    }
    private static void OrthodonticMeasure(decimal? value, decimal min, decimal max, string field)
    {
        if (value.HasValue && (value < min || value > max || decimal.Round(value.Value, 2) != value))
            throw new ApiException(400, $"{field}: registra un valor entre {min} y {max}, con hasta dos decimales.");
    }

    public async Task<OrthodonticContext> SaveOrthodontics(Guid patientId, OrthodonticSaveInput input)
    {
        if (!await Can("clinical_history.update")) throw new ApiException(403, "No tienes permiso para modificar esta ficha.");
        if (input.Relatives is null || input.MedicalHistory is null || input.Relatives.Any(x => x is null) || input.MedicalHistory.Any(x => x is null))
            throw new ApiException(400, "Registra listas válidas para familiares y antecedentes médicos.");
        if (input.ExpectedRevision < 1 || input.Relatives.Length > 2 || input.MedicalHistory.Length > 11
            || input.Relatives.Select(x => x.Role).Distinct().Count() != input.Relatives.Length
            || input.MedicalHistory.Select(x => x.Code).Distinct().Count() != input.MedicalHistory.Length)
            throw new ApiException(400, "La revisión o los familiares y antecedentes médicos no son válidos.");
        if (input.StartDate.HasValue && input.EndDate < input.StartDate)
            throw new ApiException(400, "La fecha de terminación no puede ser anterior a la fecha de inicio.");
        OrthodonticChoice(input.FacialResemblance, "FacialResemblance", "FATHER", "MOTHER", "OTHER");
        OrthodonticChoice(input.CephalicProportion, "CephalicProportion", "MESOCEPHALIC", "BRACHYCEPHALIC", "DOLICHOCEPHALIC");
        OrthodonticChoice(input.FacialSymmetry, "FacialSymmetry", "SYMMETRIC", "ASYMMETRIC");
        OrthodonticChoice(input.FacialConvexity, "FacialConvexity", "ORTHOGNATHIC", "CONCAVE", "CONVEX");
        OrthodonticChoice(input.FacialDivergence, "FacialDivergence", "STRAIGHT", "ANTERIOR", "POSTERIOR");
        OrthodonticChoice(input.LipPosture, "LipPosture", "COMPETENT", "INCOMPETENT", "NORMAL", "LOWER_PROTRUSIVE", "LOWER_EVERTED", "UPPER_EVERTED", "SHORT_UPPER", "TONGUE_INTERPOSITION", "BIPROTRUSIVE");
        OrthodonticChoice(input.PerioralMuscleTone, "PerioralMuscleTone", "NORMAL", "HYPOTONIC", "HYPERTONIC");
        OrthodonticChoice(input.NoseType, "NoseType", "PROMINENT", "SMALL", "LARGE", "POST_SURGERY");
        OrthodonticChoice(input.MandibularDeviation, "MandibularDeviation", "NONE", "RIGHT", "LEFT");
        OrthodonticChoice(input.UpperDentalMidline, "UpperDentalMidline", "COINCIDES", "RIGHT", "LEFT");
        OrthodonticChoice(input.LowerDentalMidline, "LowerDentalMidline", "COINCIDES", "RIGHT", "LEFT");
        OrthodonticMeasure(input.HeightM, 0.3m, 2.5m, "HeightM");
        OrthodonticMeasure(input.WeightKg, 1m, 400m, "WeightKg");
        OrthodonticMeasure(input.BrothersCount, 0m, 50m, "BrothersCount");
        OrthodonticMeasure(input.SistersCount, 0m, 50m, "SistersCount");
        OrthodonticMeasure(input.MenarcheAge, 1m, 30m, "MenarcheAge");
        OrthodonticMeasure(input.UpperThirdPercent, 0m, 100m, "UpperThirdPercent");
        OrthodonticMeasure(input.MiddleThirdPercent, 0m, 100m, "MiddleThirdPercent");
        OrthodonticMeasure(input.LowerThirdPercent, 0m, 100m, "LowerThirdPercent");
        OrthodonticMeasure(input.MouthOpeningMm, 0m, 100m, "MouthOpeningMm");
        OrthodonticMeasure(input.MandibularDeviationMm, 0m, 30m, "MandibularDeviationMm");
        OrthodonticMeasure(input.RcOcMagnitudeMm, 0m, 30m, "RcOcMagnitudeMm");
        foreach (var relative in input.Relatives)
        {
            OrthodonticChoice(relative.Role, "parentesco", "FATHER", "MOTHER");
            OrthodonticMeasure(relative.HeightM, 0.3m, 2.5m, "Altura del familiar (m)");
        }
        if (input.MandibularDeviation == "NONE" && input.MandibularDeviationMm > 0
            || input.RcOcDiscrepancy == false && input.RcOcMagnitudeMm > 0)
            throw new ApiException(400, "La magnitud debe ser cero o quedar sin registrar cuando no hay desviación o discrepancia.");
        if (input.VoiceChanged == false && Optional(input.VoiceChangeDetails) is not null)
            throw new ApiException(400, "Deja sin registrar el detalle del cambio de voz cuando la respuesta es No.");

        var access = new ChartingAccess(db, support);
        await access.Write(async () => {
            await access.SharedPatient(patientId);
            var profile = await db.PatientProfiles.Include(x => x.User).SingleOrDefaultAsync(p => p.Id == patientId && p.IsActive && p.User.IsActive)
                ?? throw new ApiException(404, "Paciente no disponible para registrar información clínica.");
            if (profile.User.BirthDate.HasValue && input.StartDate < profile.User.BirthDate)
                throw new ApiException(400, "La fecha de inicio no puede ser anterior al nacimiento.");
            var validCodes = await db.Set<OrthodonticMedicalCondition>().Select(x => x.Code).ToArrayAsync();
            if (input.MedicalHistory.Any(x => !validCodes.Contains(x.Code)))
                throw new ApiException(400, "Antecedente médico no disponible.");
            var plan = await db.Set<OrthodonticPlan>().SingleOrDefaultAsync(x => x.PatientProfileId == patientId);
            var encounterScope = await consultationScope.Resolve(patientId, writing: true);
            var nextRevision = (await OrthodonticVersions(patientId).MaxAsync(x => (int?)x.Revision) ?? 0) + 1;
            var previous = await (await ConsultationVersions(patientId, OrthodonticVersions(patientId))).OrderByDescending(x => x.Revision).FirstOrDefaultAsync();
            if (input.ExpectedRevision != previous?.Revision)
                throw new ApiException(409, "La ficha de ortodoncia cambió. Recarga antes de guardar; tus cambios no se han aplicado.");
            var admission = await db.PatientAdmissions.SingleOrDefaultAsync(x => x.PatientProfileId == patientId);
            if (input.ExpectedAdmissionUpdatedAt != admission?.UpdatedAt)
                throw new ApiException(409, "La ficha del paciente cambió. Recarga antes de guardar; tus cambios no se han aplicado.");
            if (plan is null)
            {
                plan = new OrthodonticPlan { PatientProfileId = patientId };
                db.Add(plan);
            }
            var currentMedication = admission?.CurrentMedication;
            if (input.MedicalReview is { NoChanges: false } changedReview)
                currentMedication = changedReview.Medications.Any(x => x.IsCurrentlyActive)
                    ? true : currentMedication == true ? null : currentMedication;
            if (admission is null || admission.CurrentMedicalTreatment != input.CurrentMedicalTreatment
                || admission.CurrentMedication != currentMedication)
            {
                if (admission is null)
                {
                    admission = new PatientAdmission { PatientProfileId = patientId, UpdatedByUserId = Actor };
                    db.PatientAdmissions.Add(admission);
                }
                admission.CurrentMedicalTreatment = input.CurrentMedicalTreatment;
                admission.CurrentMedication = currentMedication;
                var now = DateTime.UtcNow;
                admission.UpdatedAt = now.AddTicks(-(now.Ticks % 10));
                admission.UpdatedByUserId = Actor;
                support.Audit("patient_admission_saved", "PatientAdmission", admission.Id, Actor);
            }
            var review = input.MedicalReview is null ? await Latest(patientId) : await Review(patientId, input.MedicalReview);
            if (encounterScope is not null) db.Add(new PatientConsultationProfileChange {
                ClinicalEncounterId = encounterScope.Id, RecordedByUserId = Actor,
                SnapshotJson = System.Text.Json.JsonSerializer.Serialize(new { Source = "Orthodontics", AdmissionId = admission?.Id,
                    input.CurrentMedicalTreatment, MedicalReviewId = review?.Id })
            });
            var version = new OrthodonticVersion {
                OrthodonticPlanId = plan.Id, Revision = nextRevision, ClinicalEncounterId = encounterScope?.Id,
                PreviousVersionId = previous?.Id, MedicalHistoryReviewId = review?.Id, UpdatedByUserId = Actor,
                StartDate = input.StartDate,
                EndDate = input.EndDate,
                OrthodonticReason = Optional(input.OrthodonticReason),
                HeightM = input.HeightM,
                WeightKg = input.WeightKg,
                FamilyOrthodonticTreatment = input.FamilyOrthodonticTreatment,
                FacialResemblance = Optional(input.FacialResemblance),
                BrothersCount = input.BrothersCount,
                SistersCount = input.SistersCount,
                MedicalTreatmentDetails = Optional(input.MedicalTreatmentDetails),
                MenarcheAge = input.MenarcheAge,
                VoiceChanged = input.VoiceChanged,
                VoiceChangeDetails = Optional(input.VoiceChangeDetails),
                CephalicProportion = Optional(input.CephalicProportion),
                UpperThirdPercent = input.UpperThirdPercent,
                MiddleThirdPercent = input.MiddleThirdPercent,
                LowerThirdPercent = input.LowerThirdPercent,
                FacialSymmetry = Optional(input.FacialSymmetry),
                FacialConvexity = Optional(input.FacialConvexity),
                FacialDivergence = Optional(input.FacialDivergence),
                LipPosture = Optional(input.LipPosture),
                PerioralMuscleTone = Optional(input.PerioralMuscleTone),
                NoseType = Optional(input.NoseType),
                MouthOpeningMm = input.MouthOpeningMm,
                MandibularDeviation = Optional(input.MandibularDeviation),
                MandibularDeviationMm = input.MandibularDeviationMm,
                AsymmetryCorrespondence = input.AsymmetryCorrespondence,
                UpperDentalMidline = Optional(input.UpperDentalMidline),
                LowerDentalMidline = Optional(input.LowerDentalMidline),
                RcOcDiscrepancy = input.RcOcDiscrepancy,
                RcOcMagnitudeMm = input.RcOcMagnitudeMm
            };
            version.Relatives = input.Relatives.Select(x => new OrthodonticRelative { Role = x.Role, Name = Optional(x.Name), HeightM = x.HeightM }).ToList();
            version.MedicalHistory = input.MedicalHistory.Select(x => new OrthodonticMedicalAnswer { Code = x.Code, Answer = x.Answer }).ToList();
            db.Add(version);
            support.Audit("orthodontic_record_saved", "OrthodonticVersion", version.Id, Actor,
                metadata: new { plan.PatientProfileId, PlanId = plan.Id, version.Revision, version.PreviousVersionId });
            return version.Id;
        });
        return await OrthodonticContextData(patientId);
    }
}

