using System.ComponentModel.DataAnnotations;
using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.DTOs;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed partial class ClinicalCareService
{
    private static string? Optional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<DateOnly?> FirstCompletedConsultation(Guid patientId)
    {
        var appointment = await db.Appointments.AsNoTracking()
        .Where(x => x.PatientId == patientId && x.AppointmentDate <= LocalBirthDateAttribute.Today
            && (x.Status == "COMPLETED" || db.Set<ClinicalEncounter>().Any(e =>
                e.AppointmentId == x.Id && e.PatientProfileId == patientId && e.Status == "COMPLETED")))
        .OrderBy(x => x.AppointmentDate).ThenBy(x => x.StartTime)
        .Select(x => (DateOnly?)x.AppointmentDate).FirstOrDefaultAsync();
        var consultation = await db.Set<PatientConsultation>().AsNoTracking()
            .Where(x => x.PatientProfileId == patientId && x.Status == "COMPLETED")
            .OrderBy(x => x.ClinicalAt).Select(x => (DateTime?)x.ClinicalAt).FirstOrDefaultAsync();
        var date = consultation.HasValue ? DateOnly.FromDateTime(consultation.Value.AddHours(-4)) : (DateOnly?)null;
        return appointment.HasValue && (!date.HasValue || appointment < date) ? appointment : date;
    }

    private async Task<PatientAdmissionDto?> AdmissionDto(PatientAdmission? a, Guid patientId)
    {
        if (a is null) return null;
        var first = await FirstCompletedConsultation(patientId);
        return new PatientAdmissionDto(a.Id, a.PatientProfileId, a.CityOrOrigin, a.OfficeAddress, a.OfficePhone,
            a.MaritalStatus, a.Occupation, a.BirthPlace, a.FamilyHistory, a.PregnancyStatus, a.PreviousSurgery,
            a.CurrentMedicalTreatment, a.CurrentMedication, a.UnusualAnesthesiaReaction, a.PostInjuryBleeding,
            a.DrugAllergy, a.FrequentFainting, a.SurgicalRisk, a.MedicalAlerts, a.ReferredBy, a.ConsultationReason,
            a.Status, a.Draft, a.UpdatedAt, a.CompletedAt, a.UpdatedByUserId, a.Landline, a.RecordIdentifier,
            a.AssignedDentistId, a.AdmissionDate, a.HistoricalFirstConsultationDate,
            first, first.HasValue, a.ReferralKind, a.ReferredByDoctorId, a.ContactEmail);
    }

    public async Task<AdmissionOptions> GetAdmissionOptions()
    {
        await Doctor();
        if (await db.Clinics.CountAsync() != 1) throw new ApiException(403, "Contexto de clínica no disponible.");
        var clinic = await db.Clinics.Select(x => x.Id).SingleAsync();
        var doctors = await db.DoctorProfiles.AsNoTracking()
            .Where(x => x.IsActive && x.User.IsActive && db.DoctorCenters.Any(c =>
                c.DoctorId == x.Id && c.IsActive && c.Center.IsActive && c.Center.ClinicId == clinic))
            .OrderBy(x => x.User.LastName).ThenBy(x => x.User.FirstName)
            .Select(x => new AdmissionDoctorOption(x.Id, x.User.FirstName + " " + x.User.LastName)).ToArrayAsync();
        return new AdmissionOptions(doctors);
    }

    public async Task<PatientAdmissionDto?> GetAdmission(Guid patientId)
    {
        await new ChartingAccess(db, support).SharedPatient(patientId);
        var profile = await db.PatientProfiles.AsNoTracking().Include(x => x.Admission)
            .SingleOrDefaultAsync(x => x.Id == patientId && x.IsActive)
            ?? throw new ApiException(404, "Paciente no disponible.");
        return await AdmissionDto(profile.Admission, patientId);
    }

    private async Task ValidateAdmissionDoctor(Guid? id, Guid? unchanged, string field)
    {
        if (!id.HasValue || id == unchanged) return;
        var clinic = await db.Clinics.Select(x => x.Id).SingleAsync();
        if (!await db.DoctorProfiles.AnyAsync(d => d.Id == id && d.IsActive && d.User.IsActive
            && db.DoctorCenters.Any(c => c.DoctorId == d.Id && c.IsActive && c.Center.IsActive && c.Center.ClinicId == clinic)))
            throw new ApiException(400, $"{field}: selecciona un profesional activo de la clínica.");
    }

    public async Task<PatientAdmissionDto> SaveAdmission(Guid patientId, PatientAdmissionSaveInput input)
    {
        if (!await Can("clinical_history.update")) throw new ApiException(403, "No tienes permiso para modificar esta ficha.");
        if (input.Status is not ("DRAFT" or "COMPLETE") || (input.Status == "DRAFT") != input.Draft)
            throw new ApiException(400, "Estado de admisión inválido.");
        if (input.BirthDate > LocalBirthDateAttribute.Today)
            throw new ApiException(400, "Las fechas registradas no pueden ser futuras.");
        if (input.ReferralKind is not (null or "" or "SELF" or "PROFESSIONAL"))
            throw new ApiException(400, "Procedencia de referencia inválida.");
        if (input.ReferralKind == "PROFESSIONAL" && !input.ReferredByDoctorId.HasValue)
            throw new ApiException(400, "Selecciona el profesional que refiere al paciente.");
        if (input.ReferralKind != "PROFESSIONAL" && input.ReferredByDoctorId.HasValue)
            throw new ApiException(400, "La referencia profesional es inconsistente.");

        await using var tx = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(820030)");
        await new ChartingAccess(db, support).SharedPatient(patientId);
        var encounterScope = await consultationScope.Resolve(patientId, writing: true);
        var profile = await db.PatientProfiles.Include(x => x.User).Include(x => x.Admission)
            .SingleOrDefaultAsync(x => x.Id == patientId && x.IsActive && x.User.IsActive)
            ?? throw new ApiException(404, "Paciente no disponible.");
        var existing = profile.Admission;
        var beforeSnapshot = encounterScope is null ? null : System.Text.Json.JsonSerializer.Serialize(new {
            profile.User.FirstName, profile.User.LastName, profile.User.BirthDate, profile.User.Gender,
            profile.User.Address, profile.User.Phone, profile.User.Email,
            Admission = existing is null ? null : await AdmissionDto(existing, patientId)
        });
        if (existing is not null && input.ExpectedAdmissionUpdatedAt != existing.UpdatedAt
            || existing is null && input.ExpectedAdmissionUpdatedAt.HasValue)
            throw new ApiException(409, "La ficha cambió. Recarga antes de guardar; tus cambios no se han aplicado.");

        var first = await FirstCompletedConsultation(patientId);
        if (input.BirthDate.HasValue && first < input.BirthDate)
            throw new ApiException(400, "La primera consulta no puede ser anterior al nacimiento.");
        await ValidateAdmissionDoctor(input.AssignedDentistId, existing?.AssignedDentistId, "Odontólogo asignado");
        await ValidateAdmissionDoctor(input.ReferredByDoctorId, existing?.ReferredByDoctorId, "Referido por");

        var user = profile.User;
        user.FirstName = Text(input.FirstName, "Nombre", 100);
        user.LastName = Optional(input.LastName) ?? "";
        user.BirthDate = input.BirthDate;
        user.Gender = Optional(input.Gender);
        user.Address = Optional(input.Address);
        user.Phone = Optional(input.Phone);
        var email = Optional(input.Email)?.ToLowerInvariant();
        if (email is not null && !new EmailAddressAttribute().IsValid(email))
            throw new ApiException(400, "El correo electrónico no es válido.");
        // A clinical contact email must never change the authentication identity or Google account linking.
        if (input.UpdateIdentityDocument || input.DocumentType is not null || input.DocumentNumber is not null || input.DocumentCountryCode is not null)
            await IdentityDocument.Apply(db, user, Optional(input.DocumentType), Optional(input.DocumentNumber), Optional(input.DocumentCountryCode), required: false);

        var blood = Optional(input.BloodType)?.ToUpperInvariant() ?? "";
        if (blood is not ("" or "A+" or "A-" or "B+" or "B-" or "AB+" or "AB-" or "O+" or "O-" or "UNKNOWN"))
            throw new ApiException(400, "Tipo sanguíneo inválido.");
        profile.EmergencyContactName = Optional(input.EmergencyContactName) ?? "";
        profile.EmergencyContactPhone = Optional(input.EmergencyContactPhone) ?? "";
        profile.BloodType = blood;
        // This legacy field is not edited by admission; omitted notes must not erase its history.
        if (input.Notes is not null) profile.Notes = Optional(input.Notes);

        var a = existing ?? new PatientAdmission { PatientProfileId = profile.Id, UpdatedByUserId = Actor };
        var previousStatus = a.Status;
        a.CityOrOrigin = Optional(input.CityOrOrigin);
        a.BirthPlace = Optional(input.BirthPlace);
        // OfficeAddress/OfficePhone remain historical; the current sheet no longer edits them.
        a.MaritalStatus = Optional(input.MaritalStatus);
        a.Occupation = Optional(input.Occupation);
        a.FamilyHistory = Optional(input.FamilyHistory);
        a.PregnancyStatus = input.PregnancyStatus;
        a.PreviousSurgery = input.PreviousSurgery;
        a.CurrentMedicalTreatment = input.CurrentMedicalTreatment;
        a.CurrentMedication = input.CurrentMedication;
        a.UnusualAnesthesiaReaction = input.UnusualAnesthesiaReaction;
        a.PostInjuryBleeding = input.PostInjuryBleeding;
        a.DrugAllergy = input.DrugAllergy;
        a.FrequentFainting = input.FrequentFainting;
        a.SurgicalRisk = input.SurgicalRisk;
        a.MedicalAlerts = Optional(input.MedicalAlerts);
        a.ConsultationReason = Optional(input.ConsultationReason);
        a.Landline = Optional(input.Landline);
        a.ContactEmail = email;
        // The database assigns the unique record number once; client updates cannot replace it.
        a.AssignedDentistId = input.AssignedDentistId;
        // AdmissionDate and HistoricalFirstConsultationDate are retained only as historical data.
        a.ReferralKind = Optional(input.ReferralKind);
        a.ReferredByDoctorId = input.ReferredByDoctorId;
        // Preserve the previous free-text referral as historical data, not as another editable source.
        a.Status = input.Status;
        a.Draft = input.Draft;
        var now = DateTime.UtcNow;
        a.UpdatedAt = now.AddTicks(-(now.Ticks % 10)); // PostgreSQL stores microsecond precision.
        a.UpdatedByUserId = Actor;
        a.CompletedAt = input.Draft ? null : a.CompletedAt ?? a.UpdatedAt;
        if (!input.Draft && user.LastName.Length == 0)
            throw new ApiException(400, "Para completar la ficha registra los apellidos del paciente.");
        if (existing is null) db.PatientAdmissions.Add(a);

        if (input.CurrentMedication == false)
        {
            var medications = input.MedicalReview is { NoChanges: false } changedReview
                ? changedReview.Medications
                : await Latest(patientId) is { } latest ? (await ReviewDto(latest)).Medications : [];
            if (medications.Any(x => x.IsCurrentlyActive))
                throw new ApiException(400, "Retira los medicamentos activos antes de confirmar que no toma medicación actual.");
        }
        if (input.MedicalReview is not null) await Review(patientId, input.MedicalReview);
        if (encounterScope is not null) db.Add(new PatientConsultationProfileChange {
            ClinicalEncounterId = encounterScope.Id, RecordedByUserId = Actor,
            SnapshotJson = System.Text.Json.JsonSerializer.Serialize(new { AdmissionId = a.Id, Before = beforeSnapshot, Input = input })
        });
        support.Audit("patient_identity_updated", "User", user.Id, Actor, metadata: new { PatientProfileId = patientId, AdmissionId = a.Id });
        support.Audit("patient_admission_saved", "PatientAdmission", a.Id, Actor);
        if (!input.Draft && previousStatus != "COMPLETE") support.Audit("patient_admission_completed", "PatientAdmission", a.Id, Actor);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: "23505" or "23503" or "23514" })
        { throw new ApiException(409, "La ficha tiene un dato duplicado o una relación que ya no está disponible."); }
        await tx.CommitAsync();
        return (await AdmissionDto(a, patientId))!;
    }
}
