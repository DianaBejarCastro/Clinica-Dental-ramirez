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
public sealed class PatientTreatmentBillingTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private sealed record Subject(HttpClient Client, Guid PatientId, Guid DoctorId, Guid UserId, Guid PlanId, Guid AccountId);
    private static string Url(Subject s) => $"/api/doctor/me/patients/{s.PatientId}/plans-payments";
    private async Task<Subject> Setup(bool accepted = true)
    {
        var email = await f.CreateUser(); using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(x => x.Email == email);
        var doctor = new DoctorProfile { UserId = user.Id, ProfessionalLicense = Guid.NewGuid().ToString("N").ToUpperInvariant() }; db.Add(doctor);
        db.UserRoles.Add(new() { UserId = user.Id, RoleId = await db.Roles.Where(x => x.Code == "DOCTOR").Select(x => x.Id).SingleAsync() });
        var patient = new PatientProfile { User = new User { FirstName = "Paciente", LastName = "Prueba", CanLogin = false, Email = Guid.NewGuid()+"@billing.example" }, BloodType = "UNKNOWN" }; db.Add(patient);
        var center = new Center { ClinicId = Clinic.SingletonId, Code = "BILL_"+Guid.NewGuid().ToString("N")[..12].ToUpperInvariant(), Name = "Prueba", Address = "Prueba" }; db.Add(center); db.DoctorCenters.Add(new(){DoctorId=doctor.Id,CenterId=center.Id});
        db.Appointments.Add(new(){DoctorId=doctor.Id,PatientId=patient.Id,CenterId=center.Id,SpecialtyId=await db.Specialties.Select(x=>x.Id).FirstAsync(),AppointmentDate=new DateOnly(2026,1,10),StartTime=new TimeOnly(9,0),EndTime=new TimeOnly(9,30)});
        var episode = new TreatmentEpisode { PatientProfileId=patient.Id,PrimaryDoctorProfileId=doctor.Id,Title="Tratamiento" }; db.Add(episode);
        var plan = new TreatmentPlan { TreatmentEpisodeId=episode.Id,Title="Plan de prueba",Status=accepted?"ACCEPTED":"DRAFT",AcceptedAt=accepted?DateTime.UtcNow:null }; db.Add(plan);
        var account = new TreatmentFinancialAccount { TreatmentPlanId=plan.Id,AgreedTotal=1000 }; if(accepted)db.Add(account);
        await db.SaveChangesAsync(); var client=f.Client(); var login=await f.Login(client,email); client.DefaultRequestHeaders.Authorization=new("Bearer",login.Body.AccessToken);
        return new(client,patient.Id,doctor.Id,user.Id,plan.Id,account.Id);
    }
    private static PatientTreatmentBillingInput Metadata(int? revision=null, params PatientTreatmentInstallmentInput[] installments) => new(revision,new DateOnly(2026,1,10),"Diagnóstico",false,"Plan registrado","Profesional",null,installments);
    private static PatientTreatmentPaymentInput Payment(decimal amount, Guid? key=null) => new(key??Guid.NewGuid(),amount,"Efectivo",null,null,"Paciente",null);
    private async Task<PatientTreatmentBillingPlan> Get(Subject s) => Assert.Single((await s.Client.GetFromJsonAsync<PatientTreatmentBillingContext>(Url(s)))!.Plans);
    private async Task<PatientTreatmentBillingPlan> Save(Subject s, PatientTreatmentBillingInput input)
    {
        var r=await s.Client.PutAsJsonAsync(Url(s)+"/"+s.PlanId,input); Assert.True(r.IsSuccessStatusCode,$"{r.StatusCode}: {await r.Content.ReadAsStringAsync()}"); return (await r.Content.ReadFromJsonAsync<PatientTreatmentBillingPlan>())!;
    }
    private async Task<PatientTreatmentPaymentResult> Pay(Subject s, PatientTreatmentPaymentInput input)
    {
        var r=await s.Client.PostAsJsonAsync(Url(s)+"/"+s.PlanId+"/payments",input); Assert.True(r.IsSuccessStatusCode,$"{r.StatusCode}: {await r.Content.ReadAsStringAsync()}"); return (await r.Content.ReadFromJsonAsync<PatientTreatmentPaymentResult>())!;
    }
    [Fact] public async Task MetadataAndScheduleReloadAndPreserveEarlierVersions()
    {
        var s=await Setup(); var first=await Save(s,Metadata(null,new PatientTreatmentInstallmentInput(1,400,new DateOnly(2026,2,1)),new PatientTreatmentInstallmentInput(2,600,new DateOnly(2026,3,1))));
        Assert.Equal(1,first.Metadata!.Revision); Assert.Equal(1000,first.Finance!.Total); Assert.Equal(0,first.Finance.Paid);
        var updated=await Save(s,Metadata(1)); Assert.Empty(updated.Metadata!.Installments);
        var history=await s.Client.GetFromJsonAsync<PatientTreatmentBillingMetadata[]>(Url(s)+"/"+s.PlanId+"/history");
        Assert.Equal(2,history!.Length); Assert.Equal(2,history[1].Installments.Length); Assert.Empty(history[0].Installments);
        Assert.Equal("Diagnóstico",(await Get(s)).Metadata!.Diagnosis);
    }
    [Fact] public async Task PaymentRetryIsIdempotentAndChangedPayloadConflicts()
    {
        var s=await Setup(); var input=Payment(300); var first=await Pay(s,input); var second=await Pay(s,input);
        Assert.Equal(first.Payment.Id,second.Payment.Id); Assert.Equal(300,second.Plan.Finance!.Paid);
        Assert.Equal(HttpStatusCode.Conflict,(await s.Client.PostAsJsonAsync(Url(s)+"/"+s.PlanId+"/payments",input with { Amount=301 })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await s.Client.PostAsJsonAsync(Url(s)+"/"+s.PlanId+"/payments",input with { SignatureName="Otra firma" })).StatusCode);
        using var scope=f.Services.CreateScope(); var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Single(await db.Set<TreatmentPayment>().Where(x=>x.FinancialAccountId==s.AccountId).ToArrayAsync());
        Assert.Single(await db.Set<TreatmentPaymentSignature>().Where(x=>x.TreatmentPaymentId==first.Payment.Id).ToArrayAsync());
    }
    [Fact] public async Task ConcurrentPaymentsCannotOverpayOrDuplicateTheLedger()
    {
        var s=await Setup(); var results=await Task.WhenAll(s.Client.PostAsJsonAsync(Url(s)+"/"+s.PlanId+"/payments",Payment(600)),s.Client.PostAsJsonAsync(Url(s)+"/"+s.PlanId+"/payments",Payment(600)));
        Assert.Single(results,r=>r.IsSuccessStatusCode); Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
        Assert.Equal(600,(await Get(s)).Finance!.Paid); Assert.Equal(400,(await Get(s)).Finance!.Pending);
    }
    [Fact] public async Task CorrectedLedgerDrivesInstallmentAllocationWithoutModifyingPayments()
    {
        var s=await Setup(); await Save(s,Metadata(null,new PatientTreatmentInstallmentInput(1,400,new DateOnly(2026,2,1)),new PatientTreatmentInstallmentInput(2,600,new DateOnly(2026,3,1)))); var paid=await Pay(s,Payment(600));
        using(var scope=f.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<AppDbContext>(); db.Add(new FinancialCorrection{FinancialAccountId=s.AccountId,TreatmentPaymentId=paid.Payment.Id,DoctorProfileId=s.DoctorId,IdempotencyKey=Guid.NewGuid(),PreviousAmount=600,CorrectedAmount=300,Reason="Corrección de prueba"}); await db.SaveChangesAsync(); }
        var plan=await Get(s); Assert.Equal(300,plan.Finance!.Paid); Assert.Equal(700,plan.Finance.Pending); Assert.Equal(300,plan.Finance.Installments[0].PaidAmount); Assert.Equal(0,plan.Finance.Installments[1].PaidAmount);
        Assert.Equal(600,Assert.Single(plan.Finance.Payments).Amount); Assert.Equal(300,plan.Finance.Payments[0].EffectiveAmount);
    }
    [Fact] public async Task InvalidSchedulesAndStaleRevisionAreRejectedWithoutPartialWrites()
    {
        var s=await Setup(); var first=await Save(s,Metadata());
        foreach(var input in new[]{Metadata(1,new PatientTreatmentInstallmentInput(1,999,new DateOnly(2026,2,1))),Metadata(1,new PatientTreatmentInstallmentInput(2,1000,new DateOnly(2026,2,1))),Metadata(1,new PatientTreatmentInstallmentInput(1,-1,new DateOnly(2026,2,1))),Metadata(1,new PatientTreatmentInstallmentInput(1,1000.001m,new DateOnly(2026,2,1)))})
            Assert.Equal(HttpStatusCode.BadRequest,(await s.Client.PutAsJsonAsync(Url(s)+"/"+s.PlanId,input)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await s.Client.PutAsJsonAsync(Url(s)+"/"+s.PlanId,Metadata())).StatusCode);
        Assert.Equal(1,(await Get(s)).Metadata!.Revision);
    }
    [Fact] public async Task FinancePermissionRedactsAllAmountsAndCannotWritePayments()
    {
        var s=await Setup(); await Save(s,Metadata(null,new PatientTreatmentInstallmentInput(1,1000,new DateOnly(2026,2,1))));
        Guid roleId; Guid[] permissionIds;
        using(var scope=f.Services.CreateScope()) { var db=scope.ServiceProvider.GetRequiredService<AppDbContext>(); roleId=await db.Roles.Where(r=>r.Code=="DOCTOR").Select(r=>r.Id).SingleAsync(); var grants=await db.RolePermissions.Where(r=>r.RoleId==roleId&&new[]{"payments.view","payments.create"}.Contains(r.Permission.Code)).ToArrayAsync(); permissionIds=grants.Select(g=>g.PermissionId).ToArray(); db.RolePermissions.RemoveRange(grants);await db.SaveChangesAsync(); }
        try {
            var plan=await Get(s);Assert.Null(plan.Finance);Assert.Empty(plan.Metadata!.Installments);
            Assert.Equal(HttpStatusCode.Forbidden,(await s.Client.PostAsJsonAsync(Url(s)+"/"+s.PlanId+"/payments",Payment(1))).StatusCode);
        } finally { using var scope=f.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();foreach(var permission in permissionIds)db.RolePermissions.Add(new(){RoleId=roleId,PermissionId=permission});await db.SaveChangesAsync(); }
    }
    [Fact] public async Task PlanAndPatientScopeAndUnacceptedAccountsAreEnforced()
    {
        var s=await Setup();var other=await Setup();
        Assert.Equal(HttpStatusCode.NotFound,(await s.Client.PutAsJsonAsync(Url(s)+"/"+other.PlanId,Metadata())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await other.Client.PutAsJsonAsync(Url(s)+"/"+s.PlanId,Metadata())).StatusCode);
        var draft=await Setup(false);Assert.Null((await Get(draft)).Finance);
        Assert.Equal(HttpStatusCode.Conflict,(await draft.Client.PostAsJsonAsync(Url(draft)+"/"+draft.PlanId+"/payments",Payment(1))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await draft.Client.PutAsJsonAsync(Url(draft)+"/"+draft.PlanId,Metadata(null,new PatientTreatmentInstallmentInput(1,1000,new DateOnly(2026,2,1))))).StatusCode);
    }
}
