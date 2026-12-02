using System.Security.Cryptography;
using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
namespace ClinicaRamirez.Api.Application.ClinicalCare;
public sealed class RadiographService(AppDbContext db, ChartingAccess access, IdentitySupport audit, IRadiographStorage storage, ILogger<RadiographService>? logger = null, ConsultationWriteScope? consultationScope = null)
{
    public static readonly string[] Types = ["PERIAPICAL", "BITEWING", "OCCLUSAL", "PANORAMIC", "CEPHALOMETRIC", "CBCT", "OTHER"];
    private IQueryable<RadiographStudy> Ready(Guid patient) => db.Set<RadiographStudy>().Where(x => x.PatientProfileId == patient && x.ClinicId == Clinic.SingletonId && x.Status == "READY");
    public async Task<RadiographPage> List(Guid patient, int page, int pageSize, CancellationToken ct)
    {
        await access.SharedPatient(patient);
        if (page < 1 || page > 100000 || pageSize < 1 || pageSize > 50) throw new ApiException(400, "Paginación no válida.");
        var query = Ready(patient).AsNoTracking(); var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.AcquiredOn).ThenByDescending(x => x.UploadedAt).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).Select(x => new RadiographResponse(x.Id, x.StudyType, x.AcquiredOn,
                x.Region, x.DentalToothId, x.Notes, x.Findings, x.ClinicalEncounterId, x.UploadedAt,
                db.Users.Where(u => u.Id == x.UploadedByUserId).Select(u => u.FirstName + " " + u.LastName).First(),
                x.Files.OrderBy(f => f.Id).Select(f => new RadiographFileResponse(f.Id, f.FileName, f.MimeType, f.SizeBytes, f.Width, f.Height)).ToArray()))
            .AsSingleQuery().ToArrayAsync(ct);
        audit.Audit("radiographs_viewed", "PatientProfile", patient); await db.SaveChangesAsync(ct);
        return new(rows, total, page, pageSize, storage.Available);
    }
    public async Task<Guid> Create(Guid patient, RadiographUploadRequest input, CancellationToken ct)
    {
        var scope = consultationScope is null ? null : await consultationScope.Resolve(patient, writing: true, requestedEncounterId: input.ClinicalEncounterId);
        var doctor = scope is null ? await access.Patient(patient) : await access.SharedPatient(patient); await access.Encounter(input.ClinicalEncounterId, patient, doctor);
        if (!storage.Available) throw new ApiException(503, "El almacenamiento privado de radiografías no está configurado.");
        if (!Types.Contains(input.StudyType) || input.AcquiredOn == default || input.AcquiredOn > DTOs.LocalBirthDateAttribute.Today)
            throw new ApiException(400, "Tipo o fecha de adquisición no válidos.");
        if (input.Files.Count is < 1 or > 6 || input.Files.Sum(f => f.Length) > RadiographImages.MaxTotalBytes)
            throw new ApiException(400, "Selecciona de 1 a 6 imágenes, hasta 60 MB en total.");
        if (input.Region?.Length > 200 || input.Notes?.Length > 4000 || input.Findings?.Length > 4000) throw new ApiException(400, "Texto demasiado extenso.");
        if (input.DentalToothId.HasValue && !await db.Set<DentalTooth>().AnyAsync(x => x.Id == input.DentalToothId && x.IsActive, ct))
            throw new ApiException(400, "Referencia dental no válida.");
        var study = new RadiographStudy { ClinicId = Clinic.SingletonId, PatientProfileId = patient, UploadedByUserId = audit.Actor!.Value,
            ClinicalEncounterId = scope?.Id ?? input.ClinicalEncounterId, DentalToothId = input.DentalToothId, StudyType = input.StudyType,
            AcquiredOn = input.AcquiredOn, Region = input.Region?.Trim(), Notes = input.Notes?.Trim(), Findings = input.Findings?.Trim() };
        var payloads = new List<byte[]>(); long totalBytes = 0;
        foreach (var file in input.Files) {
            if (file.Length is <= 0 or > RadiographImages.MaxFileBytes) throw new ApiException(400, "Cada imagen debe tener hasta 20 MB.");
            using var output = new MemoryStream(); using var stream = file.OpenReadStream(); var buffer = new byte[81920]; int count;
            while ((count = await stream.ReadAsync(buffer, ct)) > 0) {
                totalBytes += count;
                if (output.Length + count > RadiographImages.MaxFileBytes || totalBytes > RadiographImages.MaxTotalBytes) throw new ApiException(400, "Límite de tamaño excedido.");
                await output.WriteAsync(buffer.AsMemory(0, count), ct);
            }
            var bytes = output.ToArray(); var name = Path.GetFileName(file.FileName.Replace('\\', '/'));
            if (name.Length is 0 or > 255 || name.Any(char.IsControl)) throw new ApiException(400, "Nombre de archivo no válido.");
            var image = RadiographImages.Validate(bytes, name, file.ContentType);
            var item = new RadiographFile { StudyId = study.Id, FileName = name, MimeType = image.Mime, SizeBytes = bytes.Length, Width = image.Width, Height = image.Height, Sha256 = image.Hash };
            item.ObjectKey = "radiographs/" + study.Id.ToString("N") + "/" + item.Id.ToString("N");
            study.Files.Add(item); payloads.Add(bytes);
        }
        // Persist the manifest before any external write. Failed/crashed uploads remain recoverable.
        db.Add(study); audit.Audit("radiograph_upload_started", "RadiographStudy", study.Id); await db.SaveChangesAsync(ct);
        try {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(820030)", ct);
            if (consultationScope is not null) await consultationScope.Resolve(patient, writing: true, requestedEncounterId: study.ClinicalEncounterId);
            await db.Set<RadiographStudy>().FromSqlInterpolated($"SELECT * FROM \"RadiographStudies\" WHERE \"Id\" = {study.Id} FOR UPDATE").SingleAsync(ct);
            await db.Entry(study).ReloadAsync(ct);
            if (study.Status != "PENDING") throw new ApiException(409, "La carga ya fue reconciliada. Registra un nuevo estudio.");
            if (input.ClinicalEncounterId.HasValue) {
                // Serialize with clinical completion; never attach files to a completed encounter.
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(820030)", ct);
                if (!await db.Set<ClinicalEncounter>().AnyAsync(x => x.Id == input.ClinicalEncounterId && x.Status == "OPEN", ct))
                    throw new ApiException(409, "La consulta está cerrada y es de solo lectura.");
            }
            for (var i = 0; i < study.Files.Count; i++) await storage.Put(study.Files[i].ObjectKey, payloads[i], study.Files[i].MimeType, ct);
            study.Status = "READY"; audit.Audit("radiograph_uploaded", "RadiographStudy", study.Id);
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
            return study.Id;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (ApiException) { throw; }
        catch { throw new ApiException(503, "No se pudo completar la carga. Los archivos incompletos se reconciliarán automáticamente."); }
    }
    public async Task<(byte[] Bytes, string Mime, string Name)> Content(Guid patient, Guid study, Guid file, bool download, CancellationToken ct)
    {
        await access.SharedPatient(patient);
        var item = await Ready(patient).Where(x => x.Id == study).SelectMany(x => x.Files).AsNoTracking().SingleOrDefaultAsync(x => x.Id == file, ct)
            ?? throw new ApiException(404, "Radiografía no disponible.");
        byte[] bytes;
        try { bytes = await storage.Read(item.ObjectKey, item.SizeBytes, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception error) {
            // Never log exception messages, URLs, object keys, identifiers or credentials.
            logger?.LogWarning("Private radiograph read failed. Category: {Category}", ReadFailureCategory(error));
            throw new ApiException(503, "No se pudo recuperar la radiografía privada.");
        }
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(item.Sha256))) throw new ApiException(409, "No se pudo verificar la integridad del archivo.");
        audit.Audit(download ? "radiograph_downloaded" : "radiograph_previewed", "RadiographFile", item.Id); await db.SaveChangesAsync(ct);
        return (bytes, item.MimeType, item.FileName);
    }
    public static string ReadFailureCategory(Exception error) => error switch {
        Minio.Exceptions.MinioException minio => minio.Response?.Code switch {
            "AccessDenied" => "storage_access_denied",
            "NoSuchKey" => "storage_object_missing",
            "NoSuchBucket" => "storage_bucket_missing",
            _ => "storage_sdk_failure"
        },
        System.Security.Authentication.AuthenticationException => "tls_failure",
        HttpRequestException { InnerException: System.Security.Authentication.AuthenticationException } => "tls_failure",
        HttpRequestException => "storage_transport_failure",
        ApiException { Status: 409 } => "storage_size_mismatch",
        ApiException { Status: 503 } => "storage_configuration_or_privacy",
        OperationCanceledException => "storage_timeout",
        _ => "storage_read_failure"
    };
}
