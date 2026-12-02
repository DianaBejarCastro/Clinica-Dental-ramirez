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

public sealed class ConsultationModuleLinkTests(IdentityFixture f) : IClassFixture<IdentityFixture>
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

    private async Task<(Guid SessionId, Guid A, Guid B)> Active(Subject subject)
    {
        using var scope=f.Services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var center=await db.Appointments.Where(a=>a.Id==subject.AppointmentId).Select(a=>a.CenterId).SingleAsync();
        var session=new PatientConsultation { PatientProfileId=subject.PatientId, DoctorProfileId=subject.DoctorId, CenterId=center, ClinicalAt=DateTime.UtcNow, Reason="Consulta de prueba", IdempotencyKey=Guid.NewGuid() };
        db.Add(session); await db.SaveChangesAsync();
        var a=new TreatmentEpisode {PatientProfileId=subject.PatientId,PrimaryDoctorProfileId=subject.DoctorId,Title="Tratamiento A"};
        var b=new TreatmentEpisode {PatientProfileId=subject.PatientId,PrimaryDoctorProfileId=subject.DoctorId,Title="Tratamiento B"}; db.AddRange(a,b);
        var first=new ClinicalEncounter {PatientConsultationId=session.Id,PatientProfileId=subject.PatientId,DoctorProfileId=subject.DoctorId,TreatmentEpisodeId=a.Id};
        var second=new ClinicalEncounter {PatientConsultationId=session.Id,PatientProfileId=subject.PatientId,DoctorProfileId=subject.DoctorId,TreatmentEpisodeId=b.Id}; db.AddRange(first,second); await db.SaveChangesAsync();
        session.ActiveEncounterId=first.Id; await db.SaveChangesAsync(); Headers(subject,session.Id,first.Id,0); return(session.Id,first.Id,second.Id);
    }
    private static void Headers(Subject s,Guid session,Guid encounter,long revision)
    {
        foreach(var key in new[]{"X-Consultation-Id","X-Active-Encounter-Id","X-Consultation-Revision"})s.Client.DefaultRequestHeaders.Remove(key);
        s.Client.DefaultRequestHeaders.Add("X-Consultation-Id",session.ToString());s.Client.DefaultRequestHeaders.Add("X-Active-Encounter-Id",encounter.ToString());s.Client.DefaultRequestHeaders.Add("X-Consultation-Revision",revision.ToString());
    }
    [Fact] public async Task SpecialtyVersionsStayLinkedWhenSwitchingTreatmentsAndStaleWritesFail()
    {
        var s=await Setup(); var active=await Active(s); var one=await Save(s,Input(s)); Assert.Equal(1,one.Revision);
        using(var scope=f.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();Assert.Equal(active.A,(await db.Set<ImplantSurgeryVersion>().SingleAsync(v=>v.Id==one.Id)).ClinicalEncounterId);var session=await db.Set<PatientConsultation>().SingleAsync(v=>v.Id==active.SessionId);session.ActiveEncounterId=active.B;session.Revision++;await db.SaveChangesAsync(); }
        Assert.Equal(HttpStatusCode.Conflict,(await s.Client.PutAsJsonAsync(Url(s),Input(s,one.Revision))).StatusCode);
        Headers(s,active.SessionId,active.B,1); Assert.Null((await s.Client.GetFromJsonAsync<ImplantSurgeryContext>(Url(s)))!.Record);
        var two=await Save(s,Input(s) with { SurgicalPlan="Plan exclusivo B" });Assert.Equal(2,two.Revision);
        using(var scope=f.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();var rows=await db.Set<ImplantSurgeryVersion>().Where(v=>v.Id==one.Id||v.Id==two.Id).ToArrayAsync();Assert.Equal(active.A,rows.Single(v=>v.Id==one.Id).ClinicalEncounterId);Assert.Equal(active.B,rows.Single(v=>v.Id==two.Id).ClinicalEncounterId); }
        foreach(var key in new[]{"X-Consultation-Id","X-Active-Encounter-Id","X-Consultation-Revision"})s.Client.DefaultRequestHeaders.Remove(key);
        Assert.Equal(HttpStatusCode.Conflict,(await s.Client.PutAsJsonAsync(Url(s),Input(s,2))).StatusCode);
    }
}