using System.Buffers.Binary;
using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.DTOs;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed partial class ClinicalCareService
{
    private static readonly string[] ImplantTeamRoles = ["LEAD_SURGEON", "SECOND_SURGEON", "ASSISTANT", "CIRCULATING", "APPROVER"];
    private static readonly string[] ImplantSignatureRoles = ["PATIENT", "PROFESSIONAL", "APPROVER"];

    private IQueryable<ImplantSurgeryVersion> ImplantVersions(Guid patientId) => db.Set<ImplantSurgeryVersion>()
        .Where(v => db.Set<ImplantSurgeryPlan>().Any(p => p.Id == v.ImplantSurgeryPlanId && p.PatientProfileId == patientId))
        .Include(v => v.Team).Include(v => v.Signatures).Include(v => v.FollowUps).AsSplitQuery();

    private static ImplantSurgeryRecord ImplantDto(ImplantSurgeryVersion version) => new(
        version.Id, version.Revision, version.UpdatedAt, version.UpdatedByUserId,
        version.ConsultationReason, version.SurgicalPlan, version.ProstheticPlan, version.SurgeryType,
        version.SurgeryDescription, version.AuthorizationDate, version.SurgeryDate, version.ConsentDate,
        version.ConsentAccepted, version.RecordsUseAccepted, version.AdditionalProceduresAccepted,
        version.Team.OrderBy(x => Array.IndexOf(ImplantTeamRoles, x.Role)).Select(x => new ImplantSurgeryTeamInput(x.Role, x.DoctorId, x.Name)).ToArray(),
        version.Signatures.OrderBy(x => x.Role).Select(x => new ImplantSurgerySignatureInput(x.Role, x.SignedName,
            x.Image is null ? null : "data:image/png;base64," + Convert.ToBase64String(x.Image))).ToArray(),
        version.FollowUps.OrderBy(x => x.DisplayOrder).Select(x => new ImplantSurgeryFollowUpInput(x.Date, x.Procedure, x.ResponsibleDoctorId, x.ResponsibleName)).ToArray(),
        version.ConsentTextVersion);

    public async Task<ImplantSurgeryContext> GetImplantSurgery(Guid patientId)
    {
        if (!await Can("clinical_history.view")) throw new ApiException(403, "No tienes permiso para consultar esta ficha.");
        await new ChartingAccess(db, support).SharedPatient(patientId);
        var latest = await (await ConsultationVersions(patientId, ImplantVersions(patientId))).AsNoTracking().OrderByDescending(x => x.Revision).FirstOrDefaultAsync();
        return new(latest is null ? null : ImplantDto(latest), (await GetAdmissionOptions()).Doctors);
    }

    public async Task<ImplantSurgeryRecord[]> GetImplantSurgeryHistory(Guid patientId)
    {
        if (!await Can("clinical_history.view")) throw new ApiException(403, "No tienes permiso para consultar esta ficha.");
        await new ChartingAccess(db, support).SharedPatient(patientId);
        return (await (await ConsultationVersions(patientId, ImplantVersions(patientId))).AsNoTracking().OrderByDescending(x => x.Revision).ToArrayAsync()).Select(ImplantDto).ToArray();
    }

    private static byte[]? ImplantSignatureImage(string? image)
    {
        if (string.IsNullOrWhiteSpace(image)) return null;
        const string prefix = "data:image/png;base64,";
        if (!image.StartsWith(prefix, StringComparison.Ordinal) || image.Length > 175000)
            throw new ApiException(400, "La firma debe ser una imagen PNG de hasta 128 KB.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(image[prefix.Length..]); }
        catch (FormatException) { throw new ApiException(400, "La imagen de la firma no es válida."); }
        ReadOnlySpan<byte> magic = [137, 80, 78, 71, 13, 10, 26, 10];
        if (bytes.Length is < 45 or > 131072 || !bytes.AsSpan(0, 8).SequenceEqual(magic)
            || !bytes.AsSpan(12, 4).SequenceEqual("IHDR"u8)
            || BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(8, 4)) != 13
            || BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16, 4)) is 0 or > 2048
            || BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20, 4)) is 0 or > 1024
            || !bytes.AsSpan(bytes.Length - 8, 4).SequenceEqual("IEND"u8))
            throw new ApiException(400, "La firma PNG es inválida o excede las dimensiones permitidas.");
        return bytes;
    }

    private async Task<string> ImplantProfessionalName(Guid? doctorId, string? name, bool unchangedHistoricalReference)
    {
        if (!doctorId.HasValue) return Text(name ?? "", "Nombre del profesional", 200);
        await ValidateAdmissionDoctor(doctorId, unchangedHistoricalReference ? doctorId : null, "Equipo clínico");
        return await db.DoctorProfiles.Where(d => d.Id == doctorId)
            .Select(d => d.User.FirstName + " " + d.User.LastName).SingleAsync();
    }

    public async Task<ImplantSurgeryRecord> SaveImplantSurgery(Guid patientId, ImplantSurgerySaveInput input)
    {
        if (!await Can("clinical_history.update")) throw new ApiException(403, "No tienes permiso para modificar esta ficha.");
        if (input.Team is null || input.Signatures is null || input.FollowUps is null
            || input.Team.Length > 5 || input.Signatures.Length > 3 || input.FollowUps.Length > 100)
            throw new ApiException(400, "La ficha tiene una cantidad de registros inválida.");
        if (input.Team.Any(x => x is null || !ImplantTeamRoles.Contains(x.Role)) || input.Team.Select(x => x.Role).Distinct().Count() != input.Team.Length
            || input.Signatures.Any(x => x is null || !ImplantSignatureRoles.Contains(x.Role)) || input.Signatures.Select(x => x.Role).Distinct().Count() != input.Signatures.Length)
            throw new ApiException(400, "Los cargos del equipo y las firmas deben ser válidos y no repetirse.");
        if (input.AuthorizationDate > LocalBirthDateAttribute.Today || input.ConsentDate > LocalBirthDateAttribute.Today
            || input.FollowUps.Any(x => x is null || x.Date > LocalBirthDateAttribute.Today || x.Date == DateOnly.MinValue))
            throw new ApiException(400, "La autorización, el consentimiento y los seguimientos no pueden tener fechas futuras o inválidas.");
        if (input.AuthorizationDate.HasValue && input.SurgeryDate < input.AuthorizationDate
            || input.ConsentDate.HasValue && input.SurgeryDate < input.ConsentDate)
            throw new ApiException(400, "La cirugía no puede ser anterior a la autorización o al consentimiento.");

        var access = new ChartingAccess(db, support);
        return await access.Write(async () => {
            await access.SharedPatient(patientId);
            if (!await db.PatientProfiles.AnyAsync(p => p.Id == patientId && p.IsActive && p.User.IsActive))
                throw new ApiException(404, "Paciente no disponible para registrar información clínica.");
            var plan = await db.Set<ImplantSurgeryPlan>().SingleOrDefaultAsync(x => x.PatientProfileId == patientId);
            var encounterScope = await consultationScope.Resolve(patientId, writing: true);
            var nextRevision = (await ImplantVersions(patientId).MaxAsync(x => (int?)x.Revision) ?? 0) + 1;
            var previous = await (await ConsultationVersions(patientId, ImplantVersions(patientId))).OrderByDescending(x => x.Revision).FirstOrDefaultAsync();
            if (input.ExpectedRevision != previous?.Revision)
                throw new ApiException(409, "La ficha de implantología cambió. Recarga antes de guardar; tus cambios no se han aplicado.");
            if (plan is null) { plan = new() { PatientProfileId = patientId }; db.Add(plan); }
            var version = new ImplantSurgeryVersion {
                ImplantSurgeryPlanId = plan.Id, Revision = nextRevision, ClinicalEncounterId = encounterScope?.Id, PreviousVersionId = previous?.Id,
                ConsultationReason = Optional(input.ConsultationReason), SurgicalPlan = Optional(input.SurgicalPlan),
                ProstheticPlan = Optional(input.ProstheticPlan), SurgeryType = Optional(input.SurgeryType),
                SurgeryDescription = Optional(input.SurgeryDescription), AuthorizationDate = input.AuthorizationDate,
                SurgeryDate = input.SurgeryDate, ConsentDate = input.ConsentDate, ConsentAccepted = input.ConsentAccepted,
                RecordsUseAccepted = input.RecordsUseAccepted, AdditionalProceduresAccepted = input.AdditionalProceduresAccepted,
                UpdatedByUserId = Actor
            };
            foreach (var member in input.Team)
            {
                var historical = previous?.Team.Any(x => x.Role == member.Role && x.DoctorId == member.DoctorId) == true;
                version.Team.Add(new() { Role = member.Role, DoctorId = member.DoctorId,
                    Name = await ImplantProfessionalName(member.DoctorId, member.Name, historical) });
            }
            foreach (var signature in input.Signatures)
                version.Signatures.Add(new() { Role = signature.Role, SignedName = Text(signature.SignedName, "Nombre de la firma", 200), Image = ImplantSignatureImage(signature.ImageData) });
            for (var index = 0; index < input.FollowUps.Length; index++)
            {
                var followUp = input.FollowUps[index];
                var historical = previous?.FollowUps.Any(x => x.ResponsibleDoctorId == followUp.ResponsibleDoctorId
                    && x.Date == followUp.Date && x.Procedure == followUp.Procedure.Trim()) == true;
                version.FollowUps.Add(new() { DisplayOrder = index, Date = followUp.Date,
                    Procedure = Text(followUp.Procedure, "Procedimiento realizado", 2000), ResponsibleDoctorId = followUp.ResponsibleDoctorId,
                    ResponsibleName = await ImplantProfessionalName(followUp.ResponsibleDoctorId, followUp.ResponsibleName, historical) });
            }
            db.Add(version);
            support.Audit("implant_surgery_saved", "ImplantSurgeryVersion", version.Id, Actor,
                metadata: new { plan.PatientProfileId, PlanId = plan.Id, version.Revision, version.PreviousVersionId });
            return ImplantDto(version);
        });
    }
}
