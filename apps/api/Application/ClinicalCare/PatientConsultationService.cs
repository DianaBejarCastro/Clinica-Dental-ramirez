using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed class PatientConsultationService(AppDbContext db, ChartingAccess access, IdentitySupport support, ConsultationWriteScope scope)
{
    private static readonly string[] Types = ["INITIAL", "CONTROL", "URGENCY", "PROCEDURE"];
    private Guid Actor => support.Actor ?? throw new ApiException(401, "Inicia sesión.");
    private static string Text(string? value, string field, int max = 8000)
    {
        var result = value?.Trim();
        if (string.IsNullOrEmpty(result) || result.Length > max) throw new ApiException(400, $"{field} es obligatorio y debe tener como máximo {max} caracteres.");
        return result;
    }
    private async Task<Guid> Patient(Guid patient, bool writing, CancellationToken ct)
    {
        var doctor = await access.SharedPatient(patient);
        if (writing && !await db.PatientProfiles.AnyAsync(p => p.Id == patient && p.IsActive && p.User.IsActive, ct))
            throw new ApiException(409, "El paciente está inactivo y no admite cambios clínicos.");
        return doctor;
    }
    private async Task Assignment(Guid doctor, Guid center, Guid? specialty, CancellationToken ct)
    {
        if (!await db.DoctorCenters.AnyAsync(x => x.DoctorId == doctor && x.CenterId == center && x.IsActive && x.Center.IsActive, ct))
            throw new ApiException(403, "Selecciona una sucursal activa asignada al profesional.");
        if (specialty.HasValue && !await db.DoctorSpecialties.AnyAsync(x => x.DoctorId == doctor && x.SpecialtyId == specialty && x.Specialty.IsActive, ct))
            throw new ApiException(403, "La especialidad no está asignada al profesional.");
    }
    public async Task<PatientConsultationOptions> Options(Guid patient, CancellationToken ct)
    {
        var doctor = await Patient(patient, false, ct);
        var name = await db.DoctorProfiles.Where(d => d.Id == doctor).Select(d => d.User.FirstName + " " + d.User.LastName).SingleAsync(ct);
        var centers = await db.DoctorCenters.AsNoTracking().Where(x => x.DoctorId == doctor && x.IsActive && x.Center.IsActive)
            .OrderBy(x => x.Center.Name).Select(x => new ConsultationOption(x.CenterId, x.Center.Name)).ToArrayAsync(ct);
        var specialties = await db.DoctorSpecialties.AsNoTracking().Where(x => x.DoctorId == doctor && x.Specialty.IsActive)
            .OrderBy(x => x.Specialty.Name).Select(x => new ConsultationOption(x.SpecialtyId, x.Specialty.Name)).ToArrayAsync(ct);
        var episodes = await db.Set<TreatmentEpisode>().AsNoTracking().Where(x => x.PatientProfileId == patient && x.PrimaryDoctorProfileId == doctor && x.Status == "OPEN")
            .OrderByDescending(x => x.StartedAt).Select(x => new ConsultationEpisodeOption(x.Id, x.Title, x.Description)).ToArrayAsync(ct);
        return new(new(doctor, name), centers, specialties, episodes, await Active(patient, ct));
    }
    public async Task<PatientConsultationContext?> Active(Guid patient, CancellationToken ct)
    {
        var doctor = await Patient(patient, false, ct);
        var id = await db.Set<PatientConsultation>().Where(x => x.PatientProfileId == patient && x.DoctorProfileId == doctor && x.Status == "OPEN")
            .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
        return id.HasValue ? await Get(patient, id.Value, ct) : null;
    }
    public async Task<PatientConsultationContext> Get(Guid patient, Guid id, CancellationToken ct)
    {
        var doctor = await Patient(patient, false, ct);
        var session = await db.Set<PatientConsultation>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.PatientProfileId == patient && x.DoctorProfileId == doctor, ct)
            ?? throw new ApiException(404, "Consulta no disponible para este paciente y profesional.");
        await Assignment(doctor, session.CenterId, null, ct);
        var doctorName = await db.DoctorProfiles.Where(x => x.Id == doctor).Select(x => x.User.FirstName + " " + x.User.LastName).SingleAsync(ct);
        var centerName = await db.Centers.Where(x => x.Id == session.CenterId).Select(x => x.Name).SingleAsync(ct);
        var specialtyName = session.SpecialtyId.HasValue ? await db.Specialties.Where(x => x.Id == session.SpecialtyId).Select(x => x.Name).SingleAsync(ct) : null;
        var treatments = await (from e in db.Set<ClinicalEncounter>().AsNoTracking()
            join episode in db.Set<TreatmentEpisode>() on e.TreatmentEpisodeId equals episode.Id
            where e.PatientConsultationId == session.Id && e.PatientProfileId == patient && e.DoctorProfileId == doctor
            orderby e.CreatedAt, e.Id
            select new ConsultationTreatmentDto(e.Id, episode.Id, episode.Title, e.Status, episode.Description)).ToArrayAsync(ct);
        var soap = await db.Set<SoapNote>().AsNoTracking().Where(n => n.ClinicalEncounterId == session.ActiveEncounterId)
            .Select(n => new SoapDto(n.Id, n.Subjective, n.Objective, n.Assessment, n.Plan, n.Status, n.Revision, n.SignedAt, n.SignedByUserId)).SingleOrDefaultAsync(ct);
        return new(session.Id, patient, doctor, doctorName, session.CenterId, centerName, session.SpecialtyId, specialtyName,
            session.ConsultationType, session.Reason, session.ClinicalAt, session.StartedAt, session.EndedAt, session.Status,
            session.Revision, session.ActiveEncounterId, treatments, soap);
    }
    public Task<PatientConsultationContext> Create(Guid patient, PatientConsultationCreateInput input, CancellationToken ct) => access.Write(async () => {
        var doctor = await Patient(patient, true, ct);
        if (input.IdempotencyKey == Guid.Empty) throw new ApiException(400, "Se requiere una clave de registro válida.");
        var previous = await db.Set<PatientConsultation>().SingleOrDefaultAsync(x => x.DoctorProfileId == doctor && x.IdempotencyKey == input.IdempotencyKey, ct);
        if (previous != null) {
            if (previous.PatientProfileId != patient) throw new ApiException(409, "La clave de registro ya pertenece a otra consulta.");
            return await Get(patient, previous.Id, ct);
        }
        if (!Types.Contains(input.ConsultationType) || input.ClinicalDate.Year < 1900 || input.ClinicalDate > DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-4)))
            throw new ApiException(400, "El tipo o la fecha clínica no son válidos.");
        if (input.Treatments == null || input.Treatments.Length is < 1 or > 20 || input.ActiveTreatmentIndex < 0 || input.ActiveTreatmentIndex >= input.Treatments.Length)
            throw new ApiException(400, "Selecciona entre uno y veinte tratamientos y un tratamiento activo válido.");
        if (await db.Set<PatientConsultation>().AnyAsync(x => x.PatientProfileId == patient && x.DoctorProfileId == doctor && x.Status == "OPEN", ct))
            throw new ApiException(409, "Ya tienes una consulta activa para este paciente. Reanúdala antes de crear otra.");
        await Assignment(doctor, input.CenterId, input.SpecialtyId, ct);
        await scope.SealPatientBaseline(patient, doctor);
        var clinicalAt = new DateTimeOffset(input.ClinicalDate.ToDateTime(input.ClinicalTime), TimeSpan.FromHours(-4)).UtcDateTime;
        var session = new PatientConsultation { PatientProfileId = patient, DoctorProfileId = doctor, CenterId = input.CenterId,
            SpecialtyId = input.SpecialtyId, ConsultationType = input.ConsultationType, Reason = Text(input.Reason, "Motivo"), ClinicalAt = clinicalAt, IdempotencyKey = input.IdempotencyKey };
        db.Add(session); await db.SaveChangesAsync(ct);
        var children = new List<ClinicalEncounter>();
        foreach (var treatment in input.Treatments) children.Add(await AddChild(session, treatment, ct));
        await db.SaveChangesAsync(ct);
        session.ActiveEncounterId = children[input.ActiveTreatmentIndex].Id;
        support.Audit("patient_consultation_started", "PatientConsultation", session.Id, metadata: new { PatientId = patient, TreatmentCount = children.Count });
        await db.SaveChangesAsync(ct);
        return await Get(patient, session.Id, ct);
    });
    private async Task<ClinicalEncounter> AddChild(PatientConsultation session, ConsultationTreatmentInput input, CancellationToken ct)
    {
        TreatmentEpisode episode;
        if (input.EpisodeId.HasValue) {
            if (!string.IsNullOrWhiteSpace(input.Title) || !string.IsNullOrWhiteSpace(input.Description)) throw new ApiException(400, "Un tratamiento existente se vincula sin sobrescribir sus datos.");
            episode = await db.Set<TreatmentEpisode>().SingleOrDefaultAsync(x => x.Id == input.EpisodeId && x.PatientProfileId == session.PatientProfileId && x.PrimaryDoctorProfileId == session.DoctorProfileId && x.Status == "OPEN", ct)
                ?? throw new ApiException(404, "Tratamiento abierto no disponible para este paciente y profesional.");
        } else {
            episode = new TreatmentEpisode { PatientProfileId = session.PatientProfileId, PrimaryDoctorProfileId = session.DoctorProfileId,
                Title = Text(input.Title, "Nombre del tratamiento", 200), Description = string.IsNullOrWhiteSpace(input.Description) ? null : Text(input.Description, "Descripción") };
            db.Add(episode);
            support.Audit("treatment_episode_created", "TreatmentEpisode", episode.Id);
        }
        if (db.Set<ClinicalEncounter>().Local.Any(e => e.PatientConsultationId == session.Id && e.TreatmentEpisodeId == episode.Id) ||
            await db.Set<ClinicalEncounter>().AnyAsync(e => e.PatientConsultationId == session.Id && e.TreatmentEpisodeId == episode.Id, ct))
            throw new ApiException(400, "El tratamiento ya está incluido en la consulta.");
        var review = await db.Set<PatientMedicalHistoryReview>().Where(x => x.PatientProfileId == session.PatientProfileId)
            .OrderByDescending(x => x.ReviewedAt).ThenByDescending(x => x.Id).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
        var child = new ClinicalEncounter { AppointmentId = null, PatientConsultationId = session.Id, TreatmentEpisodeId = episode.Id,
            PatientProfileId = session.PatientProfileId, DoctorProfileId = session.DoctorProfileId, MedicalHistoryReviewId = review };
        db.Add(child); db.Add(new SoapNote { ClinicalEncounterId = child.Id });
        return child;
    }
    private async Task<PatientConsultation> Mutable(Guid patient, Guid id, long revision, CancellationToken ct)
    {
        var doctor = await Patient(patient, true, ct);
        var session = await db.Set<PatientConsultation>().SingleOrDefaultAsync(x => x.Id == id && x.PatientProfileId == patient && x.DoctorProfileId == doctor, ct)
            ?? throw new ApiException(404, "Consulta no disponible para este paciente y profesional.");
        if (session.Status != "OPEN" || session.Revision != revision) throw new ApiException(409, "La consulta cambió o está finalizada. Recarga antes de continuar.");
        await Assignment(doctor, session.CenterId, session.SpecialtyId, ct);
        await scope.Resolve(patient, requestedEncounterId: session.ActiveEncounterId);
        return session;
    }
    public Task<PatientConsultationContext> AddTreatment(Guid patient, Guid id, ConsultationAddTreatmentInput input, CancellationToken ct) => access.Write(async () => {
        var session = await Mutable(patient, id, input.ExpectedRevision, ct);
        if (await db.Set<ClinicalEncounter>().CountAsync(e => e.PatientConsultationId == id, ct) >= 20) throw new ApiException(400, "La consulta admite como máximo veinte tratamientos.");
        var child = await AddChild(session, new(input.EpisodeId, input.Title, input.Description), ct);
        session.Revision++;
        support.Audit("patient_consultation_treatment_added", "PatientConsultation", id, metadata: new { EncounterId = child.Id });
        await db.SaveChangesAsync(ct); return await Get(patient, id, ct);
    });
    public Task<PatientConsultationContext> Select(Guid patient, Guid id, ConsultationSelectTreatmentInput input, CancellationToken ct) => access.Write(async () => {
        var session = await Mutable(patient, id, input.ExpectedRevision, ct);
        if (!await db.Set<ClinicalEncounter>().AnyAsync(e => e.Id == input.EncounterId && e.PatientConsultationId == id && e.PatientProfileId == patient && e.DoctorProfileId == session.DoctorProfileId && e.Status == "OPEN", ct))
            throw new ApiException(404, "Tratamiento no disponible en esta consulta.");
        if (session.ActiveEncounterId != input.EncounterId) {
            if (session.ActiveEncounterId.HasValue) await scope.SealCharts([session.ActiveEncounterId.Value], session.DoctorProfileId);
            session.ActiveEncounterId = input.EncounterId; session.Revision++; support.Audit("patient_consultation_treatment_selected", "PatientConsultation", id);
        }
        await db.SaveChangesAsync(ct); return await Get(patient, id, ct);
    });
    public Task<PatientConsultationContext> Complete(Guid patient, Guid id, ConsultationRevisionInput input, CancellationToken ct) => access.Write(async () => {
        var session = await Mutable(patient, id, input.ExpectedRevision, ct);
        var now = DateTime.UtcNow;
        await scope.SealCharts(await db.Set<ClinicalEncounter>().Where(e => e.PatientConsultationId == id).Select(e => e.Id).ToArrayAsync(ct), session.DoctorProfileId);
        foreach (var child in await db.Set<ClinicalEncounter>().Where(e => e.PatientConsultationId == id && e.Status == "OPEN").ToArrayAsync(ct)) {
            child.Status = "COMPLETED"; child.EndedAt = now; child.UpdatedAt = now;
        }
        session.Status = "COMPLETED"; session.EndedAt = now; session.Revision++;
        support.Audit("patient_consultation_completed", "PatientConsultation", id);
        await db.SaveChangesAsync(ct); return await Get(patient, id, ct);
    });
    public Task<PatientConsultationContext> SaveSoap(Guid patient, Guid id, ConsultationSoapInput input, CancellationToken ct) => access.Write(async () => {
        var session = await Mutable(patient, id, input.ExpectedRevision, ct);
        if (session.ActiveEncounterId != input.EncounterId) throw new ApiException(409, "El tratamiento activo cambió. Tus datos no se han guardado en otra pieza del expediente.");
        var note = await db.Set<SoapNote>().SingleAsync(n => n.ClinicalEncounterId == input.EncounterId, ct);
        if (note.Status == "SIGNED" || note.Revision != input.Revision) throw new ApiException(409, "La nota cambió o ya está firmada. Utiliza una adenda si corresponde.");
        string Field(string? value) => value?.Length > 8000 ? throw new ApiException(400, "La nota supera el límite permitido.") : value ?? "";
        note.Subjective = Field(input.Subjective); note.Objective = Field(input.Objective); note.Assessment = Field(input.Assessment); note.Plan = Field(input.Plan);
        if (input.Sign) {
            Text(note.Subjective, "Subjetivo"); Text(note.Objective, "Objetivo"); Text(note.Assessment, "Evaluación"); Text(note.Plan, "Plan");
            note.Status = "SIGNED"; note.SignedAt = DateTime.UtcNow; note.SignedByUserId = Actor;
        }
        note.Revision++; note.UpdatedAt = DateTime.UtcNow;
        support.Audit(input.Sign ? "soap_note_signed" : "soap_note_saved", "SoapNote", note.Id, metadata: new { ConsultationId = id, EncounterId = input.EncounterId });
        await db.SaveChangesAsync(ct); return await Get(patient, id, ct);
    });
    public Task<PatientConsultationContext> Addendum(Guid patient, Guid id, ConsultationAddendumInput input, CancellationToken ct) => access.Write(async () => {
        var session = await Mutable(patient, id, input.ExpectedRevision, ct);
        if (session.ActiveEncounterId != input.EncounterId) throw new ApiException(409, "El tratamiento activo cambió.");
        var note = await db.Set<SoapNote>().SingleAsync(n => n.ClinicalEncounterId == input.EncounterId, ct);
        if (note.Status != "SIGNED") throw new ApiException(409, "La adenda requiere una nota firmada.");
        var addendum = new SoapAddendum { OriginalEntryId = note.Id, Reason = Text(input.Reason, "Motivo"), Content = Text(input.Content, "Contenido"), CreatedByUserId = Actor };
        db.Add(addendum); support.Audit("soap_addendum_created", "SoapAddendum", addendum.Id);
        await db.SaveChangesAsync(ct); return await Get(patient, id, ct);
    });
}
