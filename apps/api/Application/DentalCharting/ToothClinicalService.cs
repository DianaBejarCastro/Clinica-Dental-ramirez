using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.DTOs.DentalCharting;
using ClinicaRamirez.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.DentalCharting;

public sealed class ToothClinicalService(AppDbContext db, ChartingAccess access, IdentitySupport support,
    ChartExamStore<OdontogramExam> exams, OdontogramService odontograms, ConsultationWriteScope consultationScope)
{
    private async Task Permission(string code)
    {
        if (!await db.UserRoles.AnyAsync(r => r.UserId == support.Actor && r.Role.IsActive &&
            r.Role.RolePermissions.Any(p => p.Permission.Code == code)))
            throw new ApiException(403, "No tienes permiso para esta operación clínica.");
    }
    private async Task<DentalTooth> Tooth(Guid patient, int tooth)
    {
        await Permission("clinical_history.view"); await access.SharedPatient(patient);
        return await db.Set<DentalTooth>().AsNoTracking().SingleOrDefaultAsync(t => t.Id == tooth && t.IsActive)
            ?? throw new ApiException(404, "Pieza dental no disponible.");
    }
    private Task<OdontogramExam?> Latest(Guid patient) => db.Set<OdontogramExam>()
        .Where(e => e.PatientProfileId == patient && !db.Set<OdontogramExam>().Any(n => n.PreviousExamId == e.Id))
        .OrderByDescending(e => e.CreatedAt).FirstOrDefaultAsync();

    public async Task<ToothClinicalContext> Get(Guid patient, int toothId)
    {
        var tooth = await Tooth(patient, toothId); var doctor = await access.Doctor(); var latest = await Latest(patient);
        var active = await db.PatientProfiles.AnyAsync(p => p.Id == patient && p.IsActive && p.User.IsActive);
        var consultation = await consultationScope.Resolve(patient);
        var direct = consultation != null || await db.Appointments.AnyAsync(a => a.PatientId == patient && a.DoctorId == doctor);
        var permitted = await db.UserRoles.AnyAsync(r => r.UserId == support.Actor && r.Role.IsActive &&
            r.Role.RolePermissions.Any(p => p.Permission.Code == "clinical_history.update"));
        var canCreate = await db.UserRoles.AnyAsync(r => r.UserId == support.Actor && r.Role.IsActive &&
            r.Role.RolePermissions.Any(p => p.Permission.Code == "clinical_history.create"));
        var reason = !permitted ? "No tienes permiso para registrar hallazgos." : !active ? "El paciente está inactivo."
            : !direct ? "El registro requiere una cita propia con este paciente."
            : (latest is null || latest.Status == "FINALIZED") && !canCreate ? "No tienes permiso para crear una nueva versión del odontograma."
            : latest is { Status: "DRAFT" } && latest.CreatedByDoctorProfileId != doctor ? "El borrador actual pertenece a otro odontólogo; debe finalizarlo su autor antes de registrar una nueva versión." : null;
        return new(tooth.Id, tooth.FdiCode, latest is null ? null : await odontograms.Get(latest.Id), reason is null, reason);
    }

    public Task<OdontogramDetail> Save(Guid patient, int toothId, ToothSaveInput input) =>
        SaveBatch(patient, new(input.ExpectedExamId, input.ExpectedRevision, input.DentitionMode, [new(toothId, input.Findings)]));

    public async Task<OdontogramDetail> SaveBatch(Guid patient, ToothBatchSaveInput input)
    {
        await Permission("clinical_history.update");
        if (input.Teeth is null || input.Teeth.Length is < 1 or > 52 || input.Teeth.Any(t => t is null || t.Findings is null || t.Findings.Length > 312 || t.Findings.Any(f => f is null)) || input.Teeth.Select(t => t.ToothId).Distinct().Count() != input.Teeth.Length)
            throw new ApiException(400, "Selecci\u00f3n de piezas o hallazgos inv\u00e1lida.");
        var selectedTeeth = input.Teeth.Select(t => t.ToothId).Order().ToArray();
        foreach (var tooth in selectedTeeth) await Tooth(patient, tooth);
        Guid saved = default;
        await access.Write(async () => {
            var consultation = await consultationScope.Resolve(patient, true);
            if (consultation is null) await access.Patient(patient);
            if (!await db.PatientProfiles.AnyAsync(p => p.Id == patient && p.IsActive && p.User.IsActive))
                throw new ApiException(409, "El paciente está inactivo.");
            var latest = await Latest(patient);
            if (latest?.Id != input.ExpectedExamId || latest?.Revision != input.ExpectedRevision)
                throw new ApiException(409, "El odontograma cambió. Recarga la pieza antes de guardar.");
            if (consultation != null && latest is { Status: "DRAFT" } && latest.ClinicalEncounterId != consultation.Id)
            {
                if (latest.CreatedByDoctorProfileId != consultation.DoctorProfileId)
                    throw new ApiException(403, "El borrador pertenece a otro odontólogo; su autor debe finalizarlo.");
                latest.Status = "FINALIZED"; latest.FinalizedAt = DateTime.UtcNow;
                latest.FinalizedByDoctorProfileId = consultation.DoctorProfileId;
                ChartExamStore<OdontogramExam>.Changed(latest);
                access.Audit("consultation_chart_snapshot_preserved", latest);
            }
            if (latest is null || latest.Status == "FINALIZED") await Permission("clinical_history.create");
            ChartingAccess.Mode(input.DentitionMode);
            await access.ValidateTeeth(selectedTeeth, input.DentitionMode);
            if (latest is not null && input.DentitionMode != latest.DentitionMode && input.DentitionMode != "MIXED")
                throw new ApiException(409, "Conserva la dentición del odontograma vigente para registrar esta pieza.");
            if (latest is null)
                latest = await exams.Create(patient, new(input.DentitionMode, DateTimeOffset.UtcNow, consultation?.Id, null));
            else if (latest.Status == "FINALIZED")
            {
                var previous = await odontograms.Get(latest.Id);
                var next = await exams.Version(latest.Id, new(DateTimeOffset.UtcNow, consultation?.Id), (_, following) => {
                    foreach (var old in previous.Findings)
                    {
                        var finding = new OdontogramFinding { OdontogramExamId = following.Id, DentalToothId = old.DentalToothId,
                            FindingTypeId = old.FindingTypeId, Observation = old.Observation, TreatmentStage = old.TreatmentStage, Material = old.Material, ClinicalStatus = old.ClinicalStatus };
                        db.Add(finding);
                        foreach (var surface in old.SurfaceIds) db.Add(new OdontogramFindingSurface { OdontogramFindingId = finding.Id, DentalSurfaceId = surface });
                    }
                    return Task.CompletedTask;
                });
                latest = next.Exam;
                access.Audit("odontogram_version_created", latest);
            }
            await db.SaveChangesAsync(); // Make newly created exam/copy visible inside this same transaction.
            var context = await odontograms.Get(latest.Id);
            var findings = context.Findings.Where(f => !selectedTeeth.Contains(f.DentalToothId))
                .Select(f => new FindingInput(f.DentalToothId, f.FindingTypeId, f.SurfaceIds, f.Observation, f.TreatmentStage, f.Material, f.ClinicalStatus))
                .Concat(input.Teeth.SelectMany(t => t.Findings.Select(f => new FindingInput(t.ToothId, f.FindingTypeId, f.SurfaceIds, f.Observation, f.TreatmentStage, f.Material, f.ClinicalStatus)))).ToArray();
            await odontograms.UpdateInsideTransaction(latest.Id, new(latest.Revision, input.DentitionMode, latest.GeneralNotes, findings), selectedTeeth);
            saved = latest.Id;
            return true;
        });
        return await odontograms.Get(saved);
    }

    private sealed class HistoryIndex
    {
        public Guid Id { get; set; }
        public Guid ExamId { get; set; }
        public DateTime Date { get; set; }
        public bool Legacy { get; set; }
    }

    public async Task<ToothHistoryPage> History(Guid patient, int toothId, DateOnly? from, DateOnly? to, int page, int pageSize)
    {
        await Tooth(patient, toothId);
        if (page < 1 || pageSize is < 1 or > 100 || (long)(page - 1) * pageSize > int.MaxValue || from > to || to == DateOnly.MaxValue)
            throw new ApiException(400, "Filtro de fechas o paginación inválido.");
        var changes = db.Set<ToothChange>().AsNoTracking().Where(c => c.DentalToothId == toothId &&
            db.Set<OdontogramExam>().Any(e => e.Id == c.OdontogramExamId && e.PatientProfileId == patient));
        var legacy = db.Set<OdontogramExam>().AsNoTracking().Where(e => e.PatientProfileId == patient &&
            !db.Set<ToothChange>().Any(c => c.OdontogramExamId == e.Id && c.DentalToothId == toothId) &&
            db.Set<OdontogramFinding>().Any(f => f.DentalToothId == toothId && (f.OdontogramExamId == e.Id || f.OdontogramExamId == e.PreviousExamId)));
        var indices = changes.Select(c => new HistoryIndex { Id = c.Id, ExamId = c.OdontogramExamId, Date = c.RecordedAt, Legacy = false })
            .Concat(legacy.Select(e => new HistoryIndex { Id = e.Id, ExamId = e.Id, Date = e.ClinicalDate, Legacy = true }));
        // Bolivia has UTC-4 all year. End date includes its entire local calendar day.
        if (from.HasValue)
        {
            var beginning = DateTime.SpecifyKind(from.Value.ToDateTime(TimeOnly.MinValue).AddHours(4), DateTimeKind.Utc);
            indices = indices.Where(i => i.Date >= beginning);
        }
        if (to.HasValue)
        {
            var end = DateTime.SpecifyKind(to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(4), DateTimeKind.Utc);
            indices = indices.Where(i => i.Date < end);
        }
        var total = await indices.CountAsync();
        var entries = await indices.OrderByDescending(i => i.Date).ThenByDescending(i => i.Id).Skip((page - 1) * pageSize).Take(pageSize).ToArrayAsync();
        var ids = entries.Where(i => !i.Legacy).Select(i => i.Id).ToArray();
        var events = await db.Set<ToothChange>().AsNoTracking().Include(c => c.Findings).ThenInclude(f => f.Surfaces)
            .Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        var examIds = entries.Select(i => i.ExamId).Distinct().ToArray();
        var examMap = await db.Set<OdontogramExam>().AsNoTracking().Where(e => examIds.Contains(e.Id)).ToDictionaryAsync(e => e.Id);
        var legacyIds = entries.Where(i => i.Legacy).Select(i => i.ExamId).ToArray();
        var legacyFindings = await db.Set<OdontogramFinding>().AsNoTracking().Where(f => legacyIds.Contains(f.OdontogramExamId) && f.DentalToothId == toothId).ToArrayAsync();
        var findingIds = legacyFindings.Select(f => f.Id).ToArray();
        var surfaces = await db.Set<OdontogramFindingSurface>().AsNoTracking().Where(s => findingIds.Contains(s.OdontogramFindingId)).ToArrayAsync();
        var doctorIds = examMap.Values.Select(e => e.CreatedByDoctorProfileId).Concat(events.Values.Select(c => c.RecordedByDoctorProfileId)).Distinct().ToArray();
        var doctors = await db.DoctorProfiles.AsNoTracking().Where(d => doctorIds.Contains(d.Id))
            .Select(d => new { d.Id, Name = d.User.FirstName + " " + d.User.LastName })
            .ToDictionaryAsync(d => d.Id, d => d.Name);
        return new(entries.Select(index => {
            var exam = examMap[index.ExamId];
            if (index.Legacy)
                return new ToothHistoryItem(index.Id, index.Date, exam.ClinicalDate, doctors[exam.CreatedByDoctorProfileId], exam.CreatedByDoctorProfileId,
                    "LEGACY_EXAM", "LEGACY_EXAM", exam.Id, exam.Status,
                    legacyFindings.Where(f => f.OdontogramExamId == exam.Id).Select(f => new FindingDto(f.Id, toothId, f.FindingTypeId,
                        surfaces.Where(s => s.OdontogramFindingId == f.Id).Select(s => s.DentalSurfaceId).Order().ToArray(), f.Observation, f.CreatedAt, f.TreatmentStage, f.Material, f.ClinicalStatus)).ToArray(), []);
            var change = events[index.Id];
            FindingDto[] Snapshot(string state) => change.Findings.Where(f => f.State == state).OrderBy(f => f.DisplayOrder)
                .Select(f => new FindingDto(f.Id, toothId, f.FindingTypeId, f.Surfaces.Select(s => s.DentalSurfaceId).Order().ToArray(), f.Observation, change.RecordedAt, f.TreatmentStage, f.Material, f.ClinicalStatus)).ToArray();
            return new ToothHistoryItem(change.Id, change.RecordedAt, exam.ClinicalDate, doctors[change.RecordedByDoctorProfileId], change.RecordedByDoctorProfileId,
                change.Action, "RECORDED", exam.Id, change.ExamStatus, Snapshot("AFTER"), Snapshot("BEFORE"));
        }).ToArray(), total, page, pageSize);
    }
}

