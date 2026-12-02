using ClinicaRamirez.Api.Domain.ClinicalCare;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed partial class ClinicalCareService
{
    private async Task<IQueryable<T>> ConsultationVersions<T>(Guid patientId, IQueryable<T> versions) where T : class
    {
        var encounter = await consultationScope.Resolve(patientId);
        if (encounter is null) return versions;
        var episodeEncounters = db.Set<ClinicalEncounter>().Where(e => e.TreatmentEpisodeId == encounter.TreatmentEpisodeId).Select(e => e.Id);
        var scoped = versions.Where(v => EF.Property<Guid?>(v, "ClinicalEncounterId").HasValue &&
            episodeEncounters.Contains(EF.Property<Guid?>(v, "ClinicalEncounterId")!.Value));
        return await scoped.AnyAsync() ? scoped : versions.Where(v => EF.Property<Guid?>(v, "ClinicalEncounterId") == null);
    }
}
