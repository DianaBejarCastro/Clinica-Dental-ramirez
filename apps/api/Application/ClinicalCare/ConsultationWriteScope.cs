using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

/// <summary>Checks the immutable request context inside each module's clinical transaction.</summary>
public sealed class ConsultationWriteScope(AppDbContext db, ChartingAccess access, IHttpContextAccessor http)
{
    public async Task SealPatientBaseline(Guid patientId, Guid doctorId)
    {
        var ids = await db.Set<ClinicalEncounter>().Where(x => x.PatientProfileId == patientId).Select(x => x.Id).ToArrayAsync();
        await SealCharts(ids, doctorId);
        foreach (var exam in await db.Set<OdontogramExam>().Where(x => x.PatientProfileId == patientId && x.ClinicalEncounterId == null && x.Status == "DRAFT" && x.CreatedByDoctorProfileId == doctorId).ToArrayAsync())
        {
            exam.Status="FINALIZED"; exam.FinalizedAt=DateTime.UtcNow; exam.FinalizedByDoctorProfileId=doctorId;
            ChartExamStore<OdontogramExam>.Changed(exam); access.Audit("consultation_chart_baseline_preserved", exam);
        }
        foreach (var exam in await db.Set<PeriodontalExam>().Where(x => x.PatientProfileId == patientId && x.ClinicalEncounterId == null && x.Status == "DRAFT" && x.CreatedByDoctorProfileId == doctorId).ToArrayAsync())
        {
            exam.Status="FINALIZED"; exam.FinalizedAt=DateTime.UtcNow; exam.FinalizedByDoctorProfileId=doctorId;
            ChartExamStore<PeriodontalExam>.Changed(exam); access.Audit("consultation_chart_baseline_preserved", exam);
        }
    }
    public async Task SealCharts(Guid[] encounterIds, Guid doctorId)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("A clinical transaction is required.");
        foreach (var exam in await db.Set<OdontogramExam>().Where(x => x.ClinicalEncounterId != null && encounterIds.Contains(x.ClinicalEncounterId.Value) && x.Status == "DRAFT" && x.CreatedByDoctorProfileId == doctorId).ToArrayAsync())
        {
            exam.Status="FINALIZED"; exam.FinalizedAt=DateTime.UtcNow; exam.FinalizedByDoctorProfileId=doctorId;
            ChartExamStore<OdontogramExam>.Changed(exam); access.Audit("consultation_chart_snapshot_completed", exam);
        }
        foreach (var exam in await db.Set<PeriodontalExam>().Where(x => x.ClinicalEncounterId != null && encounterIds.Contains(x.ClinicalEncounterId.Value) && x.Status == "DRAFT" && x.CreatedByDoctorProfileId == doctorId).ToArrayAsync())
        {
            exam.Status="FINALIZED"; exam.FinalizedAt=DateTime.UtcNow; exam.FinalizedByDoctorProfileId=doctorId;
            ChartExamStore<PeriodontalExam>.Changed(exam); access.Audit("consultation_chart_snapshot_completed", exam);
        }
    }
    public async Task<ClinicalEncounter?> Resolve(Guid patientId, bool writing = false, Guid? requestedEncounterId = null)
    {
        var doctorId = await access.Doctor();
        var headers = http.HttpContext?.Request.Headers;
        var consultationHeader = headers?["X-Consultation-Id"].ToString();
        var encounterHeader = headers?["X-Active-Encounter-Id"].ToString();
        var revisionHeader = headers?["X-Consultation-Revision"].ToString();
        if (string.IsNullOrEmpty(consultationHeader) && string.IsNullOrEmpty(encounterHeader) && string.IsNullOrEmpty(revisionHeader))
        {
            if (writing && await db.Set<PatientConsultation>().AnyAsync(s => s.PatientProfileId == patientId && s.DoctorProfileId == doctorId && s.Status == "OPEN"))
                throw new ApiException(409, "Hay una consulta activa. Recarga el expediente y selecciona el tratamiento antes de guardar.");
            return null;
        }
        if (!Guid.TryParse(consultationHeader, out var consultationId) || !Guid.TryParse(encounterHeader, out var encounterId) ||
            !long.TryParse(revisionHeader, out var revision))
            throw new ApiException(400, "El contexto de consulta no es válido.");
        var consultation = await db.Set<PatientConsultation>().AsNoTracking().SingleOrDefaultAsync(s =>
            s.Id == consultationId && s.PatientProfileId == patientId && s.DoctorProfileId == doctorId);
        if (consultation == null) throw new ApiException(404, "Consulta no disponible para este paciente y profesional.");
        if (!await db.DoctorCenters.AnyAsync(x => x.DoctorId == doctorId && x.CenterId == consultation.CenterId && x.IsActive && x.Center.IsActive))
            throw new ApiException(403, "No tienes acceso activo a la sucursal de esta consulta.");
        if (writing && !await db.PatientProfiles.AnyAsync(p => p.Id == patientId && p.IsActive && p.User.IsActive))
            throw new ApiException(409, "El paciente está inactivo y no admite cambios clínicos.");
        if (consultation.Status != "OPEN" || consultation.ActiveEncounterId != encounterId || consultation.Revision != revision)
            throw new ApiException(409, "La consulta o el tratamiento activo cambió. Recarga antes de guardar; tus cambios se conservan.");
        if (requestedEncounterId.HasValue && requestedEncounterId != encounterId)
            throw new ApiException(409, "El registro pertenece a otro tratamiento. Abre la versión del tratamiento seleccionado.");
        return await db.Set<ClinicalEncounter>().AsNoTracking().SingleOrDefaultAsync(e => e.Id == encounterId &&
            e.PatientConsultationId == consultation.Id && e.PatientProfileId == patientId && e.DoctorProfileId == doctorId && e.Status == "OPEN")
            ?? throw new ApiException(409, "El tratamiento seleccionado ya no está disponible para registrar cambios.");
    }
}
