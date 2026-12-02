using System.Net;
using System.Net.Http.Json;
using ClinicaRamirez.Api.Domain.Appointments;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicaRamirez.Api.Tests;

public sealed class ImplantSurgeryTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private sealed record Subject(HttpClient Client, Guid PatientId, Guid DoctorId, Guid UserId, Guid AppointmentId);
    private static string Url(Subject s) => $"/api/doctor/me/patients/{s.PatientId}/implant-surgery";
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

    private static ImplantSurgerySaveInput Input(Subject s, int? revision = null) => new(revision,
        "Rehabilitación", "Implante en zona 3.6", "Prótesis unitaria", "Colocación de implante dental", "Técnica descrita",
        new(2026, 1, 1), new(2026, 1, 10), new(2026, 1, 1), true, false, null,
        [new("LEAD_SURGEON", s.DoctorId, ""), new("ASSISTANT", null, "Asistente externo")],
        [new("PATIENT", "Paciente Prueba", "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aVQAAAABJRU5ErkJggg==")],
        [new(new(2026, 1, 10), "Colocación", s.DoctorId, "")]);

    private async Task<ImplantSurgeryRecord> Save(Subject s, ImplantSurgerySaveInput input)
    {
        var response = await s.Client.PutAsJsonAsync(Url(s), input);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<ImplantSurgeryRecord>())!;
    }

    [Fact] public async Task SaveReloadEditRemoveAndHistoryPreservePreviousClinicalVersion()
    {
        var s = await Setup();
        var empty = await s.Client.GetFromJsonAsync<ImplantSurgeryContext>(Url(s));
        Assert.Null(empty!.Record); Assert.Contains(empty.Doctors, d => d.Id == s.DoctorId);
        var initial = await Save(s, Input(s)); Assert.Equal(1, initial.Revision);
        var loaded = (await s.Client.GetFromJsonAsync<ImplantSurgeryContext>(Url(s)))!.Record!;
        Assert.Equal("Rehabilitación", loaded.ConsultationReason); Assert.Equal("Implante en zona 3.6", loaded.SurgicalPlan);
        Assert.Equal("Prótesis unitaria", loaded.ProstheticPlan); Assert.Equal("Colocación de implante dental", loaded.SurgeryType);
        Assert.Equal("Técnica descrita", loaded.SurgeryDescription); Assert.True(loaded.ConsentAccepted); Assert.False(loaded.RecordsUseAccepted);
        Assert.Null(loaded.AdditionalProceduresAccepted); Assert.Equal("implant-surgery-v1", loaded.ConsentTextVersion);
        Assert.Equal(new DateOnly(2026, 1, 1), loaded.AuthorizationDate); Assert.Equal(new DateOnly(2026, 1, 10), loaded.SurgeryDate);
        Assert.Equal(new DateOnly(2026, 1, 1), loaded.ConsentDate); Assert.Equal(2, loaded.Team.Length);
        Assert.Equal(s.DoctorId, loaded.Team.Single(t => t.Role == "LEAD_SURGEON").DoctorId);
        Assert.Equal(Input(s).Signatures[0].ImageData, Assert.Single(loaded.Signatures).ImageData);
        Assert.Equal("Colocación", Assert.Single(loaded.FollowUps).Procedure);
        var edited = await Save(s, Input(s, loaded.Revision) with { ConsultationReason = "Consulta editada", Team = [], Signatures = [], FollowUps = [] });
        Assert.Equal(2, edited.Revision);
        loaded = (await s.Client.GetFromJsonAsync<ImplantSurgeryContext>(Url(s)))!.Record!;
        Assert.Equal("Consulta editada", loaded.ConsultationReason); Assert.Empty(loaded.Team); Assert.Empty(loaded.Signatures); Assert.Empty(loaded.FollowUps);
        var history = (await s.Client.GetFromJsonAsync<ImplantSurgeryRecord[]>(Url(s) + "/history"))!;
        Assert.Equal(2, history.Length); Assert.Equal("Rehabilitación", history[1].ConsultationReason);
        Assert.Single(history[1].FollowUps); Assert.Single(history[1].Signatures);
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(2, await db.AuditLogs.CountAsync(a => a.EntityId == initial.Id || a.EntityId == edited.Id));
    }

    [Fact] public async Task StaleAndConcurrentWritesCannotOverwriteOrDuplicateVersions()
    {
        var s = await Setup(); await Save(s, Input(s));
        Assert.Equal(HttpStatusCode.Conflict, (await s.Client.PutAsJsonAsync(Url(s), Input(s))).StatusCode);
        var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => s.Client.PutAsJsonAsync(Url(s), Input(s, 1))));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(2, (await s.Client.GetFromJsonAsync<ImplantSurgeryRecord[]>(Url(s) + "/history"))!.Length);
    }

    [Fact] public async Task InvalidImageAndDuplicateRolesAreRejectedWithoutCreatingRecord()
    {
        var s = await Setup(); var input = Input(s);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Client.PutAsJsonAsync(Url(s), input with { Signatures = [new("PATIENT", "Paciente", "data:image/svg+xml;base64,PHN2Zz4=")] })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Client.PutAsJsonAsync(Url(s), input with { Team = [input.Team[0], input.Team[0]] })).StatusCode);
        Assert.Null((await s.Client.GetFromJsonAsync<ImplantSurgeryContext>(Url(s)))!.Record);
    }

    [Fact] public async Task UnknownPatientAndUnlinkedProfessionalCannotBeUsed()
    {
        var s = await Setup();
        Assert.Equal(HttpStatusCode.NotFound, (await s.Client.GetAsync($"/api/doctor/me/patients/{Guid.NewGuid()}/implant-surgery")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Client.PutAsJsonAsync(Url(s), Input(s) with { Team = [new("LEAD_SURGEON", Guid.NewGuid(), "No válido")] })).StatusCode);
        Assert.Null((await s.Client.GetFromJsonAsync<ImplantSurgeryContext>(Url(s)))!.Record);
    }

    [Fact] public async Task MissingWritePermissionRejectsSaveEvenForAnAssociatedDoctor()
    {
        var s = await Setup();
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var grant = await db.RolePermissions.SingleAsync(x => x.Role.Code == "DOCTOR" && x.Permission.Code == "clinical_history.update");
        db.Remove(grant); await db.SaveChangesAsync();
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await s.Client.PutAsJsonAsync(Url(s), Input(s))).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await s.Client.GetAsync(Url(s))).StatusCode);
        }
        finally { db.Add(grant); await db.SaveChangesAsync(); }
    }

    [Fact] public async Task FutureFollowUpsAndConsentAreRejectedButScheduledSurgeryIsAllowed()
    {
        var s = await Setup(); var future = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(1);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Client.PutAsJsonAsync(Url(s), Input(s) with { ConsentDate = future })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Client.PutAsJsonAsync(Url(s), Input(s) with { FollowUps = [new(future, "Futuro", s.DoctorId, "")] })).StatusCode);
        var record = await Save(s, Input(s) with { SurgeryDate = future }); Assert.Equal(future, record.SurgeryDate);
    }

    [Fact] public async Task HistoricalInactiveProfessionalCanBePreservedButNotAssignedToNewFollowUp()
    {
        var s = await Setup(); var other = await Setup();
        var input = Input(s) with { Team = [], FollowUps = [new(new(2026, 1, 10), "Original", other.DoctorId, "")] };
        await Save(s, input);
        using (var scope = f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.DoctorProfiles.SingleAsync(d => d.Id == other.DoctorId)).IsActive = false; await db.SaveChangesAsync();
        }
        await Save(s, input with { ExpectedRevision = 1 });
        var changed = input with { ExpectedRevision = 2, FollowUps = [new(new(2026, 1, 11), "Nuevo", other.DoctorId, "")] };
        Assert.Equal(HttpStatusCode.BadRequest, (await s.Client.PutAsJsonAsync(Url(s), changed)).StatusCode);
        Assert.Equal(2, (await s.Client.GetFromJsonAsync<ImplantSurgeryContext>(Url(s)))!.Record!.Revision);
    }
}
