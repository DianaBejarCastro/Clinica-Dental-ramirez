using System.Net;
using System.Net.Http.Json;
using ClinicaRamirez.Api.Domain.Appointments;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.DTOs.DentalCharting;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
namespace ClinicaRamirez.Api.Tests;
public sealed class ToothClinicalTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private sealed record Care(HttpClient Client, Guid Patient, Guid Doctor, Guid User);
    private async Task<Care> Setup(Guid? patientId = null)
    {
        var email = await f.CreateUser();
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(x => x.Email == email);
        var doctor = new DoctorProfile { UserId = user.Id, ProfessionalLicense = Guid.NewGuid().ToString("N").ToUpperInvariant() }; db.Add(doctor);
        db.UserRoles.Add(new() { UserId = user.Id, RoleId = await db.Roles.Where(x => x.Code == "DOCTOR").Select(x => x.Id).SingleAsync() });
        if (!patientId.HasValue)
        {
            var patient = new PatientProfile { User = new User { FirstName = "Paciente", LastName = "Sintético", CanLogin = false,
                DocumentType = "CI", DocumentCountryCode = "BO", DocumentNumber = Guid.NewGuid().ToString("N").ToUpperInvariant() }, BloodType = "UNKNOWN" };
            db.Add(patient); patientId = patient.Id;
            db.UserRoles.Add(new() { User = patient.User, RoleId = await db.Roles.Where(x => x.Code == "PATIENT").Select(x => x.Id).SingleAsync() });
        }
        var center = new Center { ClinicId = Clinic.SingletonId, Code = "TOOTH_" + Guid.NewGuid().ToString("N").ToUpperInvariant(), Name = "Prueba", Address = "Prueba" }; db.Add(center);
        db.DoctorCenters.Add(new() { DoctorId = doctor.Id, CenterId = center.Id });
        db.Add(new Appointment { DoctorId = doctor.Id, PatientId = patientId.Value, CenterId = center.Id,
            SpecialtyId = await db.Specialties.Select(x => x.Id).FirstAsync(), AppointmentDate = new(2026, 1, 10), StartTime = new(9, 0), EndTime = new(9, 30) });
        await db.SaveChangesAsync(); var client = f.Client(); var login = await f.Login(client, email);
        client.DefaultRequestHeaders.Authorization = new("Bearer", login.Body.AccessToken);
        return new(client, patientId.Value, doctor.Id, user.Id);
    }
    private static string Url(Care c, int tooth = 16) => $"/api/doctor/patients/{c.Patient}/odontogram-teeth/{tooth}";
    private static async Task<T> Read<T>(Task<HttpResponseMessage> pending) { var response = await pending; Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}"); return (await response.Content.ReadFromJsonAsync<T>())!; }
    private static Task<OdontogramDetail> Save(Care c, OdontogramDetail? previous, ToothFindingInput[] findings, int tooth = 16) => Read<OdontogramDetail>(c.Client.PutAsJsonAsync(Url(c,tooth),new ToothSaveInput(previous?.Exam.Id,previous?.Exam.Revision,"PERMANENT",findings)));
    private async Task<int> Finding(string code) { using var scope = f.Services.CreateScope(); return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<OdontogramFindingType>().Where(x=>x.Code==code).Select(x=>x.Id).SingleAsync(); }
    [Fact] public async Task SavesEditsAndRemovalsHaveServerAuthorAndImmutableBeforeAfterHistory()
    {
        var c=await Setup(); var type=await Finding("MISSING_TOOTH"); var start=DateTime.UtcNow;
        var first=await Save(c,null,[new(type,[],"Registro inicial")]);
        var second=await Save(c,first,[new(type,[],"Observación editada")]);
        var third=await Save(c,second,[]);
        var history=await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+"/history"));
        Assert.Equal(3,history.Total); Assert.Equal("REMOVED",history.Items[0].Action);
        Assert.Empty(history.Items[0].Findings); Assert.Equal("Observación editada",Assert.Single(history.Items[0].BeforeFindings).Observation);
        Assert.Equal("Registro inicial",Assert.Single(history.Items[2].Findings).Observation);
        Assert.All(history.Items,item=>{ Assert.Equal(c.Doctor,item.DoctorId); Assert.False(string.IsNullOrWhiteSpace(item.DoctorName)); Assert.Equal("RECORDED",item.Source); Assert.InRange(item.RecordedAt,start,DateTime.UtcNow); });
        Assert.Empty(third.Findings);
    }
    [Fact] public async Task UpdatingOneToothPreservesOtherTeethAndExplicitControlRecordsNoChange()
    {
        var c=await Setup(); var type=await Finding("MISSING_TOOTH");
        var first=await Save(c,null,[new(type,[],"Pieza 16")]);
        var second=await Save(c,first,[new(type,[],"Pieza 26")],26);
        Assert.Equal(2,second.Findings.Length);
        var third=await Save(c,second,[new(type,[],"Pieza 16")]);
        Assert.Equal(2,third.Findings.Length);
        var history=await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+"/history"));
        Assert.Equal("NO_CHANGE",history.Items[0].Action); Assert.Equal(2,history.Total);
    }
    [Fact] public async Task LegacyFullDraftUpdatesAreCapturedAndDateFilterUsesBoliviaCalendarDay()
    {
        var c=await Setup(); var type=await Finding("MISSING_TOOTH");var first=await Save(c,null,[new(type,[],null)]);
        var response=await c.Client.PutAsJsonAsync($"/api/doctor/odontograms/{first.Exam.Id}",new OdontogramUpdateRequest(first.Exam.Revision,"PERMANENT",null,[])); Assert.True(response.IsSuccessStatusCode);
        var today=DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(-4)).DateTime);
        var history=await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+$"/history?from={today:yyyy-MM-dd}&to={today:yyyy-MM-dd}"));Assert.Equal(2,history.Total);
        Assert.Equal("REMOVED",history.Items[0].Action);
        var future=today.AddDays(1); Assert.Empty((await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+$"/history?from={future:yyyy-MM-dd}"))).Items);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.Client.GetAsync(Url(c)+$"/history?from={future:yyyy-MM-dd}&to={today:yyyy-MM-dd}")).StatusCode);
    }
    [Fact] public async Task FinalizedExamCreatesNewVersionAndForeignDraftRemainsReadOnly()
    {
        var c=await Setup();var other=await Setup(c.Patient);var type=await Finding("MISSING_TOOTH");var first=await Save(c,null,[new(type,[],null)]);
        var context=await Read<ToothClinicalContext>(other.Client.GetAsync(Url(other)));Assert.False(context.CanRecord);
        Assert.Equal(HttpStatusCode.Forbidden,(await other.Client.PutAsJsonAsync(Url(other),new ToothSaveInput(first.Exam.Id,first.Exam.Revision,"PERMANENT",[]))).StatusCode);
        Assert.True((await c.Client.PostAsJsonAsync($"/api/doctor/odontograms/{first.Exam.Id}/finalize",new ExamRevisionRequest(first.Exam.Revision))).IsSuccessStatusCode);
        var finalized=await Read<OdontogramDetail>(c.Client.GetAsync($"/api/doctor/odontograms/{first.Exam.Id}"));
        var next=await Save(other,finalized,[]);Assert.NotEqual(first.Exam.Id,next.Exam.Id);Assert.Equal("DRAFT",next.Exam.Status);
        Assert.Single((await Read<OdontogramDetail>(c.Client.GetAsync($"/api/doctor/odontograms/{first.Exam.Id}"))).Findings);
        Assert.Equal(other.Doctor,(await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+"/history"))).Items[0].DoctorId);
    }
    [Fact] public async Task ConcurrentUpdatesRejectStaleRevisionWithoutLosingTheWinningChange()
    {
        var c=await Setup();var type=await Finding("MISSING_TOOTH");var first=await Save(c,null,[new(type,[],null)]);
        var input=new ToothSaveInput(first.Exam.Id,first.Exam.Revision,"PERMANENT",[new(type,[],"Concurrente")]);
        var results=await Task.WhenAll(c.Client.PutAsJsonAsync(Url(c),input),c.Client.PutAsJsonAsync(Url(c),input));
        Assert.Single(results,x=>x.StatusCode==HttpStatusCode.OK);Assert.Single(results,x=>x.StatusCode==HttpStatusCode.Conflict);
        Assert.Equal(2,(await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+"/history"))).Total);
    }
    [Fact] public async Task InvalidAndUnrelatedPatientsAreRejectedWithoutHistoryWrites()
    {
        var c=await Setup();Assert.Equal(HttpStatusCode.NotFound,(await c.Client.GetAsync($"/api/doctor/patients/{Guid.NewGuid()}/odontogram-teeth/16/history")).StatusCode);
        var invalid=new ToothSaveInput(null,null,"PERMANENT",[new(999999,[],null)]);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.Client.PutAsJsonAsync(Url(c),invalid)).StatusCode);
        Assert.Empty((await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+"/history"))).Items);
        using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();(await db.PatientProfiles.SingleAsync(x=>x.Id==c.Patient)).IsActive=false;await db.SaveChangesAsync();
        Assert.False((await Read<ToothClinicalContext>(c.Client.GetAsync(Url(c)))).CanRecord);
        Assert.Equal(HttpStatusCode.Conflict,(await c.Client.PutAsJsonAsync(Url(c),new ToothSaveInput(null,null,"PERMANENT",[]))).StatusCode);
    }
    [Fact] public async Task UpdatePermissionDoesNotGrantCreationOrVersioning()
    {
        var owner = await Setup(); var empty = await Setup(); var type = await Finding("MISSING_TOOTH");
        var draft = await Save(owner,null,[new(type,[],null)]);
        using var scope = f.Services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var grant=await db.RolePermissions.Include(x=>x.Role).Include(x=>x.Permission)
            .SingleAsync(x=>x.Role.Code=="DOCTOR" && x.Permission.Code=="clinical_history.create");
        db.Remove(grant); await db.SaveChangesAsync();
        try
        {
            Assert.False((await Read<ToothClinicalContext>(empty.Client.GetAsync(Url(empty)))).CanRecord);
            Assert.Equal(HttpStatusCode.Forbidden,(await empty.Client.PutAsJsonAsync(Url(empty),new ToothSaveInput(null,null,"PERMANENT",[]))).StatusCode);
            var updated=await Save(owner,draft,[new(type,[],"Edición autorizada")]);
            Assert.True((await owner.Client.PostAsJsonAsync($"/api/doctor/odontograms/{updated.Exam.Id}/finalize",new ExamRevisionRequest(updated.Exam.Revision))).IsSuccessStatusCode);
            var finalized=await Read<OdontogramDetail>(owner.Client.GetAsync($"/api/doctor/odontograms/{updated.Exam.Id}"));
            Assert.False((await Read<ToothClinicalContext>(owner.Client.GetAsync(Url(owner)))).CanRecord);
            Assert.Equal(HttpStatusCode.Forbidden,(await owner.Client.PutAsJsonAsync(Url(owner),new ToothSaveInput(finalized.Exam.Id,finalized.Exam.Revision,"PERMANENT",[]))).StatusCode);
        }
        finally { db.Add(grant); await db.SaveChangesAsync(); }
    }

    private static string BatchUrl(Care c) => $"/api/doctor/patients/{c.Patient}/odontogram-teeth";
    [Fact] public async Task BatchIsAtomicAndRetainsUnselectedMetadataWithServerHistory()
    {
        var c = await Setup(); var type = await Finding("CROWN_ADAPTED");
        var first = await Save(c, null, [new(type, [], "Antes", "EXISTING", "Cer?mica|Azul", "SATISFACTORY")]);
        var invalid = new ToothBatchSaveInput(first.Exam.Id, first.Exam.Revision, "PERMANENT",
            [new(16, [new(type, [], "No debe persistir")]), new(26, [new(999999, [], null)])]);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Client.PutAsJsonAsync(BatchUrl(c), invalid)).StatusCode);
        var unchanged = await Read<ToothClinicalContext>(c.Client.GetAsync(Url(c)));
        Assert.Equal(first.Exam.Revision, unchanged.Detail!.Exam.Revision);
        Assert.Equal("Cer?mica|Azul", Assert.Single(unchanged.Detail.Findings).Material);
        Assert.Single((await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+"/history"))).Items);
        var batch = new ToothBatchSaveInput(first.Exam.Id, first.Exam.Revision, "PERMANENT",
            [new(26, [new(type, [], "Plan", "PLANNED", "Zirconio", "IN_PROGRESS")]), new(36, [])]);
        var result = await Read<OdontogramDetail>(c.Client.PutAsJsonAsync(BatchUrl(c), batch));
        Assert.Equal(first.Exam.Revision+1, result.Exam.Revision);
        Assert.Equal("Cer?mica|Azul", result.Findings.Single(x=>x.DentalToothId==16).Material);
        var history = await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c,26)+"/history"));
        var record = Assert.Single(history.Items); Assert.Equal(c.Doctor, record.DoctorId);
        Assert.Equal("PLANNED", Assert.Single(record.Findings).TreatmentStage);
        var control = Assert.Single((await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c,36)+"/history"))).Items);
        Assert.Equal("NO_CHANGE", control.Action); Assert.Equal(record.RecordedAt, control.RecordedAt);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Client.PutAsJsonAsync(BatchUrl(c), batch)).StatusCode);
    }
    [Fact] public async Task MetadataSurvivesFullUpdateVersionAndBeforeAfterHistory()
    {
        var c=await Setup(); var type=await Finding("CROWN_ADAPTED");
        var first=await Save(c,null,[new(type,[],"Original","EXISTING","Metal","DEFECTIVE")]);
        var update=new OdontogramUpdateRequest(first.Exam.Revision,"PERMANENT",null,
            [new(16,type,[],"Cambio","PLANNED","Zirconio","IN_PROGRESS")]);
        Assert.True((await c.Client.PutAsJsonAsync($"/api/doctor/odontograms/{first.Exam.Id}",update)).IsSuccessStatusCode);
        var updated=await Read<OdontogramDetail>(c.Client.GetAsync($"/api/doctor/odontograms/{first.Exam.Id}"));
        var history=await Read<ToothHistoryPage>(c.Client.GetAsync(Url(c)+"/history"));
        Assert.Equal("Metal",Assert.Single(history.Items[0].BeforeFindings).Material);
        Assert.Equal("Zirconio",Assert.Single(history.Items[0].Findings).Material);
        Assert.True((await c.Client.PostAsJsonAsync($"/api/doctor/odontograms/{first.Exam.Id}/finalize",new ExamRevisionRequest(updated.Exam.Revision))).IsSuccessStatusCode);
        var finalized=await Read<OdontogramDetail>(c.Client.GetAsync($"/api/doctor/odontograms/{first.Exam.Id}"));
        var version=await Save(c,finalized,[],26);
        Assert.Equal("PLANNED",Assert.Single(version.Findings).TreatmentStage);
        Assert.Equal("IN_PROGRESS",Assert.Single(version.Findings).ClinicalStatus);
        Assert.True((await c.Client.PostAsJsonAsync($"/api/doctor/odontograms/{version.Exam.Id}/finalize",new ExamRevisionRequest(version.Exam.Revision))).IsSuccessStatusCode);
        var explicitVersion=await Read<OdontogramDetail>(c.Client.PostAsJsonAsync($"/api/doctor/odontograms/{version.Exam.Id}/new-version",new ExamVersionRequest(DateTimeOffset.UtcNow,null)));
        Assert.Equal("Zirconio",Assert.Single(explicitVersion.Findings).Material);
    }
    [Fact] public async Task BatchRejectsInvalidMetadataAndDuplicateSelections()
    {
        var c=await Setup();var type=await Finding("MISSING_TOOTH");
        foreach(var finding in new ToothFindingInput[] {new(type,[],null,"PLANNED"),new(type,[],null,null,new string('x',201)),new(type,[],null,null,null,"INVALID")})
            Assert.Equal(HttpStatusCode.BadRequest,(await c.Client.PutAsJsonAsync(BatchUrl(c),new ToothBatchSaveInput(null,null,"PERMANENT",[new(16,[finding])]))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await c.Client.PutAsJsonAsync(BatchUrl(c),new ToothBatchSaveInput(null,null,"PERMANENT",[new(16,[]),new(16,[])]))).StatusCode);
        Assert.Null((await Read<ToothClinicalContext>(c.Client.GetAsync(Url(c)))).Detail);
    }

    [Fact] public async Task BatchConcurrentRequestsAndForeignDraftCannotOverwriteWinner()
    {
        var c=await Setup(); var other=await Setup(c.Patient); var type=await Finding("MISSING_TOOTH");
        var first=await Save(c,null,[new(type,[],null)]);
        var input=new ToothBatchSaveInput(first.Exam.Id,first.Exam.Revision,"PERMANENT",[new(16,[]),new(26,[new(type,[],"Actualizado")])]);
        Assert.Equal(HttpStatusCode.Forbidden,(await other.Client.PutAsJsonAsync(BatchUrl(other),input)).StatusCode);
        var results=await Task.WhenAll(c.Client.PutAsJsonAsync(BatchUrl(c),input),c.Client.PutAsJsonAsync(BatchUrl(c),input));
        Assert.Single(results,x=>x.StatusCode==HttpStatusCode.OK);Assert.Single(results,x=>x.StatusCode==HttpStatusCode.Conflict);
        var context=await Read<ToothClinicalContext>(c.Client.GetAsync(Url(c)));
        Assert.Equal(first.Exam.Revision+1,context.Detail!.Exam.Revision);
        Assert.Equal(26,Assert.Single(context.Detail.Findings).DentalToothId);
    }
}
