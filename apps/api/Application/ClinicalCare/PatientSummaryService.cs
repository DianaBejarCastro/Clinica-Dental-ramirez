using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed class PatientSummaryService(AppDbContext db, ChartingAccess access, IdentitySupport support)
{
    public async Task<PatientSummary> Get(Guid patientId, CancellationToken ct)
    {
        var doctorId = await access.SharedPatient(patientId);
        var appointments = db.Appointments.AsNoTracking().Where(a => a.PatientId == patientId &&
            db.DoctorCenters.Any(dc => dc.DoctorId == doctorId && dc.IsActive && dc.Center.IsActive &&
                db.Centers.Any(c => c.Id == a.CenterId && c.ClinicId == dc.Center.ClinicId)));
        var sessions = db.Set<PatientConsultation>().AsNoTracking().Where(s => s.PatientProfileId == patientId &&
            db.DoctorCenters.Any(dc => dc.DoctorId == doctorId && dc.IsActive && dc.Center.IsActive &&
                db.Centers.Any(c => c.Id == s.CenterId && c.ClinicId == dc.Center.ClinicId)));
        var encounters = db.Set<ClinicalEncounter>().AsNoTracking().Where(e => e.PatientProfileId == patientId &&
            (appointments.Any(a => a.Id == e.AppointmentId) || sessions.Any(s => s.Id == e.PatientConsultationId)));
        var consultationCount = await encounters.CountAsync(e => e.PatientConsultationId == null, ct) + await sessions.CountAsync(ct);
        var legacyConsultations = await (
            from encounter in encounters
            join appointment in appointments on encounter.AppointmentId equals appointment.Id
            join episode in db.Set<TreatmentEpisode>() on encounter.TreatmentEpisodeId equals episode.Id
            join doctor in db.DoctorProfiles on encounter.DoctorProfileId equals doctor.Id
            join user in db.Users on doctor.UserId equals user.Id
            orderby encounter.StartedAt descending, encounter.Id descending
            select new PatientSummaryConsultation(
                encounter.Id, appointment.Id, encounter.StartedAt, episode.Title, appointment.Reason,
                user.FirstName + " " + user.LastName,
                db.Set<OdontogramExam>().Count(x => x.PatientProfileId == patientId && x.ClinicalEncounterId == encounter.Id),
                db.Set<RadiographStudy>().Count(x => x.PatientProfileId == patientId && x.ClinicalEncounterId == encounter.Id &&
                    db.Centers.Any(c => c.Id == appointment.CenterId && c.ClinicId == x.ClinicId) && x.Status == "READY"),
                db.Set<SoapNote>().Count(x => x.ClinicalEncounterId == encounter.Id &&
                    (x.Subjective.Trim() != "" || x.Objective.Trim() != "" || x.Assessment.Trim() != "" || x.Plan.Trim() != "")) +
                db.Set<SoapAddendum>().Count(x => db.Set<SoapNote>().Any(n => n.Id == x.OriginalEntryId && n.ClinicalEncounterId == encounter.Id)),
                null))
            .Take(3).ToArrayAsync(ct);
        var newConsultations = await sessions.OrderByDescending(s => s.ClinicalAt).ThenByDescending(s => s.Id).Take(3)
            .Select(s => new PatientSummaryConsultation(s.Id, null, s.ClinicalAt,
                s.ConsultationType == "CONTROL" ? "Consulta de control" : s.ConsultationType == "URGENCY" ? "Consulta de urgencia" : s.ConsultationType == "PROCEDURE" ? "Consulta de procedimiento" : "Consulta inicial",
                s.Reason, db.DoctorProfiles.Where(d => d.Id == s.DoctorProfileId).Select(d => d.User.FirstName + " " + d.User.LastName).First(),
                db.Set<OdontogramExam>().Count(x => x.PatientProfileId == patientId && db.Set<ClinicalEncounter>().Any(e => e.Id == x.ClinicalEncounterId && e.PatientConsultationId == s.Id)),
                db.Set<RadiographStudy>().Count(x => x.PatientProfileId == patientId && x.Status == "READY" && db.Centers.Any(c => c.Id == s.CenterId && c.ClinicId == x.ClinicId) && db.Set<ClinicalEncounter>().Any(e => e.Id == x.ClinicalEncounterId && e.PatientConsultationId == s.Id)),
                db.Set<SoapNote>().Count(x => db.Set<ClinicalEncounter>().Any(e => e.Id == x.ClinicalEncounterId && e.PatientConsultationId == s.Id) &&
                    (x.Subjective.Trim() != "" || x.Objective.Trim() != "" || x.Assessment.Trim() != "" || x.Plan.Trim() != "")), null)).ToArrayAsync(ct);
        var consultations = legacyConsultations.Concat(newConsultations).OrderByDescending(c => c.ClinicalDate).ThenByDescending(c => c.Id).Take(3).ToArray();

        // Treatment details are independently permissioned; clinical history does not grant financial/treatment access.
        var canViewTreatments = await db.UserRoles.AnyAsync(x => x.UserId == support.Actor && x.User.IsActive && x.Role.IsActive &&
            x.Role.RolePermissions.Any(p => p.Permission.Code == "treatments.view"), ct);
        if (!canViewTreatments) return new(consultationCount, null, false, consultations, []);

        var plans = db.Set<TreatmentPlan>().AsNoTracking().Where(p =>
            (p.Status == "PROPOSED" || p.Status == "ACCEPTED" || p.Status == "IN_PROGRESS") &&
            db.Set<TreatmentEpisode>().Any(e => e.Id == p.TreatmentEpisodeId && e.PatientProfileId == patientId) &&
            encounters.Any(e => e.TreatmentEpisodeId == p.TreatmentEpisodeId));
        var activeCount = await plans.CountAsync(ct);
        var latestPlans = await plans.OrderByDescending(p => p.UpdatedAt).ThenBy(p => p.Id).Take(5)
            .Select(p => new {
                p.Id, p.Title, p.Status,
                Completed = db.Set<TreatmentPlanItem>().Count(i => i.TreatmentPlanId == p.Id && i.Status == "COMPLETED"),
                Total = db.Set<TreatmentPlanItem>().Count(i => i.TreatmentPlanId == p.Id && i.Status != "CANCELLED")
            }).ToArrayAsync(ct);
        var treatments = latestPlans.Select(p => new PatientSummaryTreatment(p.Id, p.Title, p.Status, p.Completed, p.Total,
            p.Total == 0 ? null : (int)Math.Round(100m * p.Completed / p.Total, MidpointRounding.AwayFromZero))).ToArray();
        // Procedures belong to plans/episodes, not individual encounters. A null consultation count avoids misattribution.
        return new(consultationCount, activeCount, true, consultations, treatments);
    }
}
