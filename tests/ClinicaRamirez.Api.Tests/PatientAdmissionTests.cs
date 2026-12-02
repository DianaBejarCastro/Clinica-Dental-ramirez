using System.Net;
using System.Net.Http.Json;
using ClinicaRamirez.Api.Domain.Appointments;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.DTOs;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicaRamirez.Api.Tests;

public sealed class PatientAdmissionTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private sealed record Subject(HttpClient Client, Guid PatientId, Guid DoctorId, Guid UserId, Guid AppointmentId);
    private static string Url(Subject s) => $"/api/doctor/me/patients/{s.PatientId}/admission";
    private static string DocumentNumber(Subject s) => "00017A" + s.PatientId.ToString("N")[..8].ToUpperInvariant();
    private async Task<Subject> Setup()
    {
        var email = await f.CreateUser();
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var doctorUser = await db.Users.SingleAsync(x => x.Email == email);
        var doctor = new DoctorProfile { UserId = doctorUser.Id, ProfessionalLicense = Guid.NewGuid().ToString("N").ToUpperInvariant() };
        db.Add(doctor);
        db.UserRoles.Add(new() { UserId = doctorUser.Id, RoleId = await db.Roles.Where(x => x.Code == "DOCTOR").Select(x => x.Id).SingleAsync() });
        var patient = new PatientProfile { User = new User { FirstName = "Paciente", LastName = "Prueba", CanLogin = false,
            Email = Guid.NewGuid() + "@identity.example", DocumentType = "CI", DocumentNumber = Guid.NewGuid().ToString("N"), DocumentCountryCode = "BO" }, BloodType = "UNKNOWN", Notes = "Preservar nota anterior" };
        db.Add(patient);
        db.UserRoles.Add(new() { User = patient.User, RoleId = await db.Roles.Where(x => x.Code == "PATIENT").Select(x => x.Id).SingleAsync() });
        var center = new Center { ClinicId = Clinic.SingletonId, Code = "ADM_" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(), Name = "Prueba", Address = "Prueba" };
        db.Add(center);
        db.DoctorCenters.Add(new() { DoctorId = doctor.Id, CenterId = center.Id });
        var appointment = new Appointment { DoctorId = doctor.Id, PatientId = patient.Id, CenterId = center.Id,
            SpecialtyId = await db.Specialties.Select(x => x.Id).FirstAsync(), AppointmentDate = new(2026, 1, 10), StartTime = new(9, 0), EndTime = new(9, 30) };
        db.Add(appointment);
        await db.SaveChangesAsync();
        var client = f.Client();
        var login = await f.Login(client, email);
        client.DefaultRequestHeaders.Authorization = new("Bearer", login.Body.AccessToken);
        return new(client, patient.Id, doctor.Id, patient.User.Id, appointment.Id);
    }

    private static Dictionary<string, object?> Input(Subject s, DateTime? expected = null) => new()
    {
        ["firstName"] = "Paciente", ["lastName"] = "", ["birthDate"] = null, ["gender"] = "F",
        ["address"] = "Dirección registrada", ["phone"] = "70000001", ["email"] = "contact@example.com",
        ["emergencyContactName"] = "", ["emergencyContactPhone"] = "", ["bloodType"] = "UNKNOWN",
        ["cityOrOrigin"] = "Residencia", ["birthPlace"] = "Ciudad natal", ["landline"] = "2000000",
        ["status"] = "DRAFT", ["draft"] = true, ["recordIdentifier"] = "EXP-" + s.PatientId.ToString("N"),
        ["assignedDentistId"] = s.DoctorId, ["admissionDate"] = "2026-01-01", ["historicalFirstConsultationDate"] = "2025-12-01",
        ["referralKind"] = "SELF", ["medicalAlerts"] = "Riesgo registrado\nOtra alerta", ["familyHistory"] = "Antecedente familiar",
        ["consultationReason"] = "Consulta inicial", ["occupation"] = "Ocupación", ["maritalStatus"] = "Soltero/a",
        ["pregnancyStatus"] = null, ["currentMedicalTreatment"] = true, ["unusualAnesthesiaReaction"] = false,
        ["postInjuryBleeding"] = true, ["drugAllergy"] = false, ["surgicalRisk"] = false,
        ["documentType"] = "PASSPORT", ["documentNumber"] = DocumentNumber(s), ["documentCountryCode"] = "BO", ["updateIdentityDocument"] = true,
        ["expectedAdmissionUpdatedAt"] = expected, ["previousSurgery"] = false, ["frequentFainting"] = null,
        ["currentMedication"] = true, ["medicalReview"] = new ReviewInput(false, null, false, "Nota importante",
            [new("Alergia", null, null)], [new("Condición", null)], [new("Medicación", null, null, null)])
    };

    private async Task<PatientAdmissionDto> Save(Subject s, Dictionary<string, object?> input)
    {
        var response = await s.Client.PutAsJsonAsync(Url(s), input);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<PatientAdmissionDto>())!;
    }
    private Task<ClinicalContext?> Context(Subject s) => s.Client.GetFromJsonAsync<ClinicalContext>($"/api/doctor/me/patients/{s.PatientId}/clinical");

    [Fact] public async Task DraftReloadEditRemoveAndReloadPreserveHistoryAndAuthenticationIdentity()
    {
        var s = await Setup();
        string? authenticationEmail;
        using (var scope = f.Services.CreateScope()) authenticationEmail = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.Where(x => x.Id == s.UserId).Select(x => x.Email).SingleAsync();
        var saved = await Save(s, Input(s));
        var context = (await Context(s))!;
        Assert.Null(context.Patient.BirthDate); Assert.Null(context.Patient.Age);
        Assert.Equal("PASSPORT", context.Patient.DocumentType); Assert.Equal(DocumentNumber(s), context.Patient.DocumentNumber);
        Assert.Equal("Residencia", context.Admission!.CityOrOrigin); Assert.Equal("Ciudad natal", context.Admission.BirthPlace);
        Assert.Equal("contact@example.com", context.Admission.ContactEmail); Assert.Equal(authenticationEmail, context.Patient.Email);
        Assert.False(context.Admission.PreviousSurgery); Assert.Null(context.Admission.FrequentFainting);
        Assert.Equal("DRAFT", context.Admission.Status); Assert.True(context.Admission.Draft);
        Assert.Equal("2000000", context.Admission.Landline); Assert.Matches("^HC-[0-9]+$", context.Admission.RecordIdentifier!);
        Assert.Equal(s.DoctorId, context.Admission.AssignedDentistId); Assert.Null(context.Admission.AdmissionDate);
        Assert.Equal("Antecedente familiar", context.Admission.FamilyHistory); Assert.Equal("Consulta inicial", context.Admission.ConsultationReason);
        Assert.Equal("Riesgo registrado\nOtra alerta", context.Admission.MedicalAlerts);
        Assert.Null(context.Admission.PregnancyStatus); Assert.True(context.Admission.CurrentMedicalTreatment);
        Assert.False(context.Admission.UnusualAnesthesiaReaction); Assert.True(context.Admission.PostInjuryBleeding);
        Assert.False(context.Admission.DrugAllergy); Assert.False(context.Admission.SurgicalRisk);
        Assert.Equal("", context.Patient.EmergencyContactName); Assert.Equal("", context.Patient.EmergencyContactPhone);
        Assert.Null(context.Admission.FirstConsultationDate);
        var update = Input(s, saved.UpdatedAt);
        update["birthDate"] = LocalBirthDateAttribute.Today.AddYears(-20).AddDays(1).ToString("yyyy-MM-dd");
        update["lastName"] = "Editado"; update["cityOrOrigin"] = "Nueva residencia"; update["email"] = null;
        update["emergencyContactName"] = "Contacto editado"; update["emergencyContactPhone"] = "70000999";
        update["frequentFainting"] = true; update["familyHistory"] = "Familiar editado";
        update["currentMedication"] = false;
        update["medicalReview"] = new ReviewInput(false, context.LatestReview!.Id, false, "Nota editada", [], [], []);
        update["referralKind"] = "PROFESSIONAL"; update["referredByDoctorId"] = s.DoctorId;
        await Save(s, update);
        context = (await Context(s))!;
        Assert.Equal(19, context.Patient.Age); Assert.Equal("Editado", context.Patient.LastName);
        Assert.Equal("Nueva residencia", context.Admission!.CityOrOrigin); Assert.Null(context.Admission.ContactEmail);
        Assert.Equal(authenticationEmail, context.Patient.Email); Assert.Equal(s.DoctorId, context.Admission.ReferredByDoctorId);
        Assert.Equal("Contacto editado", context.Patient.EmergencyContactName); Assert.Equal("70000999", context.Patient.EmergencyContactPhone);
        Assert.True(context.Admission.FrequentFainting); Assert.Equal("Familiar editado", context.Admission.FamilyHistory);
        Assert.Empty(context.LatestReview!.Allergies); Assert.Empty(context.LatestReview.Conditions); Assert.Empty(context.LatestReview.Medications);
        using var verify = f.Services.CreateScope();
        var db = verify.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(2, await db.Set<PatientMedicalHistoryReview>().CountAsync(x => x.PatientProfileId == s.PatientId));
        Assert.Equal("Preservar nota anterior", await db.PatientProfiles.Where(x => x.Id == s.PatientId).Select(x => x.Notes).SingleAsync());
        Assert.Equal(authenticationEmail, await db.Users.Where(x => x.Id == s.UserId).Select(x => x.Email).SingleAsync());
    }

    [Fact] public async Task CompletedAppointmentWinsAndDoesNotOverwriteHistoricalDate()
    {
        var s = await Setup(); var saved = await Save(s, Input(s));
        using (var scope = f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Appointments.SingleAsync(x => x.Id == s.AppointmentId)).Status = "COMPLETED";
            await db.SaveChangesAsync();
        }
        var context = (await Context(s))!;
        Assert.True(context.Admission!.FirstConsultationDateDerived);
        Assert.Equal(new DateOnly(2026, 1, 10), context.Admission.FirstConsultationDate);
        Assert.Null(context.Admission.HistoricalFirstConsultationDate);
        var input = Input(s, saved.UpdatedAt); input["historicalFirstConsultationDate"] = "2024-01-01"; input["medicalReview"] = null;
        Assert.Equal(HttpStatusCode.OK, (await s.Client.PutAsJsonAsync(Url(s), input)).StatusCode);
    }

    [Fact] public async Task CompletingDoesNotInventMissingBirthOrAdmissionDates()
    {
        var s = await Setup(); var input = Input(s);
        input["lastName"] = "Paciente"; input["status"] = "COMPLETE"; input["draft"] = false;
        input["admissionDate"] = null; input["historicalFirstConsultationDate"] = null;
        var saved = await Save(s, input);
        Assert.Equal("COMPLETE", saved.Status); Assert.NotNull(saved.CompletedAt);
        var context = (await Context(s))!;
        Assert.Null(context.Patient.BirthDate); Assert.Null(context.Patient.Age);
        Assert.Null(context.Admission!.AdmissionDate); Assert.Null(context.Admission.FirstConsultationDate);
    }

    [Fact] public async Task ConcurrentAdmissionAndMedicalReviewConflictsRollBackPersonalUpdates()
    {
        var s = await Setup(); var saved = await Save(s, Input(s));
        var input = Input(s, saved.UpdatedAt); input["firstName"] = "Debe revertirse";
        // The latest review already exists; the stale null expected review must reject the entire transaction.
        Assert.Equal(HttpStatusCode.Conflict, (await s.Client.PutAsJsonAsync(Url(s), input)).StatusCode);
        Assert.Equal("Paciente", (await Context(s))!.Patient.FirstName);
        input["medicalReview"] = null; input["expectedAdmissionUpdatedAt"] = null;
        Assert.Equal(HttpStatusCode.Conflict, (await s.Client.PutAsJsonAsync(Url(s), input)).StatusCode);
    }

    [Fact] public async Task RecordNumbersAreGeneratedUniqueAndCannotBeChangedByClient()
    {
        var first = await Setup(); var second = await Setup();
        var results = await Task.WhenAll(Save(first, Input(first)), Save(second, Input(second)));
        Assert.NotEqual(results[0].RecordIdentifier, results[1].RecordIdentifier);
        Assert.All(results, admission => Assert.Matches("^HC-[0-9]+$", admission.RecordIdentifier!));
        var update = Input(first, results[0].UpdatedAt);
        update["medicalReview"] = null; update["recordIdentifier"] = results[1].RecordIdentifier;
        var updated = await Save(first, update);
        Assert.Equal(results[0].RecordIdentifier, updated.RecordIdentifier);
    }

    [Fact] public async Task MigrationBackfillsMissingNumbersAndPreservesExistingNumbers()
    {
        var first = await Setup(); var second = await Setup();
        await Save(first, Input(first)); await Save(second, Input(second));
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261201182630_CompletePatientAdmissionPersistence");
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"PatientAdmissions\" SET \"RecordIdentifier\" = NULL WHERE \"PatientProfileId\" = {first.PatientId}");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"PatientAdmissions\" SET \"RecordIdentifier\" = 'HC-900000' WHERE \"PatientProfileId\" = {second.PatientId}");
        }
        finally { await migrator.MigrateAsync(); }
        var recovered = (await Context(first))!.Admission!;
        Assert.Equal("HC-900001", recovered.RecordIdentifier);
        Assert.Equal("HC-900000", (await Context(second))!.Admission!.RecordIdentifier);
        var third = await Setup();
        Assert.Equal("HC-900002", (await Save(third, Input(third))).RecordIdentifier);
    }

    [Fact] public async Task OptionsAndProfessionalReferencesAreClinicScoped()
    {
        var s = await Setup();
        var options = (await s.Client.GetFromJsonAsync<AdmissionOptions>("/api/doctor/me/patients/admission-options"))!;
        Assert.Contains(options.Doctors, x => x.Id == s.DoctorId);
        var input = Input(s); input["referralKind"] = "PROFESSIONAL"; input["referredByDoctorId"] = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Client.PutAsJsonAsync(Url(s), input)).StatusCode);
        Assert.Null((await Context(s))!.Admission);
        using var anonymous = f.Client();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsJsonAsync(Url(s), Input(s))).StatusCode);
        using var withoutPermission = f.Client();
        var noPermissionLogin = await f.Login(withoutPermission, await f.CreateUser());
        withoutPermission.DefaultRequestHeaders.Authorization = new("Bearer", noPermissionLogin.Body.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await withoutPermission.PutAsJsonAsync(Url(s), Input(s))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await s.Client.PutAsJsonAsync($"/api/doctor/me/patients/{Guid.NewGuid()}/admission", Input(s))).StatusCode);
    }
}
