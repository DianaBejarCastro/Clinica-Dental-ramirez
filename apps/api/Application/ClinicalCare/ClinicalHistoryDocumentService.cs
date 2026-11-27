using System.Globalization;
using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed class ClinicalHistoryDocumentService(AppDbContext db, ChartingAccess access, IdentitySupport support,
    ClinicalHistoryDocumentRenderer renderer)
{
    public async Task<byte[]> Generate(Guid patientId, bool download, CancellationToken ct, string form = "complete")
    {
        await access.SharedPatient(patientId);
        var data = await Read(patientId, ct);
        ct.ThrowIfCancellationRequested();
        var bytes = renderer.Render(ClinicalDocumentForms.Select(data, form));
        await Audit(patientId, download ? "download" : "view", ct);
        return bytes;
    }

    public async Task RecordEvent(Guid patientId, string action, CancellationToken ct)
    {
        if (action is not ("download" or "print")) throw new ApiException(400, "Acción no válida.");
        await access.SharedPatient(patientId);
        await Audit(patientId, action, ct);
    }
    private async Task Audit(Guid patientId, string action, CancellationToken ct)
    {
        support.Audit($"clinical_history_document_{action}", "PatientProfile", patientId);
        await db.SaveChangesAsync(ct);
    }

    public async Task<ClinicalHistoryDocumentData> SharedHistory(Guid patientId, CancellationToken ct)
    {
        await access.SharedPatient(patientId);
        var result = await Read(patientId, ct);
        await Audit(patientId, "read", ct);
        return result with { Logo = null };
    }
    private async Task<ClinicalHistoryDocumentData> Read(Guid patientId, CancellationToken ct)
    {
        var readingDoctor = await access.Doctor();
        var patient = await db.PatientProfiles.AsNoTracking().Where(x => x.Id == patientId).Select(x => new {
            x.Id, x.User.FirstName, x.User.LastName, x.User.DocumentType, x.User.DocumentNumber,
            x.User.BirthDate, x.User.Gender, x.User.Phone, x.User.Email, x.User.Address,
            x.BloodType, x.EmergencyContactName, x.EmergencyContactPhone, x.Notes
        }).SingleOrDefaultAsync(ct) ?? throw new ApiException(404, "Paciente no disponible.");
        var clinic = await db.Clinics.AsNoTracking().Select(x => new { x.Name, x.Phone, x.Email, x.LogoData }).SingleAsync(ct);
        var sections = new List<ClinicalHistoryDocumentSection>();
        void Add(string title, IEnumerable<string> lines) => sections.Add(new(title, lines.ToArray()));
        Add("01 · Identificación del paciente", [
            $"Nombre: {patient.FirstName} {patient.LastName}", $"Documento: {Text(patient.DocumentType)} · {Text(patient.DocumentNumber)}",
            $"Fecha de nacimiento: {Text(patient.BirthDate?.ToString("dd/MM/yyyy"))} · Sexo registrado: {Text(patient.Gender)}",
            $"Teléfono: {Text(patient.Phone)} · Correo: {Text(patient.Email)}", $"Dirección: {Text(patient.Address)}",
            $"Grupo sanguíneo: {Text(patient.BloodType)}", $"Contacto de emergencia: {Text(patient.EmergencyContactName)} · {Text(patient.EmergencyContactPhone)}",
            $"Observaciones: {Text(patient.Notes)}"]);

        // Each collection is fetched once, scoped to this patient. Never issue queries from rendering loops.
        var reviews = await db.Set<PatientMedicalHistoryReview>().AsNoTracking().Where(x => x.PatientProfileId == patientId).OrderBy(x => x.ReviewedAt).ThenBy(x => x.Id).ToListAsync(ct);
        var reviewIds = reviews.Select(x => x.Id).ToArray();
        var allergies = (await db.Set<PatientAllergyEntry>().AsNoTracking().Where(x => reviewIds.Contains(x.MedicalHistoryReviewId)).ToListAsync(ct)).ToLookup(x => x.MedicalHistoryReviewId);
        var conditions = (await db.Set<PatientConditionEntry>().AsNoTracking().Where(x => reviewIds.Contains(x.MedicalHistoryReviewId)).ToListAsync(ct)).ToLookup(x => x.MedicalHistoryReviewId);
        var medications = (await db.Set<PatientMedicationEntry>().AsNoTracking().Where(x => reviewIds.Contains(x.MedicalHistoryReviewId)).ToListAsync(ct)).ToLookup(x => x.MedicalHistoryReviewId);
        var episodes = await db.Set<TreatmentEpisode>().AsNoTracking().Where(x => x.PatientProfileId == patientId).OrderBy(x => x.StartedAt).ThenBy(x => x.Id).ToListAsync(ct);
        var episodeIds = episodes.Select(x => x.Id).ToArray();
        var anamneses = (await db.Set<TreatmentAnamnesis>().AsNoTracking().Where(x => episodeIds.Contains(x.TreatmentEpisodeId)).OrderBy(x => x.RecordedAt).ToListAsync(ct)).ToLookup(x => x.TreatmentEpisodeId);
        var encounters = await db.Set<ClinicalEncounter>().AsNoTracking().Where(x => x.PatientProfileId == patientId).OrderBy(x => x.StartedAt).ThenBy(x => x.Id).ToListAsync(ct);
        var encounterIds = encounters.Select(x => x.Id).ToArray();
        var ownEncounterIds = encounters.Where(x=>x.DoctorProfileId==readingDoctor).Select(x=>x.Id).ToArray();
        var notes = await db.Set<SoapNote>().AsNoTracking().Where(x => encounterIds.Contains(x.ClinicalEncounterId) &&
            (x.Status == "SIGNED" || ownEncounterIds.Contains(x.ClinicalEncounterId))).ToListAsync(ct);
        var noteIds = notes.Select(x => x.Id).ToArray();
        var addenda = (await db.Set<SoapAddendum>().AsNoTracking().Where(x => noteIds.Contains(x.OriginalEntryId)).OrderBy(x => x.CreatedAt).ToListAsync(ct)).ToLookup(x => x.OriginalEntryId);
        var odontograms = await db.Set<OdontogramExam>().AsNoTracking().Where(x => x.PatientProfileId == patientId).OrderBy(x => x.ClinicalDate).ThenBy(x => x.Id).ToListAsync(ct);
        var periodontal = await db.Set<PeriodontalExam>().AsNoTracking().Where(x => x.PatientProfileId == patientId).OrderBy(x => x.ClinicalDate).ThenBy(x => x.Id).ToListAsync(ct);
        var doctorIds = encounters.Select(x => x.DoctorProfileId).Concat(episodes.Select(x => x.PrimaryDoctorProfileId)).Concat(odontograms.Select(x => x.CreatedByDoctorProfileId)).Concat(periodontal.Select(x => x.CreatedByDoctorProfileId)).Distinct().ToArray();
        var doctors = await db.DoctorProfiles.AsNoTracking().Where(x => doctorIds.Contains(x.Id)).Select(x => new { x.Id, Name = x.User.FirstName + " " + x.User.LastName, x.ProfessionalLicense }).ToDictionaryAsync(x => x.Id, ct);
        var authorIds = reviews.Select(x => x.ReviewedByUserId).Concat(anamneses.SelectMany(x => x).Select(x => x.RecordedByUserId)).Concat(addenda.SelectMany(x => x).Select(x => x.CreatedByUserId)).Concat(notes.Where(x => x.SignedByUserId.HasValue).Select(x => x.SignedByUserId!.Value)).Distinct().ToArray();
        var authors = await db.Users.AsNoTracking().Where(x => authorIds.Contains(x.Id)).Select(x => new { x.Id, Name = x.FirstName + " " + x.LastName }).ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        string Doctor(Guid id) => doctors.TryGetValue(id, out var d) ? $"{d.Name} · Matrícula: {Text(d.ProfessionalLicense)}" : "No registrado";
        string Author(Guid id) => authors.GetValueOrDefault(id, "No registrado");
        var first = encounters.OrderBy(x => x.StartedAt).ThenBy(x => x.CreatedAt).FirstOrDefault();
        Add("Primer odontólogo que atendió al paciente", [first is null ? "No determinado" : Doctor(first.DoctorProfileId) + " · " + Date(first.StartedAt)]);
        var lines = new List<string>();
        var states = reviews.ToDictionary(x => x.Id);
        foreach (var review in reviews)
        {
            lines.Add($"Revisión {Date(review.ReviewedAt)} · {Author(review.ReviewedByUserId)} · Ref. {review.Id}");
            if (review.StateReviewId is { } source)
            {
                lines.Add($"Sin cambios declarados; estado clínico referenciado: {source}. Observaciones: {Text(review.Notes)}");
                if (!states.ContainsKey(source)) lines.Add("Estado de referencia no disponible en este expediente.");
                continue;
            }
            lines.Add(review.NoKnownAllergies ? "Alergias: sin alergias conocidas, declarado en esta revisión." : "Alergias: " + (allergies[review.Id].Any() ? "registradas a continuación." : "No registrado."));
            lines.AddRange(allergies[review.Id].Select(x => $"Alergia: {x.Name} · Reacción: {Text(x.Reaction)} · Gravedad: {Text(x.Severity)} · Activa: {Yes(x.IsCurrentlyActive)}"));
            lines.AddRange(conditions[review.Id].Select(x => $"Antecedente: {x.ConditionName} · {Text(x.Details)} · Activo: {Yes(x.IsCurrentlyActive)}"));
            if (!conditions[review.Id].Any()) lines.Add("Antecedentes médicos: No registrado.");
            lines.AddRange(medications[review.Id].Select(x => $"Medicación: {x.MedicationName} · Dosis: {Text(x.Dose)} · Frecuencia: {Text(x.Frequency)} · Motivo: {Text(x.Reason)} · Activa: {Yes(x.IsCurrentlyActive)}"));
            if (!medications[review.Id].Any()) lines.Add("Medicación: No registrado.");
            lines.Add($"Observaciones: {Text(review.Notes)}");
        }
        Add("02 · Antecedentes médicos y revisiones", lines);
        lines = [];
        foreach (var episode in episodes)
        {
            lines.Add($"{Date(episode.StartedAt)} · {episode.Title} · Estado: {Status(episode.Status)} · Ref. {episode.Id}");
            lines.Add($"Profesional responsable: {Doctor(episode.PrimaryDoctorProfileId)} · Cierre: {Date(episode.CompletedAt)}");
            foreach (var a in anamneses[episode.Id])
            {
                lines.Add($"Anamnesis {Date(a.RecordedAt)} · {Author(a.RecordedByUserId)}\nMotivo: {Text(a.ChiefComplaint)}\nDolor desde: {Text(a.PainSince)} · Intensidad: {Number(a.PainIntensity)}");
                lines.Add($"Dolor constante: {Yes(a.IsPainConstant)} · Frío: {Yes(a.ColdSensitivity)} · Calor: {Yes(a.HeatSensitivity)} · Masticación: {Yes(a.PainWhenChewing)} · Despierta por dolor: {Yes(a.WakesFromPain)}");
                lines.Add($"Medicación tomada: {Text(a.PainMedicationTaken)}\nObservaciones iniciales: {Text(a.InitialObservations)}");
            }
            if (!anamneses[episode.Id].Any()) lines.Add("Anamnesis: No registrado.");
        }
        Add("03 · Episodios y anamnesis", lines);
        lines = [];
        var notesByEncounter = notes.ToLookup(x => x.ClinicalEncounterId);
        foreach (var e in encounters)
        {
            lines.Add($"Consulta {Date(e.StartedAt)} · {Status(e.Status)} · Ref. {e.Id}\nProfesional: {Doctor(e.DoctorProfileId)}\nEpisodio: {e.TreatmentEpisodeId} · Revisión médica: {e.MedicalHistoryReviewId}\nFinalización: {Date(e.EndedAt)}");
            foreach (var n in notesByEncounter[e.Id].OrderBy(x => x.CreatedAt))
            {
                lines.Add($"SOAP · {Status(n.Status)} · Revisión {n.Revision} · Actualizada: {Date(n.UpdatedAt)}\nFirma registrada: {Date(n.SignedAt)} · { (n.SignedByUserId.HasValue ? Author(n.SignedByUserId.Value) : "No registrado")}");
                lines.Add($"Subjetivo\n{Text(n.Subjective)}"); lines.Add($"Objetivo\n{Text(n.Objective)}");
                lines.Add($"Evaluación\n{Text(n.Assessment)}"); lines.Add($"Plan\n{Text(n.Plan)}");
                lines.AddRange(addenda[n.Id].Select(a => $"Adenda {Date(a.CreatedAt)} · {Author(a.CreatedByUserId)}\nMotivo: {Text(a.Reason)}\n{Text(a.Content)}"));
            }
            if (!notesByEncounter[e.Id].Any()) lines.Add("SOAP: No registrado.");
        }
        Add("04 · Evolución clínica y adendas", lines);
        var chartGraphics = await AddCharts(odontograms, periodontal, Doctor, Add, ct);
        var plans = await db.Set<TreatmentPlan>().AsNoTracking().Where(x => episodeIds.Contains(x.TreatmentEpisodeId)).OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).ToListAsync(ct);
        var planIds = plans.Select(x => x.Id).ToArray();
        // Project only clinical fields: prices, balances and payments are never loaded.
        var items = (await db.Set<TreatmentPlanItem>().AsNoTracking().Where(x => planIds.Contains(x.TreatmentPlanId)).OrderBy(x => x.DisplayOrder).Select(x => new { x.TreatmentPlanId, x.ProcedureName, x.Description, x.ToothNumber, x.ToothSurface, x.Quantity, x.Status, x.UpdatedAt }).ToListAsync(ct)).ToLookup(x => x.TreatmentPlanId);
        lines = [];
        foreach (var plan in plans)
        {
            lines.Add($"{Date(plan.CreatedAt)} · {plan.Title} · {Status(plan.Status)}\nEpisodio: {plan.TreatmentEpisodeId} · Aceptación: {Date(plan.AcceptedAt)} · Actualización: {Date(plan.UpdatedAt)}");
            lines.AddRange(items[plan.Id].Select(x => $"{x.ProcedureName} · {Status(x.Status)} · Cantidad: {x.Quantity}\nPieza: {Number(x.ToothNumber)} · Superficie: {Text(x.ToothSurface)}\n{Text(x.Description)} · Actualizado: {Date(x.UpdatedAt)}"));
            if (!items[plan.Id].Any()) lines.Add("Procedimientos: No registrado.");
        }
        Add("07 · Planes de tratamiento", lines);
        var studies = await db.Set<RadiographStudy>().AsNoTracking().Where(x => x.PatientProfileId == patientId && x.Status == "READY").OrderBy(x => x.AcquiredOn).ThenBy(x => x.Id).Select(x => new { x.Id, x.StudyType, x.AcquiredOn, x.UploadedAt, x.Region, x.DentalToothId, x.Notes, x.Findings, x.ClinicalEncounterId, Author = db.Users.Where(u=>u.Id==x.UploadedByUserId).Select(u=>u.FirstName+" "+u.LastName).FirstOrDefault() }).ToListAsync(ct);
        var studyIds = studies.Select(x=>x.Id).ToArray();
        var files = (await db.Set<RadiographFile>().AsNoTracking().Where(x=>studyIds.Contains(x.StudyId))
            .Select(x=>new{x.StudyId,x.FileName,x.MimeType,x.SizeBytes,x.Width,x.Height}).ToArrayAsync(ct)).ToLookup(x=>x.StudyId);
        var toothCodes = await db.Set<DentalTooth>().AsNoTracking().ToDictionaryAsync(x=>x.Id,x=>x.FdiCode,ct);
        Add("08 · Estudios radiográficos", studies.Select(x => $"{x.AcquiredOn:dd/MM/yyyy} · {Status(x.StudyType)} · Ref. {x.Id}\nRegión: {Text(x.Region)} · Pieza FDI: {(x.DentalToothId.HasValue && toothCodes.TryGetValue(x.DentalToothId.Value,out var code)?code.ToString():"No registrado")} · Consulta: {Text(x.ClinicalEncounterId?.ToString())}\nHallazgos: {Text(x.Findings)}\nObservaciones: {Text(x.Notes)}\nRegistro: {Date(x.UploadedAt)} · {Text(x.Author)}\n" + string.Join("\n",files[x.Id].Select(f=>$"Archivo: {f.FileName} · {f.MimeType} · {f.SizeBytes} bytes · {f.Width} × {f.Height}"))));
        Add("Cronología de atención", encounters.OrderBy(x=>x.StartedAt).ThenBy(x=>x.CreatedAt).Select(x=>$"{Date(x.StartedAt)} · Consulta · {Doctor(x.DoctorProfileId)} · {Status(x.Status)} · Registrada: {Date(x.CreatedAt)}"));
        Add("09 · Alcance del documento", ["Los registros se presentan cronológicamente dentro de cada sección. Las referencias permiten vincular episodios, consultas y revisiones sin duplicar notas clínicas. Horas mostradas en America/La_Paz (hora Bolivia); fechas sin hora conservadas como fueron registradas.", "Los estudios radiográficos incluyen metadatos clínicos disponibles; las imágenes se consultan por separado. No se incluyen datos financieros."]);
        var careAppointments = await db.Appointments.AsNoTracking()
            .Where(a => a.PatientId == patientId && a.DoctorId == readingDoctor &&
                (a.Status == "SCHEDULED" || a.Status == "CONFIRMED" || a.Status == "IN_PROGRESS"))
            .Where(a => !db.Set<ClinicalEncounter>().Any(e => e.AppointmentId == a.Id && e.Status != "OPEN"))
            .OrderByDescending(a => a.AppointmentDate).ThenBy(a => a.StartTime)
            .Select(a => new { a.Id, a.AppointmentDate, a.StartTime }).ToArrayAsync(ct);
        var plansByEpisode = plans.ToLookup(p => p.TreatmentEpisodeId);
        return new(clinic.Name, $"Teléfono: {Text(clinic.Phone)} · Correo: {Text(clinic.Email)}", clinic.LogoData,
            $"{patient.FirstName} {patient.LastName}", patientId, DateTime.UtcNow, sections)
        {
            Charts = chartGraphics,
            Treatments = episodes.OrderByDescending(e => e.StartedAt).Select(e => new ClinicalTreatmentEpisode(
                e.Id, e.Title, e.Status, Doctor(e.PrimaryDoctorProfileId), e.StartedAt, e.CompletedAt,
                plansByEpisode[e.Id].Select(p => new ClinicalTreatmentPlan(p.Id, p.Title, p.Status,
                    p.CreatedAt, p.UpdatedAt, items[p.Id].Select(i => new ClinicalTreatmentProcedure(
                        i.ProcedureName, i.Description, i.ToothNumber, i.ToothSurface, i.Quantity, i.Status, i.UpdatedAt)).ToArray())).ToArray())).ToArray(),
            CareAppointments = careAppointments.Select(a => new ClinicalCareAppointment(a.Id,
                a.AppointmentDate.ToString("yyyy-MM-dd"), a.StartTime.ToString("HH:mm"),
                encounters.FirstOrDefault(e => e.AppointmentId == a.Id)?.TreatmentEpisodeId)).ToArray()
        };
    }

    private async Task<IReadOnlyList<ClinicalDocumentChart>> AddCharts(List<OdontogramExam> odontograms, List<PeriodontalExam> periodontal,
        Func<Guid, string> doctor, Action<string, IEnumerable<string>> add, CancellationToken ct)
    {
        var graphics = new List<ClinicalDocumentChart>();
        var toothCatalog = await db.Set<DentalTooth>().AsNoTracking().OrderBy(x=>x.DisplayOrder).ToArrayAsync(ct);
        var ids = odontograms.Select(x => x.Id).ToArray();
        var findings = await db.Set<OdontogramFinding>().AsNoTracking().Where(x => ids.Contains(x.OdontogramExamId)).OrderBy(x => x.DentalToothId).ToListAsync(ct);
        var findingIds = findings.Select(x => x.Id).ToArray();
        var surfaces = (await (from link in db.Set<OdontogramFindingSurface>().AsNoTracking() join surface in db.Set<DentalSurface>() on link.DentalSurfaceId equals surface.Id where findingIds.Contains(link.OdontogramFindingId) orderby surface.DisplayOrder select new { link.OdontogramFindingId, surface.Name }).ToListAsync(ct)).ToLookup(x => x.OdontogramFindingId);
        var types = await db.Set<OdontogramFindingType>().AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var teeth = await db.Set<DentalTooth>().AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.FdiCode, ct);
        string Tooth(int id) => teeth.TryGetValue(id, out var fdi) ? fdi.ToString(CultureInfo.InvariantCulture) : $"Identificador {id}";
        string Exam(IChartExam e) => $"{Date(e.ClinicalDate)} · {Status(e.Status)} · Dentición: {Status(e.DentitionMode)} · Revisión: {e.Revision}\nProfesional: {doctor(e.CreatedByDoctorProfileId)}\nExamen: {e.Id} · Consulta: {Text(e.ClinicalEncounterId?.ToString())}\nExamen previo: {Text(e.PreviousExamId?.ToString())} · Finalización: {Date(e.FinalizedAt)}\nObservaciones: {Text(e.GeneralNotes)}";
        var lines = new List<string>();
        var byExam = findings.ToLookup(x => x.OdontogramExamId);
        foreach (var exam in odontograms)
        {
            graphics.Add(new(Exam(exam), toothCatalog.Where(t =>
                (exam.DentitionMode == "MIXED" || t.DentitionClass == exam.DentitionMode) &&
                (t.IsActive || byExam[exam.Id].Any(f=>f.DentalToothId==t.Id)))
                .Select(t=>new ClinicalDocumentTooth(t.FdiCode,t.Quadrant,t.DisplayOrder,t.ToothType,
                    byExam[exam.Id].Where(f=>f.DentalToothId==t.Id).Select(f=>types.GetValueOrDefault(f.FindingTypeId,"No registrado")).ToArray())).ToArray()));
            lines.Add(Exam(exam));
            lines.AddRange(byExam[exam.Id].Select(x => $"Pieza FDI {Tooth(x.DentalToothId)} · {types.GetValueOrDefault(x.FindingTypeId, "No registrado")}\nSuperficies: {(surfaces[x.Id].Any() ? string.Join(", ", surfaces[x.Id].Select(s => s.Name)) : "Pieza completa / sin superficie registrada")}\nObservación: {Text(x.Observation)}"));
            if (!byExam[exam.Id].Any()) lines.Add("Hallazgos: No registrado. Las piezas sin registro no se consideran evaluadas.");
        }
        add("05 · Odontogramas", lines);
        var periodontalIds = periodontal.Select(x => x.Id).ToArray();
        var sites = await db.Set<PeriodontalSite>().AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        var measurements = (await db.Set<PeriodontalSiteMeasurement>().AsNoTracking().Where(x => periodontalIds.Contains(x.PeriodontalExamId)).OrderBy(x => x.DentalToothId).ThenBy(x => x.PeriodontalSiteId).ToListAsync(ct)).ToLookup(x => x.PeriodontalExamId);
        var mobility = (await db.Set<PeriodontalToothAssessment>().AsNoTracking().Where(x => periodontalIds.Contains(x.PeriodontalExamId)).OrderBy(x => x.DentalToothId).ToListAsync(ct)).ToLookup(x => x.PeriodontalExamId);
        var furcations = (await db.Set<PeriodontalFurcationAssessment>().AsNoTracking().Where(x => periodontalIds.Contains(x.PeriodontalExamId)).OrderBy(x => x.DentalToothId).ThenBy(x => x.Location).ToListAsync(ct)).ToLookup(x => x.PeriodontalExamId);
        lines = [];
        foreach (var exam in periodontal)
        {
            lines.Add(Exam(exam));
            lines.Add("Profundidad de sondaje (PS), margen gingival (MG) y nivel de inserción calculado (NIC = PS + MG) en mm. Sitios sin registro: No evaluado.");
            lines.AddRange(measurements[exam.Id].Select(x => $"FDI {Tooth(x.DentalToothId)} · {sites.GetValueOrDefault(x.PeriodontalSiteId, "No registrado")} · PS: {Number(x.ProbingDepthMm)} · MG: {Number(x.GingivalMarginMm)} · NIC: {Number(x.ProbingDepthMm + x.GingivalMarginMm)}\nSangrado: {Yes(x.BleedingOnProbing)} · Placa: {Yes(x.Plaque)} · Supuración: {Yes(x.Suppuration)} · {Text(x.Observation)}"));
            lines.AddRange(mobility[exam.Id].Select(x => $"FDI {Tooth(x.DentalToothId)} · Movilidad: {Number(x.MobilityGrade)} · {Text(x.Observation)}"));
            lines.AddRange(furcations[exam.Id].Select(x => $"FDI {Tooth(x.DentalToothId)} · Furca {Status(x.Location)} · Grado {x.Grade} · {Text(x.Observation)}"));
            if (!measurements[exam.Id].Any() && !mobility[exam.Id].Any() && !furcations[exam.Id].Any()) lines.Add("Mediciones periodontales: No evaluado.");
        }
        add("06 · Periodontogramas", lines);
        return graphics;
    }
    private static string Text(string? text) => string.IsNullOrWhiteSpace(text) ? "No registrado" : text;
    private static string Date(DateTime? date) => ClinicalDocumentDates.Format(date);
    private static string Yes(bool? value) => value.HasValue ? (value.Value ? "Sí" : "No (registrado)") : "No evaluado";
    private static string Number(object? value) => value is null ? "No evaluado" : Convert.ToString(value, CultureInfo.InvariantCulture)!;
    private static string Status(string value) => value switch {
        "DRAFT" => "Borrador", "FINALIZED" => "Finalizado", "SIGNED" => "Firmado", "OPEN" => "Abierto",
        "COMPLETED" => "Completado", "CANCELLED" => "Cancelado", "ACCEPTED" => "Aceptado", "PROPOSED" => "Propuesto",
        "IN_PROGRESS" => "En curso", "PERMANENT" => "Permanente", "PRIMARY" => "Temporal", "MIXED" => "Mixta",
        "BUCCAL" => "Vestibular", "LINGUAL_PALATAL" => "Lingual/palatina", "MESIAL" => "Mesial", "DISTAL" => "Distal", _ => value };
}