internal static class ToothChangeJournal
{
    private static string Key(FindingInput f) => System.Text.Json.JsonSerializer.Serialize(new { f.FindingTypeId, Surfaces = f.SurfaceIds.Order().ToArray(), f.Observation, f.TreatmentStage, f.Material, f.ClinicalStatus });
    public static async Task Capture(AppDbContext db, ChartingAccess access, OdontogramExam exam,
        OdontogramFinding[] previous, OdontogramFindingSurface[] previousSurfaces, FindingInput[] current, int[]? selectedTeeth)
    {
        var recordedAt = DateTime.UtcNow;
        var doctor = await access.Doctor();
        var actor = await db.DoctorProfiles.Where(d => d.Id == doctor).Select(d => d.UserId).SingleAsync();
        var before = previous.Select(f => new FindingInput(f.DentalToothId, f.FindingTypeId,
            previousSurfaces.Where(s => s.OdontogramFindingId == f.Id).Select(s => s.DentalSurfaceId).Order().ToArray(), f.Observation, f.TreatmentStage, f.Material, f.ClinicalStatus)).ToArray();
        foreach (var tooth in before.Select(f => f.DentalToothId).Concat(current.Select(f => f.DentalToothId))
            .Concat(selectedTeeth ?? []).Distinct())
        {
            var old = before.Where(f => f.DentalToothId == tooth).ToArray();
            var next = current.Where(f => f.DentalToothId == tooth).ToArray();
            var equal = old.Select(Key).Order().SequenceEqual(next.Select(Key).Order());
            if (equal && !(selectedTeeth?.Contains(tooth) ?? false)) continue;
            var change = new ToothChange { OdontogramExamId = exam.Id, DentalToothId = tooth, ExamRevision = exam.Revision + 1,
                RecordedByDoctorProfileId = doctor, RecordedByUserId = actor, RecordedAt = recordedAt,
                ExamStatus = exam.Status, Action = equal ? "NO_CHANGE" : next.Length == 0 ? "REMOVED" : "CHANGED" };
            foreach (var state in new[] { ("BEFORE", old), ("AFTER", next) })
                change.Findings.AddRange(state.Item2.Select((f, index) => new ToothChangeFinding {
                    State = state.Item1, DisplayOrder = index, FindingTypeId = f.FindingTypeId, Observation = f.Observation, TreatmentStage = f.TreatmentStage, Material = f.Material, ClinicalStatus = f.ClinicalStatus,
                    Surfaces = f.SurfaceIds.Select(s => new ToothChangeSurface { DentalSurfaceId = s }).ToList() }));
            db.Add(change);
        }
    }
}
