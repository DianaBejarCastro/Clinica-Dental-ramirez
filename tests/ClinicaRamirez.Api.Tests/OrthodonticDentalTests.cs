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

public sealed class OrthodonticDentalTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private sealed record Subject(HttpClient Client, Guid PatientId, Guid DoctorId, Guid UserId, Guid AppointmentId);
    private static string Url(Subject s) => $"/api/doctor/me/patients/{s.PatientId}/orthodontics/dental-analysis";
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

    private static Dictionary<string, object?> Input(int? revision=null) => new() {
        ["expectedRevision"]=revision,["toothWidths"]=Array.Empty<object>(),["arches"]=Array.Empty<object>(),["radiographs"]=Array.Empty<object>(),["referrals"]=Array.Empty<object>()
    };
    private async Task<OrthodonticDentalRecord> Save(Subject s,Dictionary<string,object?> input) {
        var response=await s.Client.PutAsJsonAsync(Url(s),input);
        Assert.True(response.IsSuccessStatusCode,$"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<OrthodonticDentalRecord>())!;
    }
    [Fact] public async Task FieldsReloadRemoveChildrenAndPreservePreviousVersions() {
        var s=await Setup();var input=Input();
        input["toothWidths"]=new[]{new{fdiCode=11,widthMm=8.12m},new{fdiCode=41,widthMm=5.21m}};
        input["arches"]=new[]{new{arch="UPPER",availableSpaceMm=93m,diagnosis="MILD_CROWDING"}};
        input["boltonAnteriorDiagnosis"]="LOWER_EXCESS";input["boltonTotalDiagnosis"]="NORMAL";
        input["upperArchShape"]="OVOID";input["lowerArchShape"]="SQUARE";input["archHeight"]="CONTRACTED";input["archWidth"]="ANCHOR_FLAT";
        input["overbiteMm"]=3m;input["overjetMm"]=-2m;input["dentalAlignment"]="MILD_CROWDING";input["angleClass"]="CLASS_II";input["angleDivision"]="DIV_1";
        input["speeCurve"]="MODERATE";input["posteriorCrossbite"]=true;input["crossbiteType"]="UNILATERAL";input["crossbiteLeft"]=true;input["crossbiteRight"]=false;
        input["intermolarDistanceMm"]=53m;input["intercanineDistanceMm"]=33.5m;input["radiographicFindings"]="Hallazgos registrados";
        input["referrals"]=new[]{new{code="SURGERY",details=(string?)null},new{code="OTHER",details="Interconsulta específica"}};
        var saved=await Save(s,input);Assert.Equal(1,saved.Revision);Assert.Null(saved.BoltonAnteriorPercent);Assert.Null(saved.Arches.Single().RequiredSpaceMm);
        var reload=(await s.Client.GetFromJsonAsync<OrthodonticDentalContext>(Url(s)))!.Record!;
        Assert.Equal(8.12m,reload.ToothWidths.Single(x=>x.FdiCode==11).WidthMm);Assert.Equal(-2m,reload.OverjetMm);Assert.Equal("DIV_1",reload.AngleDivision);Assert.Equal(33.5m,reload.IntercanineDistanceMm);
        Assert.Equal("Hallazgos registrados",reload.RadiographicFindings);Assert.Equal(2,reload.Referrals.Length);
        var updated=await Save(s,Input(saved.Revision));Assert.Equal(2,updated.Revision);Assert.Empty(updated.ToothWidths);Assert.Empty(updated.Referrals);Assert.Empty(updated.Arches);
        var history=(await s.Client.GetFromJsonAsync<OrthodonticDentalRecord[]>(Url(s)+"/history"))!;Assert.Equal(2,history.Length);Assert.Equal(2,history[1].ToothWidths.Length);Assert.Null(history[0].OverjetMm);
    }
    [Fact] public async Task CalculatesBoltonAndSpaceOnlyForCompleteSets() {
        var s=await Setup();var input=Input();var upper=new[]{16,15,14,13,12,11,21,22,23,24,25,26};var lower=new[]{46,45,44,43,42,41,31,32,33,34,35,36};
        input["toothWidths"]=upper.Select(fdiCode=>new{fdiCode,widthMm=10m}).Concat(lower.Select(fdiCode=>new{fdiCode,widthMm=8m})).ToArray();
        input["arches"]=new[]{new{arch="UPPER",availableSpaceMm=119m,diagnosis=(string?)null},new{arch="LOWER",availableSpaceMm=98m,diagnosis=(string?)null}};
        var saved=await Save(s,input);Assert.Equal(80m,saved.BoltonAnteriorPercent);Assert.Equal(80m,saved.BoltonTotalPercent);
        Assert.Equal(120m,saved.Arches.Single(x=>x.Arch=="UPPER").RequiredSpaceMm);Assert.Equal(-1m,saved.Arches.Single(x=>x.Arch=="UPPER").DiscrepancyMm);Assert.Equal(2m,saved.Arches.Single(x=>x.Arch=="LOWER").DiscrepancyMm);
        input["expectedRevision"]=1;input["toothWidths"]=upper.Where(x=>x!=11).Select(fdiCode=>new{fdiCode,widthMm=10m}).Concat(lower.Select(fdiCode=>new{fdiCode,widthMm=8m})).ToArray();
        saved=await Save(s,input);Assert.Null(saved.BoltonAnteriorPercent);Assert.Null(saved.BoltonTotalPercent);Assert.Null(saved.Arches.Single(x=>x.Arch=="UPPER").RequiredSpaceMm);
    }
    [Fact] public async Task RejectsInvalidMeasurementsChoicesAndDuplicateChildren() {
        var s=await Setup();
        foreach(var input in new[]{
            new Dictionary<string,object?>(Input()){["toothWidths"]=new[]{new{fdiCode=18,widthMm=10m}}},
            new Dictionary<string,object?>(Input()){["toothWidths"]=new[]{new{fdiCode=11,widthMm=0m}}},
            new Dictionary<string,object?>(Input()){["toothWidths"]=new[]{new{fdiCode=11,widthMm=8m},new{fdiCode=11,widthMm=7m}}},
            new Dictionary<string,object?>(Input()){["referrals"]=new object?[]{null}},new Dictionary<string,object?>(Input()){["overbiteMm"]=31m},new Dictionary<string,object?>(Input()){["angleDivision"]="DIV_1"},
            new Dictionary<string,object?>(Input()){["posteriorCrossbite"]=false,["crossbiteLeft"]=true},
            new Dictionary<string,object?>(Input()){["referrals"]=new[]{new{code="INVALID",details=(string?)null}}}
        }) Assert.Equal(HttpStatusCode.BadRequest,(await s.Client.PutAsJsonAsync(Url(s),input)).StatusCode);
        Assert.Null((await s.Client.GetFromJsonAsync<OrthodonticDentalContext>(Url(s)))!.Record);
    }
    [Fact] public async Task ConcurrentWritesCreateOneVersionAndRejectStaleRevision() {
        var s=await Setup();var responses=await Task.WhenAll(s.Client.PutAsJsonAsync(Url(s),Input()),s.Client.PutAsJsonAsync(Url(s),Input()));
        Assert.Single(responses,x=>x.IsSuccessStatusCode);Assert.Single(responses,x=>x.StatusCode==HttpStatusCode.Conflict);
        var history=(await s.Client.GetFromJsonAsync<OrthodonticDentalRecord[]>(Url(s)+"/history"))!;Assert.Single(history);
    }
    [Fact] public async Task ReferencesArePatientScopedAndKindsMustMatch() {
        var s=await Setup();var other=await Setup();Guid imageId;
        using(var scope=f.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();var image=new RadiographStudy{ClinicId=Clinic.SingletonId,PatientProfileId=other.PatientId,UploadedByUserId=other.UserId,StudyType="PANORAMIC",AcquiredOn=new(2026,1,1),Status="READY"};db.Add(image);await db.SaveChangesAsync();imageId=image.Id; }
        var input=Input();input["radiographs"]=new[]{new{kind="PANORAMIC",radiographId=imageId}};Assert.Equal(HttpStatusCode.BadRequest,(await s.Client.PutAsJsonAsync(Url(s),input)).StatusCode);
        using(var scope=f.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();var image=new RadiographStudy{ClinicId=Clinic.SingletonId,PatientProfileId=s.PatientId,UploadedByUserId=s.UserId,StudyType="PANORAMIC",AcquiredOn=new(2026,1,1),Status="READY"};db.Add(image);await db.SaveChangesAsync();imageId=image.Id; }
        input["radiographs"]=new[]{new{kind="PERIAPICAL",radiographId=imageId}};Assert.Equal(HttpStatusCode.BadRequest,(await s.Client.PutAsJsonAsync(Url(s),input)).StatusCode);
        input["radiographs"]=new[]{new{kind="PANORAMIC",radiographId=imageId}};var saved=await Save(s,input);Assert.Equal(imageId,saved.Radiographs.Single().RadiographId);
        var next=await Save(s,Input(saved.Revision));Assert.Empty(next.Radiographs);
        using var finalScope=f.Services.CreateScope();Assert.True(await finalScope.ServiceProvider.GetRequiredService<AppDbContext>().Set<RadiographStudy>().AnyAsync(x=>x.Id==imageId));
    }
    [Fact] public async Task PatientsAndWritePermissionsAreEnforced() {
        var s=await Setup();var other=await Setup();Assert.Equal(HttpStatusCode.NotFound,(await s.Client.GetAsync($"/api/doctor/me/patients/{Guid.NewGuid()}/orthodontics/dental-analysis")).StatusCode);
        using(var scope=f.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();var doctor=await db.DoctorProfiles.SingleAsync(x=>x.Id==s.DoctorId);db.UserRoles.RemoveRange(await db.UserRoles.Where(x=>x.UserId==doctor.UserId).ToArrayAsync());await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.Forbidden,(await s.Client.PutAsJsonAsync(Url(s),Input())).StatusCode);
    }
}