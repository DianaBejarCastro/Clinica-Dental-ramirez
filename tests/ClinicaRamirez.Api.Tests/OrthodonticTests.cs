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

public sealed class OrthodonticTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private sealed record Subject(HttpClient Client, Guid PatientId, Guid DoctorId, Guid UserId, Guid AppointmentId);
    private static string Url(Subject s) => $"/api/doctor/me/patients/{s.PatientId}/orthodontics";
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

    private static OrthodonticSaveInput Input() => new(null, null, true,
        new ReviewInput(false, null, false, "Nota preservada", [], [], [new("Medicación registrada", "5 mg", "Diaria", null)]),
        new(2026, 1, 1),
        new(2027, 1, 1),
        "Evaluación y plan de tratamiento",
        1.75m,
        72m,
        false,
        "FATHER",
        1,
        2,
        "Control médico registrado",
        13,
        true,
        "A los 15 años",
        "MESOCEPHALIC",
        33m,
        33m,
        34m,
        "SYMMETRIC",
        "ORTHOGNATHIC",
        "STRAIGHT",
        "COMPETENT",
        "NORMAL",
        "POST_SURGERY",
        46m,
        "RIGHT",
        2m,
        false,
        "COINCIDES",
        "LEFT",
        false,
        null,
        [new("FATHER", "Padre registrado", 1.78m), new("MOTHER", "Madre registrada", 1.62m)],
        [new("DIABETES", true), new("TETANUS", false), new("HEPATITIS", null)]);

    private async Task<OrthodonticContext> Save(Subject s, OrthodonticSaveInput input)
    {
        var response = await s.Client.PutAsJsonAsync(Url(s), input);
        Assert.True(response.IsSuccessStatusCode, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<OrthodonticContext>())!;
    }
    private Task<OrthodonticContext?> Load(Subject s) => s.Client.GetFromJsonAsync<OrthodonticContext>(Url(s));
    private static OrthodonticSaveInput Next(OrthodonticContext context) => Input() with {
        ExpectedRevision = context.Record!.Revision, ExpectedAdmissionUpdatedAt = context.Admission!.UpdatedAt,
        MedicalReview = null
    };

    [Fact] public async Task AllSectionsReloadAndEditsPreservePreviousVersionsWithoutDuplicatingSharedSources()
    {
        var s = await Setup();
        Assert.Null((await Load(s))!.Record);
        var saved = await Save(s, Input());
        var loaded = (await Load(s))!;
        var record = loaded.Record!;
        Assert.Equal(1, record.Revision);
        Assert.Equal((new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1)), (record.StartDate, record.EndDate));
        Assert.Equal(("Evaluación y plan de tratamiento", 1.75m, 72m), (record.OrthodonticReason, record.HeightM, record.WeightKg));
        Assert.Equal((false, "FATHER", 1, 2), (record.FamilyOrthodonticTreatment, record.FacialResemblance, record.BrothersCount, record.SistersCount));
        Assert.Equal(("Padre registrado", 1.78m), (record.Relatives.Single(x => x.Role == "FATHER").Name, record.Relatives.Single(x => x.Role == "FATHER").HeightM));
        Assert.Equal(2, record.Relatives.Length);
        Assert.True(record.MedicalHistory.Single(x => x.Code == "DIABETES").Answer);
        Assert.False(record.MedicalHistory.Single(x => x.Code == "TETANUS").Answer);
        Assert.Null(record.MedicalHistory.Single(x => x.Code == "HEPATITIS").Answer);
        Assert.Equal(("Control médico registrado", 13, true, "A los 15 años"),
            (record.MedicalTreatmentDetails, record.MenarcheAge, record.VoiceChanged, record.VoiceChangeDetails));
        Assert.Equal(("MESOCEPHALIC", 33m, 33m, 34m), (record.CephalicProportion, record.UpperThirdPercent, record.MiddleThirdPercent, record.LowerThirdPercent));
        Assert.Equal(("SYMMETRIC", "ORTHOGNATHIC", "STRAIGHT"), (record.FacialSymmetry, record.FacialConvexity, record.FacialDivergence));
        Assert.Equal(("COMPETENT", "NORMAL", "POST_SURGERY", 46m), (record.LipPosture, record.PerioralMuscleTone, record.NoseType, record.MouthOpeningMm));
        Assert.Equal(("RIGHT", 2m, false), (record.MandibularDeviation, record.MandibularDeviationMm, record.AsymmetryCorrespondence));
        Assert.Equal(("COINCIDES", "LEFT", false, (decimal?)null), (record.UpperDentalMidline, record.LowerDentalMidline, record.RcOcDiscrepancy, record.RcOcMagnitudeMm));
        Assert.True(loaded.Admission!.CurrentMedicalTreatment); Assert.True(loaded.Admission.CurrentMedication);
        Assert.StartsWith("HC-", loaded.Admission.RecordIdentifier);
        Assert.Equal("Medicación registrada", Assert.Single(loaded.LatestReview!.Medications).MedicationName);
        Assert.Equal("5 mg", loaded.LatestReview.Medications[0].Dose);

        var changed = Next(loaded) with { OrthodonticReason = "Motivo editado", Relatives = [], MedicalHistory = [],
            CurrentMedicalTreatment = false, MedicalReview = new(false, loaded.LatestReview.Id, false, "Nota preservada", [], [], []) };
        var edited = await Save(s, changed);
        Assert.Equal(2, edited.Record!.Revision); Assert.Empty(edited.Record.Relatives); Assert.Empty(edited.Record.MedicalHistory);
        Assert.False(edited.Admission!.CurrentMedicalTreatment); Assert.Null(edited.Admission.CurrentMedication);
        Assert.Empty(edited.LatestReview!.Medications);
        var reloaded = (await Load(s))!; Assert.Equal("Motivo editado", reloaded.Record!.OrthodonticReason);
        Assert.Empty(reloaded.Record.Relatives);
        var history = (await s.Client.GetFromJsonAsync<OrthodonticRecord[]>(Url(s) + "/history"))!;
        Assert.Equal(2, history.Length); Assert.Equal("Evaluación y plan de tratamiento", history[1].OrthodonticReason);
        Assert.Equal(2, history[1].Relatives.Length); Assert.Equal(3, history[1].MedicalHistory.Length);
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var first = await db.Set<OrthodonticVersion>().SingleAsync(x => x.Id == saved.Record!.Id);
        Assert.Equal(loaded.LatestReview.Id, first.MedicalHistoryReviewId);
        Assert.Equal(1, await db.PatientAdmissions.CountAsync(x => x.PatientProfileId == s.PatientId));
        Assert.Equal(1, await db.Set<OrthodonticPlan>().CountAsync(x => x.PatientProfileId == s.PatientId));
        first.OrthodonticReason = "No debe sobrescribirse";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact] public async Task SharedAdmissionAndMedicalReviewConflictsRollBackOrthodonticWrites()
    {
        var s = await Setup(); var saved = await Save(s, Input());
        var staleAdmission = Next(saved) with { ExpectedAdmissionUpdatedAt = null, CurrentMedicalTreatment = false };
        Assert.Equal(HttpStatusCode.Conflict, (await s.Client.PutAsJsonAsync(Url(s), staleAdmission)).StatusCode);
        var staleReview = Next(saved) with { CurrentMedicalTreatment = false, MedicalReview = new(false, null, false, null, [], [], []) };
        Assert.Equal(HttpStatusCode.Conflict, (await s.Client.PutAsJsonAsync(Url(s), staleReview)).StatusCode);
        var loaded = (await Load(s))!;
        Assert.Equal(1, loaded.Record!.Revision); Assert.True(loaded.Admission!.CurrentMedicalTreatment);
        Assert.Equal(saved.Admission!.UpdatedAt, loaded.Admission.UpdatedAt);
        Assert.Single(loaded.LatestReview!.Medications);
    }

    [Fact] public async Task ConcurrentWritersProduceOneNewVersionAndOneConflict()
    {
        var s = await Setup(); var saved = await Save(s, Input()); var next = Next(saved);
        var results = await Task.WhenAll(s.Client.PutAsJsonAsync(Url(s), next), s.Client.PutAsJsonAsync(Url(s), next));
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, x => x.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(2, (await Load(s))!.Record!.Revision);
    }

    [Fact] public async Task AddingActiveMedicationUpdatesTheExistingSharedAdmissionAnswer()
    {
        var s = await Setup();
        using (var scope = f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.PatientAdmissions.Add(new() { PatientProfileId = s.PatientId, CurrentMedication = false, UpdatedByUserId = s.UserId });
            await db.SaveChangesAsync();
        }
        var before = (await Load(s))!;
        var saved = await Save(s, Input() with { ExpectedAdmissionUpdatedAt = before.Admission!.UpdatedAt });
        Assert.True(saved.Admission!.CurrentMedication); Assert.Single(saved.LatestReview!.Medications);
        Assert.Equal(before.Admission.Id, saved.Admission.Id);
    }

    [Fact] public async Task MeasuresDatesAndCatalogsAreValidatedBeforeSaving()
    {
        var s = await Setup();
        var invalid = new[] {
            Input() with { HeightM = -1 }, Input() with { WeightKg = 0 }, Input() with { UpperThirdPercent = 101 },
            Input() with { MouthOpeningMm = 100.001m }, Input() with { EndDate = new(2025, 1, 1) },
            Input() with { FacialConvexity = "UNKNOWN" }, Input() with { Relatives = [new("OTHER", "Inválido", null)] },
            Input() with { Relatives = [new("FATHER", "Uno", null), new("FATHER", "Dos", null)] },
            Input() with { MedicalHistory = [new("UNKNOWN", true)] },
            Input() with { MedicalHistory = [new("DIABETES", true), new("DIABETES", false)] },
            Input() with { MandibularDeviation = "NONE", MandibularDeviationMm = 2 },
            Input() with { RcOcDiscrepancy = false, RcOcMagnitudeMm = 3 }
        };
        foreach (var input in invalid) Assert.Equal(HttpStatusCode.BadRequest, (await s.Client.PutAsJsonAsync(Url(s), input)).StatusCode);
        Assert.Null((await Load(s))!.Record);
    }

    [Fact] public async Task MissingWritePermissionAndUnrelatedPatientsAreRejected()
    {
        var s = await Setup();
        Assert.Equal(HttpStatusCode.NotFound, (await s.Client.GetAsync($"/api/doctor/me/patients/{Guid.NewGuid()}/orthodontics")).StatusCode);
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var grant = await db.RolePermissions.SingleAsync(x => x.Role.Code == "DOCTOR" && x.Permission.Code == "clinical_history.update");
        db.Remove(grant); await db.SaveChangesAsync();
        try
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await s.Client.PutAsJsonAsync(Url(s), Input())).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await s.Client.GetAsync(Url(s))).StatusCode);
        }
        finally { db.Add(grant); await db.SaveChangesAsync(); }
    }

    [Fact] public async Task IncompleteAssessmentPreservesUnrecordedAnswers()
    {
        var s = await Setup(); var input = Input() with { CurrentMedicalTreatment = null, MedicalReview = null, Relatives = [], MedicalHistory = [],
            MenarcheAge = null, VoiceChanged = null, FamilyOrthodonticTreatment = null };
        var saved = await Save(s, input); Assert.Null(saved.Admission!.CurrentMedicalTreatment); Assert.Null(saved.LatestReview);
        Assert.Null(saved.Record!.MenarcheAge); Assert.Null(saved.Record.VoiceChanged); Assert.Null(saved.Record.FamilyOrthodonticTreatment);
    }
}

