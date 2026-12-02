using System.Net;
using System.Net.Http.Json;
using ClinicaRamirez.Api.Domain.Appointments;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.Domain.Patients;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.DTOs.DentalCharting;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace ClinicaRamirez.Api.Tests;

public sealed class PatientConsultationTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private sealed record Care(HttpClient Client, Guid Patient, Guid Doctor, Guid User, Guid Center, Guid Specialty);
    private async Task<Care> Setup(Guid? sharedPatient = null)
    {
        var email = await f.CreateUser(); using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(x => x.Email == email);
        var doctor = new DoctorProfile { UserId = user.Id, ProfessionalLicense = Guid.NewGuid().ToString("N").ToUpperInvariant() };
        db.Add(doctor); db.UserRoles.Add(new() { UserId = user.Id, RoleId = await db.Roles.Where(x => x.Code == "DOCTOR").Select(x => x.Id).SingleAsync() });
        if (!sharedPatient.HasValue) {
            var patient = new PatientProfile { User = new User { FirstName = "Paciente", LastName = "Consulta", CanLogin = false,
                DocumentType = "CI", DocumentCountryCode = "BO", DocumentNumber = Guid.NewGuid().ToString("N").ToUpperInvariant() }, BloodType = "UNKNOWN" };
            db.Add(patient); sharedPatient = patient.Id;
        }
        var center = new Center { ClinicId = Clinic.SingletonId, Code = "CONS_" + Guid.NewGuid().ToString("N").ToUpperInvariant(), Name = "Consulta", Address = "Consulta" };
        var specialty = await db.Specialties.Where(s => s.IsActive).Select(s => s.Id).FirstAsync();
        db.Add(center); db.DoctorCenters.Add(new() { DoctorId = doctor.Id, CenterId = center.Id });
        db.DoctorSpecialties.Add(new() { DoctorId = doctor.Id, SpecialtyId = specialty });
        db.Add(new Appointment { DoctorId = doctor.Id, PatientId = sharedPatient.Value, CenterId = center.Id, SpecialtyId = specialty,
            AppointmentDate = new(2026, 1, 1), StartTime = new(9, 0), EndTime = new(9, 30) });
        await db.SaveChangesAsync(); var client = f.Client(); var login = await f.Login(client, email);
        client.DefaultRequestHeaders.Authorization = new("Bearer", login.Body.AccessToken);
        return new(client, sharedPatient.Value, doctor.Id, user.Id, center.Id, specialty);
    }
    private static string Url(Care c) => $"/api/doctor/me/patients/{c.Patient}/consultations";
    private static PatientConsultationCreateInput Input(Care c, Guid? key = null) => new(c.Center, c.Specialty, "CONTROL", "Revisión general", new(2026, 2, 2), new(9, 15),
        [new(null, "Restauración", "Atención restauradora"), new(null, "Ortodoncia", "Seguimiento ortodóntico")], 0, key ?? Guid.NewGuid());
    private static async Task<PatientConsultationContext> Read(Task<HttpResponseMessage> pending)
    {
        var response = await pending; Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<PatientConsultationContext>())!;
    }
    private static Task<PatientConsultationContext> Create(Care c, PatientConsultationCreateInput? input = null) => Read(c.Client.PostAsJsonAsync(Url(c), input ?? Input(c)));
    private static void Headers(Care c, PatientConsultationContext context)
    {
        foreach (var name in new[] { "X-Consultation-Id", "X-Active-Encounter-Id", "X-Consultation-Revision" }) c.Client.DefaultRequestHeaders.Remove(name);
        c.Client.DefaultRequestHeaders.Add("X-Consultation-Id", context.Id.ToString());
        c.Client.DefaultRequestHeaders.Add("X-Active-Encounter-Id", context.ActiveEncounterId!.ToString());
        c.Client.DefaultRequestHeaders.Add("X-Consultation-Revision", context.Revision.ToString());
    }
    [Fact] public async Task CreatesMultipleTreatmentsWithoutFakeAppointmentsAndReplaysIdempotently()
    {
        var c = await Setup(); var input = Input(c); var before = DateTime.UtcNow;
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>(); var appointments = await db.Appointments.CountAsync();
        var first = await Create(c, input); var replay = await Create(c, input);
        Assert.Equal(first.Id, replay.Id); Assert.Equal(2, first.Treatments.Length); Assert.Equal("OPEN", first.Status);
        Assert.Equal(new DateTime(2026, 2, 2, 13, 15, 0, DateTimeKind.Utc), first.ClinicalAt);
        Assert.InRange(first.StartedAt, before, DateTime.UtcNow); Assert.Equal(c.Doctor, first.DoctorId);
        Assert.Equal(appointments, await db.Appointments.CountAsync());
        var children = await db.Set<ClinicalEncounter>().Where(e => e.PatientConsultationId == first.Id).ToArrayAsync();
        Assert.All(children, e => { Assert.Null(e.AppointmentId); Assert.Null(e.MedicalHistoryReviewId); });
        Assert.Equal(2, await db.Set<SoapNote>().CountAsync(n => children.Select(e => e.Id).Contains(n.ClinicalEncounterId)));
        var summary = await c.Client.GetFromJsonAsync<PatientSummary>($"/api/doctor/me/patients/{c.Patient}/summary");
        Assert.Equal(1, summary!.ConsultationCount); var row = Assert.Single(summary.Consultations);
        Assert.Equal(first.Id, row.Id); Assert.Equal("Revisión general", row.Reason);
        Assert.Equal(0, await db.Set<TreatmentAnamnesis>().CountAsync(n => children.Select(e => e.TreatmentEpisodeId).Contains(n.TreatmentEpisodeId)));
        var active = await Read(c.Client.GetAsync(Url(c) + "/active")); Assert.Equal(first.Id, active.Id);
        var options = await c.Client.GetFromJsonAsync<PatientConsultationOptions>(Url(c) + "/options");
        Assert.Equal(c.Doctor, options!.Doctor.Id); Assert.Contains(options.Centers, x => x.Id == c.Center); Assert.Equal(first.Id, options.ActiveSession!.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Client.PostAsJsonAsync(Url(c), Input(c))).StatusCode);
    }
    [Fact] public async Task SoapStaysWithItsTreatmentAndStaleActiveContextCannotWrite()
    {
        var c = await Setup(); var context = await Create(c); Headers(c, context); var firstEncounter = context.ActiveEncounterId!.Value;
        var saved = await Read(c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/soap", new ConsultationSoapInput(firstEncounter, context.Revision, "Paciente refiere molestias", "Exploración", "Diagnóstico", "Seguimiento", 0)));
        Assert.Equal(1, saved.ActiveSoap!.Revision);
        var second = context.Treatments.Single(t => t.EncounterId != firstEncounter);
        var selected = await Read(c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/active-treatment", new ConsultationSelectTreatmentInput(second.EncounterId, context.Revision)));
        Assert.Equal("", selected.ActiveSoap!.Subjective);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/soap", new ConsultationSoapInput(firstEncounter, context.Revision, "Incorrecto", "", "", "", 1))).StatusCode);
        Headers(c, selected);
        var secondSaved = await Read(c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/soap", new ConsultationSoapInput(second.EncounterId, selected.Revision, "Ortodoncia", "", "", "", 0)));
        var returned = await Read(c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/active-treatment", new ConsultationSelectTreatmentInput(firstEncounter, selected.Revision)));
        Assert.Equal("Paciente refiere molestias", returned.ActiveSoap!.Subjective);
        Assert.Equal(1, returned.ActiveSoap.Revision);
    }
    [Fact] public async Task CompletingConsultationPreservesUnsignedSoapAndOpenEpisodesAndSealsCharts()
    {
        var c = await Setup(); var context = await Create(c); Headers(c, context);
        await Read(c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/soap", new ConsultationSoapInput(context.ActiveEncounterId!.Value, 0, "Borrador", "", "", "", 0)));
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var chart = new OdontogramExam { PatientProfileId = c.Patient, ClinicalEncounterId = context.ActiveEncounterId, CreatedByDoctorProfileId = c.Doctor, ClinicalDate = DateTime.UtcNow };
        db.Add(chart); await db.SaveChangesAsync();
        var completed = await Read(c.Client.PostAsJsonAsync(Url(c) + $"/{context.Id}/complete", new ConsultationRevisionInput(context.Revision)));
        Assert.Equal("COMPLETED", completed.Status); Assert.NotNull(completed.EndedAt); Assert.Equal("DRAFT", completed.ActiveSoap!.Status); Assert.Null(completed.ActiveSoap.SignedAt);
        Assert.All(await db.Set<ClinicalEncounter>().Where(x => x.PatientConsultationId == context.Id).ToArrayAsync(), e => Assert.Equal("COMPLETED", e.Status));
        Assert.All(await db.Set<TreatmentEpisode>().Where(x => x.PatientProfileId == c.Patient).ToArrayAsync(), e => Assert.Equal("OPEN", e.Status));
        await db.Entry(chart).ReloadAsync(); Assert.Equal("FINALIZED", chart.Status); Assert.Equal(c.Doctor, chart.FinalizedByDoctorProfileId);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Client.PostAsJsonAsync(Url(c) + $"/{context.Id}/complete", new ConsultationRevisionInput(completed.Revision))).StatusCode);
    }
    [Fact] public async Task ExistingEpisodeCanBeReusedWithoutOverwritingAndInvalidBatchRollsBack()
    {
        var c = await Setup(); var first = await Create(c); Headers(c, first);
        await Read(c.Client.PostAsJsonAsync(Url(c) + $"/{first.Id}/complete", new ConsultationRevisionInput(first.Revision)));
        c.Client.DefaultRequestHeaders.Remove("X-Consultation-Id"); c.Client.DefaultRequestHeaders.Remove("X-Active-Encounter-Id"); c.Client.DefaultRequestHeaders.Remove("X-Consultation-Revision");
        var existing = first.Treatments[0];
        var input = Input(c) with { Treatments = [new(existing.EpisodeId, null, null)] };
        var next = await Create(c, input); Assert.Equal(existing.EpisodeId, Assert.Single(next.Treatments).EpisodeId);
        Assert.Equal(existing.Description, next.Treatments[0].Description);
        Headers(c, next);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Client.PostAsJsonAsync(Url(c) + $"/{next.Id}/treatments", new ConsultationAddTreatmentInput(existing.EpisodeId, null, null, next.Revision))).StatusCode);
        var other = await Setup(); using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var bad = Input(other) with { Treatments = [new(null, "Debe revertirse", null), new(Guid.NewGuid(), null, null)] };
        Assert.Equal(HttpStatusCode.NotFound, (await other.Client.PostAsJsonAsync(Url(other), bad)).StatusCode);
        Assert.False(await db.Set<PatientConsultation>().AnyAsync(x => x.PatientProfileId == other.Patient));
        Assert.False(await db.Set<TreatmentEpisode>().AnyAsync(x => x.PatientProfileId == other.Patient));
    }
    [Fact] public async Task OwnershipAssignmentsPermissionAndSignedNoteImmutabilityAreEnforced()
    {
        var c = await Setup(); var context = await Create(c); var other = await Setup(c.Patient);
        Assert.Equal(HttpStatusCode.NotFound, (await other.Client.GetAsync(Url(other) + $"/{context.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await other.Client.PostAsJsonAsync(Url(other), Input(other) with { CenterId = c.Center })).StatusCode);
        using var anonymous = f.Client(); Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Url(c) + "/active")).StatusCode);
        Headers(c, context);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/soap", new ConsultationSoapInput(context.ActiveEncounterId!.Value, 0, "", "", "", "", 0, true))).StatusCode);
        var signed = await Read(c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/soap", new ConsultationSoapInput(context.ActiveEncounterId.Value, 0, "S", "O", "A", "P", 0, true)));
        Assert.Equal(c.User, signed.ActiveSoap!.SignedByUserId); Assert.Equal("SIGNED", signed.ActiveSoap.Status);
        Assert.Equal(HttpStatusCode.Conflict, (await c.Client.PutAsJsonAsync(Url(c) + $"/{context.Id}/soap", new ConsultationSoapInput(context.ActiveEncounterId.Value, 0, "Alteración", "", "", "", 1))).StatusCode);
        await Read(c.Client.PostAsJsonAsync(Url(c) + $"/{context.Id}/soap/addenda", new ConsultationAddendumInput(context.ActiveEncounterId.Value, 0, "Aclaración", "Adenda inmutable")));
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Single(await db.Set<SoapAddendum>().Where(x => x.OriginalEntryId == signed.ActiveSoap.Id && x.CreatedByUserId == c.User).ToArrayAsync());
    }
    [Fact] public async Task DatabaseRejectsActiveChildFromAnotherConsultation()
    {
        var firstCare = await Setup(); var secondCare = await Setup();
        var first = await Create(firstCare); var second = await Create(secondCare);
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var failure = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE \"PatientConsultations\" SET \"ActiveEncounterId\" = {second.ActiveEncounterId} WHERE \"Id\" = {first.Id}"));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, failure.SqlState);
        Assert.Equal("FK_PatientConsultations_ActiveEncounter_SameConsultation", failure.ConstraintName);
        await transaction.RollbackAsync();
        var preserved = await Read(firstCare.Client.GetAsync(Url(firstCare) + $"/{first.Id}"));
        Assert.Equal(first.ActiveEncounterId, preserved.ActiveEncounterId);
    }
    [Fact] public async Task DentalChangesFollowActiveTreatmentAndKeepHistoryAuthorAfterCompletion()
    {
        var c = await Setup(); var session = await Create(c); Headers(c, session);
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var type = await db.Set<OdontogramFindingType>().Where(x => x.Code == "MISSING_TOOTH").Select(x => x.Id).SingleAsync();
        var path = $"/api/doctor/patients/{c.Patient}/odontogram-teeth";
        async Task<OdontogramDetail> Save(OdontogramDetail? prior, string observation) {
            var response = await c.Client.PutAsJsonAsync(path, new ToothBatchSaveInput(prior?.Exam.Id, prior?.Exam.Revision, "PERMANENT", [new(16, [new(type, [], observation)])]));
            Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
            return (await response.Content.ReadFromJsonAsync<OdontogramDetail>())!;
        }
        var first = await Save(null, "Tratamiento A"); Assert.Equal(session.ActiveEncounterId, first.Exam.ClinicalEncounterId);
        var secondEncounter = session.Treatments.Single(t => t.EncounterId != session.ActiveEncounterId).EncounterId;
        var selected = await Read(c.Client.PutAsJsonAsync(Url(c) + $"/{session.Id}/active-treatment", new ConsultationSelectTreatmentInput(secondEncounter, session.Revision)));
        Headers(c, selected);
        var refreshed = await c.Client.GetFromJsonAsync<ToothClinicalContext>(path + "/16");
        var second = await Save(refreshed!.Detail, "Tratamiento B"); Assert.NotEqual(first.Exam.Id, second.Exam.Id); Assert.Equal(secondEncounter, second.Exam.ClinicalEncounterId);
        await db.Entry(await db.Set<OdontogramExam>().SingleAsync(x => x.Id == first.Exam.Id)).ReloadAsync();
        var old = await db.Set<OdontogramExam>().AsNoTracking().SingleAsync(x => x.Id == first.Exam.Id);
        Assert.Equal("FINALIZED", old.Status); Assert.Equal(session.ActiveEncounterId, old.ClinicalEncounterId);
        var historyResponse = await c.Client.GetAsync(path + "/16/history"); Assert.True(historyResponse.IsSuccessStatusCode);
        var history = (await historyResponse.Content.ReadFromJsonAsync<ToothHistoryPage>())!;
        Assert.Contains(history.Items, x => x.ExamId == first.Exam.Id && x.DoctorId == c.Doctor && x.Findings.Any(finding => finding.Observation == "Tratamiento A"));
        Assert.Contains(history.Items, x => x.ExamId == second.Exam.Id && x.DoctorId == c.Doctor && x.Findings.Any(finding => finding.Observation == "Tratamiento B"));
        await Read(c.Client.PostAsJsonAsync(Url(c) + $"/{session.Id}/complete", new ConsultationRevisionInput(selected.Revision)));
        var rejected = await c.Client.PutAsJsonAsync(path, new ToothBatchSaveInput(second.Exam.Id, second.Exam.Revision, "PERMANENT", [new(16, [])]));
        Assert.Equal(HttpStatusCode.Conflict, rejected.StatusCode);
    }
}
