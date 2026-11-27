using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;
namespace ClinicaRamirez.Api.Application.ClinicalCare;
public sealed class RadiographRecovery(AppDbContext db, IRadiographStorage storage, IdentitySupport audit)
{
    public async Task Recover(CancellationToken ct)
    {
        if (!storage.Available) return;
        var cutoff = DateTime.UtcNow.AddHours(-1);
        var ids = await db.Set<RadiographStudy>().Where(x => x.Status == "PENDING" && x.UploadedAt < cutoff).OrderBy(x => x.UploadedAt).Select(x => x.Id).Take(20).ToArrayAsync(ct);
        foreach (var id in ids) {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            // Same row lock as upload finalization. Recheck persisted status after lock, not stale tracked state.
            var study = await db.Set<RadiographStudy>().FromSqlInterpolated($"SELECT * FROM \"RadiographStudies\" WHERE \"Id\" = {id} FOR UPDATE").SingleAsync(ct);
            await db.Entry(study).ReloadAsync(ct);
            if (study.Status != "PENDING" || study.UploadedAt >= cutoff) { await tx.RollbackAsync(ct); continue; }
            var files = await db.Set<RadiographFile>().Where(x => x.StudyId == id).ToArrayAsync(ct);
            foreach (var file in files) await storage.Delete(file.ObjectKey, ct);
            study.Status = "CLEANED"; audit.Audit("radiograph_upload_recovered", "RadiographStudy", id);
            await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        }
    }
}
public sealed class RadiographRecoveryWorker(IServiceScopeFactory scopes, ILogger<RadiographRecoveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        while (await timer.WaitForNextTickAsync(stoppingToken)) {
            try { using var scope = scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<RadiographRecovery>().Recover(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch { logger.LogWarning("Private radiograph upload reconciliation will retry; inspect storage/database availability."); }
        }
    }
}
