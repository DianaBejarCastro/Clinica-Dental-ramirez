using System.Net;
using System.Net.Http.Json;
using ClinicaRamirez.Api.Domain.Appointments;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicaRamirez.Api.Tests;

public sealed class PatientSummaryTests(IdentityFixture fixture) : IClassFixture<IdentityFixture>
{
    private sealed record Care(HttpClient Client, Guid PatientId, Guid DoctorId, Guid UserId, Guid CenterId);
    private async Task<Care> Setup()
    {
        var email = await fixture.CreateUser();
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(x => x.Email == email);
        var doctor = new DoctorProfile { UserId = user.Id, ProfessionalLicense = Guid.NewGuid().ToString("N").ToUpperInvariant() };
        var patient = new PatientProfile { User = new User { FirstName = "Paciente", LastName = "Resumen", CanLogin = false,
            DocumentType = "CI", DocumentCountryCode = "BO", DocumentNumber = Guid.NewGuid().ToString("N").ToUpperInvariant() }, BloodType = "UNKNOWN" };
        var center = new Center { ClinicId = Clinic.SingletonId, Code = "SUMMARY_" + Guid.NewGuid().ToString("N").ToUpperInvariant(), Name = "Prueba", Address = "Prueba" };
        db.AddRange(doctor, patient, center);
        db.UserRoles.Add(new() { UserId = user.Id, RoleId = await db.Roles.Where(x => x.Code == "DOCTOR").Select(x => x.Id).SingleAsync() });
        db.DoctorCenters.Add(new() { DoctorId = doctor.Id, CenterId = center.Id });
        db.Add(new Appointment { DoctorId = doctor.Id, PatientId = patient.Id, CenterId = center.Id,
            SpecialtyId = await db.Specialties.Select(x => x.Id).FirstAsync(), AppointmentDate = new(2026, 1, 1), StartTime = new(9, 0), EndTime = new(9, 30) });
        await db.SaveChangesAsync();
        var client = fixture.Client(); var login = await fixture.Login(client, email);
        client.DefaultRequestHeaders.Authorization = new("Bearer", login.Body.AccessToken);
        return new(client, patient.Id, doctor.Id, user.Id, center.Id);
    }
    private static string Url(Care care) => $"/api/doctor/me/patients/{care.PatientId}/summary";
    private async Task<ClinicalEncounter> Encounter(Care care, int day)
    {
        using var scope = fixture.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var appointment = new Appointment { DoctorId = care.DoctorId, PatientId = care.PatientId, CenterId = care.CenterId,
            SpecialtyId = await db.Specialties.Select(x => x.Id).FirstAsync(), AppointmentDate = new(2026, 2, day), StartTime = new(9, 0), EndTime = new(9, 30), Reason = "Revisión " + day };
        var episode = new TreatmentEpisode { PatientProfileId = care.PatientId, PrimaryDoctorProfileId = care.DoctorId, Title = "Tratamiento " + day };
        var review = new PatientMedicalHistoryReview { PatientProfileId = care.PatientId, ReviewedByUserId = care.UserId };
        var encounter = new ClinicalEncounter { AppointmentId = appointment.Id, PatientProfileId = care.PatientId, DoctorProfileId = care.DoctorId,
            TreatmentEpisodeId = episode.Id, MedicalHistoryReviewId = review.Id, StartedAt = new(2026, 2, day, 13, 0, 0, DateTimeKind.Utc) };
        db.AddRange(appointment, episode, review, encounter); await db.SaveChangesAsync(); return encounter;
    }
    private static async Task<PatientSummary> Read(Care care)
    {
        var response = await care.Client.GetAsync(Url(care));
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<PatientSummary>())!;
    }

    [Fact]
    public async Task ScheduledAppointmentsDoNotBecomeConsultationsAndEmptySummaryIsReadOnly()
    {
        var care = await Setup();
        using var scope = fixture.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var auditCount = await db.AuditLogs.CountAsync();
        var data = await Read(care);
        Assert.Equal(0, data.ConsultationCount); Assert.Empty(data.Consultations);
        Assert.True(data.CanViewTreatments); Assert.Equal(0, data.ActiveTreatmentCount); Assert.Empty(data.Treatments);
        Assert.Equal(auditCount, await db.AuditLogs.CountAsync());
        Assert.False(await db.Set<ClinicalEncounter>().AnyAsync(x => x.PatientProfileId == care.PatientId));
    }

    [Fact]
    public async Task RecentConsultationsUseStoredDatesAuthorsAndOnlyRelatedAvailableRecords()
    {
        var care = await Setup();
        await Encounter(care, 1); await Encounter(care, 2); await Encounter(care, 3); var latest = await Encounter(care, 4);
        using var scope = fixture.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var soap = new SoapNote { ClinicalEncounterId = latest.Id, Assessment = "Diagnóstico registrado" };
        db.AddRange(soap,
            new OdontogramExam { PatientProfileId = care.PatientId, ClinicalEncounterId = latest.Id, CreatedByDoctorProfileId = care.DoctorId, ClinicalDate = latest.StartedAt },
            new RadiographStudy { PatientProfileId = care.PatientId, ClinicalEncounterId = latest.Id, ClinicId = Clinic.SingletonId, UploadedByUserId = care.UserId, AcquiredOn = new(2026, 2, 4), Status = "READY" },
            new RadiographStudy { PatientProfileId = care.PatientId, ClinicalEncounterId = latest.Id, ClinicId = Clinic.SingletonId, UploadedByUserId = care.UserId, AcquiredOn = new(2026, 2, 4), Status = "PENDING" });
        await db.SaveChangesAsync();
        db.Add(new SoapAddendum { OriginalEntryId = soap.Id, Reason = "Aclaración", Content = "Dato clínico adicional", CreatedByUserId = care.UserId });
        await db.SaveChangesAsync();
        var data = await Read(care);
        Assert.Equal(4, data.ConsultationCount); Assert.Equal(3, data.Consultations.Length);
        var item = data.Consultations[0];
        Assert.Equal(latest.Id, item.Id); Assert.Equal(latest.StartedAt, item.ClinicalDate);
        Assert.Equal("Revisión 4", item.Reason); Assert.Equal("Tratamiento 4", item.Title);
        Assert.Equal("Prueba Integración", item.DoctorName); Assert.Equal(1, item.OdontogramCount);
        Assert.Equal(1, item.RadiographCount); Assert.Equal(2, item.NoteCount); Assert.Null(item.ProcedureCount);
        Assert.All(data.Consultations.Skip(1), x => { Assert.Equal(0, x.NoteCount); Assert.Equal(0, x.RadiographCount); });
    }

    [Fact]
    public async Task OnlyActivePlansCountAndProgressUsesSavedItemsWithoutDuplicatingSpecialtyRecords()
    {
        var care = await Setup(); var activeEncounter = await Encounter(care, 10);
        var draftEncounter = await Encounter(care, 11); var completedEncounter = await Encounter(care, 12);
        using var scope = fixture.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var active = new TreatmentPlan { TreatmentEpisodeId = activeEncounter.TreatmentEpisodeId, Title = "Plan activo", Status = "IN_PROGRESS" };
        db.AddRange(active,
            new TreatmentPlan { TreatmentEpisodeId = draftEncounter.TreatmentEpisodeId, Title = "Borrador", Status = "DRAFT" },
            new TreatmentPlan { TreatmentEpisodeId = completedEncounter.TreatmentEpisodeId, Title = "Completado", Status = "COMPLETED" },
            new TreatmentPlanItem { TreatmentPlanId = active.Id, ProcedureName = "Procedimiento completado", Status = "COMPLETED", UnitPrice = 10 },
            new TreatmentPlanItem { TreatmentPlanId = active.Id, ProcedureName = "Procedimiento pendiente", Status = "IN_PROGRESS", UnitPrice = 10 },
            new TreatmentPlanItem { TreatmentPlanId = active.Id, ProcedureName = "Procedimiento cancelado", Status = "CANCELLED", UnitPrice = 10 },
            new OrthodonticPlan { PatientProfileId = care.PatientId }, new ImplantSurgeryPlan { PatientProfileId = care.PatientId });
        await db.SaveChangesAsync();
        var data = await Read(care); Assert.Equal(1, data.ActiveTreatmentCount);
        var plan = Assert.Single(data.Treatments); Assert.Equal(active.Id, plan.Id);
        Assert.Equal(1, plan.CompletedItems); Assert.Equal(2, plan.TotalItems); Assert.Equal(50, plan.ProgressPercent);
    }

    [Fact]
    public async Task ClinicalPermissionDoesNotRevealTreatmentsWithoutTheirSeparatePermission()
    {
        var care = await Setup(); await Encounter(care, 15);
        using var scope = fixture.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var grant = await db.RolePermissions.Include(x => x.Role).Include(x => x.Permission)
            .SingleAsync(x => x.Role.Code == "DOCTOR" && x.Permission.Code == "treatments.view");
        var roleId = grant.RoleId; var permissionId = grant.PermissionId;
        db.Remove(grant); await db.SaveChangesAsync();
        try { var data = await Read(care); Assert.False(data.CanViewTreatments); Assert.Null(data.ActiveTreatmentCount); Assert.Empty(data.Treatments); Assert.Single(data.Consultations); }
        finally { db.RolePermissions.Add(new() { RoleId = roleId, PermissionId = permissionId }); await db.SaveChangesAsync(); }
    }

    [Fact]
    public async Task UnrelatedPatientsAndInactiveClinicAssignmentsRemainInaccessible()
    {
        var care = await Setup();
        Assert.Equal(HttpStatusCode.NotFound, (await care.Client.GetAsync($"/api/doctor/me/patients/{Guid.NewGuid()}/summary")).StatusCode);
        using var scope = fixture.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var assignment = await db.DoctorCenters.SingleAsync(x => x.DoctorId == care.DoctorId && x.CenterId == care.CenterId);
        assignment.IsActive = false; await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await care.Client.GetAsync(Url(care))).StatusCode);
        using var anonymous = fixture.Client(); Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Url(care))).StatusCode);
        using var unprivileged = fixture.Client(); var login = await fixture.Login(unprivileged, await fixture.CreateUser());
        unprivileged.DefaultRequestHeaders.Authorization = new("Bearer", login.Body.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden, (await unprivileged.GetAsync(Url(care))).StatusCode);
    }
}
