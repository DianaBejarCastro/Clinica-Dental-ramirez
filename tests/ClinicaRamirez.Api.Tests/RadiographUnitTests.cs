using System.Security.Cryptography;
using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Controllers;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SkiaSharp;
using Xunit;

namespace ClinicaRamirez.Api.Tests;

// No database connection, environment configuration, or external storage is used by these tests.
public sealed class RadiographUnitTests
{
    [Fact]
    public void ReadDiagnosticsNeverIncludeExceptionDetails()
    {
        const string sensitive = "private-object-key secret https://private.invalid";
        Assert.Equal("storage_transport_failure", RadiographService.ReadFailureCategory(new HttpRequestException(sensitive)));
        Assert.Equal("storage_size_mismatch", RadiographService.ReadFailureCategory(new ApiException(409, sensitive)));
        Assert.Equal("tls_failure", RadiographService.ReadFailureCategory(new System.Security.Authentication.AuthenticationException(sensitive)));
        Assert.Equal("storage_read_failure", RadiographService.ReadFailureCategory(new Exception(sensitive)));
    }
    private static AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql("Host=invalid;Database=not_connected").Options);
    private static byte[] Image(SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(10, 8); bitmap.Erase(SKColors.Gray);
        using var image = SKImage.FromBitmap(bitmap); using var bytes = image.Encode(format, 100);
        return bytes.ToArray();
    }
    [Theory]
    [InlineData(SKEncodedImageFormat.Png, "x.png", "image/png")]
    [InlineData(SKEncodedImageFormat.Jpeg, "x.jpg", "image/jpeg")]
    public void ValidOriginalIsNotChanged(SKEncodedImageFormat format, string name, string mime)
    {
        var bytes = Image(format); var original = bytes.ToArray();
        var result = RadiographImages.Validate(bytes, name, mime);
        Assert.Equal(original, bytes); Assert.Equal(mime, result.Mime);
        Assert.Equal(10, result.Width); Assert.Equal(8, result.Height);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(original)), result.Hash);
    }
    [Theory]
    [InlineData("x.jpg", "image/png")]
    [InlineData("x.png", "image/jpeg")]
    [InlineData("x.dcm", "application/dicom")]
    public void MismatchedFormatsRejected(string name, string mime) =>
        Assert.Equal(400, Assert.Throws<ApiException>(() => RadiographImages.Validate(Image(SKEncodedImageFormat.Png), name, mime)).Status);
    [Fact]
    public void EmptyOversizeAndTruncatedImagesRejected()
    {
        foreach (var bytes in new[] { Array.Empty<byte>(), new byte[RadiographImages.MaxFileBytes + 1], Image(SKEncodedImageFormat.Png)[..20] })
            Assert.Equal(400, Assert.Throws<ApiException>(() => RadiographImages.Validate(bytes, "x.png", "image/png")).Status);
    }
    [Fact]
    public void RelationshipsRestrictDeletionAndObjectsAreUnique()
    {
        using var db = Context();
        var study = db.Model.FindEntityType(typeof(RadiographStudy))!;
        var file = db.Model.FindEntityType(typeof(RadiographFile))!;
        Assert.Equal(5, study.GetForeignKeys().Count());
        Assert.All(study.GetForeignKeys().Concat(file.GetForeignKeys()), fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        Assert.Contains(file.GetIndexes(), index => index.IsUnique && index.Properties.Single().Name == "ObjectKey");
        Assert.DoesNotContain(file.GetProperties(), property => property.ClrType == typeof(byte[]));
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task ReadyStudyCannotBeEditedOrDeleted(bool delete)
    {
        using var db = Context(); var study = new RadiographStudy { Status = "READY" }; db.Attach(study);
        if (delete) db.Remove(study); else study.Notes = "replacement";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task OriginalFileCannotBeEditedOrDeleted(bool delete)
    {
        using var db = Context(); var file = new RadiographFile(); db.Attach(file);
        if (delete) db.Remove(file); else file.ObjectKey = "replacement";
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
    [Fact]
    public void MigrationOnlyAddsRadiographTablesAndIndexes()
    {
        var migration = new ClinicaRamirez.Api.Persistence.Migrations.AddPrivateRadiographs();
        Assert.All(migration.UpOperations, operation => Assert.True(operation is
            Microsoft.EntityFrameworkCore.Migrations.Operations.CreateTableOperation or
            Microsoft.EntityFrameworkCore.Migrations.Operations.CreateIndexOperation));
        var tables = migration.UpOperations.OfType<Microsoft.EntityFrameworkCore.Migrations.Operations.CreateTableOperation>().ToArray();
        Assert.Equal(new[] { "RadiographStudies", "RadiographFiles" }, tables.Select(table => table.Name));
        Assert.All(tables.SelectMany(table => table.ForeignKeys), fk => Assert.Equal(Microsoft.EntityFrameworkCore.Migrations.ReferentialAction.Restrict, fk.OnDelete));
    }
    [Fact]
    public async Task UnauthenticatedCallsFailBeforeStorageOrQueries()
    {
        using var db = Context(); var audit = new IdentitySupport(db, new HttpContextAccessor());
        var storage = new MinioRadiographStorage(new ConfigurationBuilder().Build());
        var service = new RadiographService(db, new ChartingAccess(db, audit), audit, storage);
        Assert.Equal(401, (await Assert.ThrowsAsync<ApiException>(() => service.List(Guid.NewGuid(), 1, 20, default))).Status);
        Assert.Equal(401, (await Assert.ThrowsAsync<ApiException>(() => service.Create(Guid.NewGuid(), new RadiographUploadRequest(), default))).Status);
        Assert.Equal(401, (await Assert.ThrowsAsync<ApiException>(() => service.Content(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), false, default))).Status);
    }
    [Fact]
    public async Task MissingConfigurationFailsClosed()
    {
        var storage = new MinioRadiographStorage(new ConfigurationBuilder().Build()); Assert.False(storage.Available);
        Assert.Equal(503, (await Assert.ThrowsAsync<ApiException>(() => storage.Read("unused", 10, default))).Status);
    }
    [Fact]
    public void EveryEndpointRequiresClinicalPermission()
    {
        var type = typeof(PatientRadiographsController);
        Assert.Contains(type.GetCustomAttributes(true), a => a is AuthorizeAttribute);
        foreach (var name in new[] { "List", "Upload", "Content" })
            Assert.Contains(type.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly).Single(m => m.Name == name).GetCustomAttributes(true), a => a is AuthorizeAttribute auth &&
                auth.Policy == "permission:clinical_history." + (name == "Upload" ? "create" : "view"));
    }
}
