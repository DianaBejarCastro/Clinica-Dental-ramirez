using System.Net;
using System.Net.Http.Json;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.Identity;
using ClinicaRamirez.Api.DTOs.ClinicAdministration;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ClinicaRamirez.Api.Tests;
public sealed class ClinicServicesTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private static Specialty Specialty(string? description = null) => new() {
        Code = "TEST_" + Guid.NewGuid().ToString("N").ToUpperInvariant(), Name = "Specialty " + Guid.NewGuid(), Description = description
    };
    private static ClinicFeaturedDoctor Doctor(AppDbContext db, params Specialty[] specialties)
    {
        var doctor = new DoctorProfile {
            User = new User { FirstName = "Public", LastName = "Doctor", Email = Guid.NewGuid() + "@example.test", PasswordHash = "unused" },
            ProfessionalLicense = "TEST_" + Guid.NewGuid().ToString("N").ToUpperInvariant(),
            DoctorCenters = [new() { Center = new Center { ClinicId = Clinic.SingletonId, Name = "Branch", Code = "C" + Guid.NewGuid().ToString("N").ToUpperInvariant(), Address = "Test" } }],
            DoctorSpecialties = specialties.Select(s => new DoctorSpecialty { Specialty = s }).ToList()
        };
        var selected = new ClinicFeaturedDoctor { ClinicId = Clinic.SingletonId, Doctor = doctor };
        db.ClinicFeaturedDoctors.Add(selected);
        return selected;
    }
    private async Task<PublicClinicServiceResponse[]> Public()
    {
        using var client = f.Client();
        return (await client.GetFromJsonAsync<PublicClinicServiceResponse[]>("/api/clinic/services"))!;
    }
    [Fact]
    public async Task OneDoctorThreeSpecialtiesUsesRealNamesDescriptionsAndStableIds()
    {
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var specialties = new[] { Specialty("Real database description"), Specialty(), Specialty("") };
        Doctor(db, specialties); await db.SaveChangesAsync();
        var cards = (await Public()).Where(x => specialties.Any(s => s.Id == x.Id)).ToArray();
        Assert.Equal(3, cards.Length);
        foreach (var specialty in specialties) {
            var card = Assert.Single(cards, x => x.Id == specialty.Id);
            Assert.Equal(specialty.Name, card.Name); Assert.Equal(specialty.Description, card.ShortDescription);
            Assert.Contains(card.VisualVariant, new[] { "TEAL", "CYAN", "NAVY", "AQUA", "MINT", "DARK_TEAL" });
        }
        Assert.Equal(cards.Select(x => x.Id), (await Public()).Where(x => specialties.Any(s => s.Id == x.Id)).Select(x => x.Id));
    }
    [Fact]
    public async Task SharedSpecialtyAppearsOnceAndAssignmentsUpdateLive()
    {
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var shared = Specialty(); var a = Doctor(db, shared); var b = Doctor(db, shared); await db.SaveChangesAsync();
        Assert.Single(await Public(), x => x.Id == shared.Id);
        a.IsActive = false; await db.SaveChangesAsync(); Assert.Single(await Public(), x => x.Id == shared.Id);
        db.DoctorSpecialties.Remove(b.Doctor.DoctorSpecialties.Single()); await db.SaveChangesAsync();
        Assert.DoesNotContain(await Public(), x => x.Id == shared.Id);
    }
    [Theory]
    [InlineData("selection")][InlineData("doctor")][InlineData("user")][InlineData("specialty")]
    [InlineData("center")][InlineData("assignment")][InlineData("clinic")][InlineData("other-clinic")]
    public async Task ExactlyTheDirectoryEligibilityExcludesInvalidSpecialties(string inactive)
    {
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var specialty = Specialty(); var selected = Doctor(db, specialty); await db.SaveChangesAsync();
        var centerLink = selected.Doctor.DoctorCenters.Single();
        switch (inactive) {
            case "selection": selected.IsActive = false; break;
            case "doctor": selected.Doctor.IsActive = false; break;
            case "user": selected.Doctor.User.IsActive = false; break;
            case "specialty": specialty.IsActive = false; break;
            case "center": centerLink.Center.IsActive = false; break;
            case "assignment": centerLink.IsActive = false; break;
            case "clinic": (await db.Clinics.SingleAsync(x => x.Id == Clinic.SingletonId)).IsActive = false; break;
            case "other-clinic": centerLink.Center.Clinic = new Clinic { Id = Guid.NewGuid(), Name = "Other" }; break;
        }
        await db.SaveChangesAsync();
        try { Assert.DoesNotContain(await Public(), x => x.Id == specialty.Id); }
        finally { if (inactive == "clinic") { (await db.Clinics.SingleAsync(x => x.Id == Clinic.SingletonId)).IsActive = true; await db.SaveChangesAsync(); } }
    }
    [Fact]
    public async Task UnpublishedDoctorAndLegacyEditorialRowsDoNotProduceCards()
    {
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var specialty = Specialty(); var selection = Doctor(db, specialty); await db.SaveChangesAsync();
        db.ClinicFeaturedDoctors.Remove(selection);
        var legacy = new ClinicService { ClinicId = Clinic.SingletonId, Name = "Legacy editorial service", IsActive = true, IsPublic = true };
        db.ClinicServices.Add(legacy); await db.SaveChangesAsync();
        var cards = await Public(); Assert.DoesNotContain(cards, x => x.Id == specialty.Id || x.Id == legacy.Id);
        Assert.True(await db.ClinicServices.AnyAsync(x => x.Id == legacy.Id));
    }
    [Fact]
    public async Task RetiredManagementRoutesUnavailableAndLegacyDataPreserved()
    {
        using var client = f.Client(); var login = await f.Login(client); client.DefaultRequestHeaders.Authorization = new("Bearer", login.Body.AccessToken);
        const string root = "/api/admin/clinic/services";
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(root + "/specialties")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(root, new { name = "Retired" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(root + "/" + Guid.NewGuid(), new { name = "Retired" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PatchAsJsonAsync(root + "/" + Guid.NewGuid() + "/status", new { isActive = false })).StatusCode);
        using var scope = f.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var legacy = new ClinicService { ClinicId = Clinic.SingletonId, Name = "Preserved", IsActive = false };
        db.ClinicServices.Add(legacy); await db.SaveChangesAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/admin/deletion/clinic-services/{legacy.Id}/check")).StatusCode);
        Assert.True(await db.ClinicServices.AnyAsync(x => x.Id == legacy.Id));
        Assert.All(db.Model.FindEntityType(typeof(ClinicService))!.GetForeignKeys(), x => Assert.Equal(DeleteBehavior.Restrict, x.DeleteBehavior));
    }
}
