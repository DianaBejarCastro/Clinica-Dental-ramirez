using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.Application.Identity;
using ClinicaRamirez.Api.Domain.ClinicalCare;
using ClinicaRamirez.Api.Domain.ClinicAdministration;
using ClinicaRamirez.Api.Domain.DentalCharting;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using Microsoft.EntityFrameworkCore;

namespace ClinicaRamirez.Api.Application.ClinicalCare;

public sealed partial class ClinicalCareService
{
    private static readonly int[] DentalUpper = [16,15,14,13,12,11,21,22,23,24,25,26];
    private static readonly int[] DentalLower = [46,45,44,43,42,41,31,32,33,34,35,36];
    private static readonly int[] DentalAnteriorUpper = [13,12,11,21,22,23];
    private static readonly int[] DentalAnteriorLower = [43,42,41,31,32,33];
    private IQueryable<OrthodonticDentalVersion> DentalVersions(Guid patientId) => db.Set<OrthodonticDentalVersion>()
        .Where(v => db.Set<OrthodonticPlan>().Any(p => p.Id == v.OrthodonticPlanId && p.PatientProfileId == patientId))
        .Include(v => v.ToothWidths).Include(v => v.Arches).Include(v => v.Radiographs).Include(v => v.Referrals).AsSplitQuery();

    private async Task<OrthodonticDentalRecord> DentalDto(OrthodonticDentalVersion v)
    {
        var ids = v.ToothWidths.Select(x => x.DentalToothId).ToArray();
        var teeth = await db.Set<DentalTooth>().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FdiCode);
        var widths = v.ToothWidths.Select(x => new OrthodonticDentalWidthInput(teeth[x.DentalToothId], x.WidthMm)).OrderBy(x => x.FdiCode).ToArray();
        decimal? Sum(int[] codes) => codes.All(c => widths.Any(x => x.FdiCode == c)) ? widths.Where(x => codes.Contains(x.FdiCode)).Sum(x => x.WidthMm) : null;
        decimal? Ratio(int[] lower, int[] upper) => Sum(lower) is decimal l && Sum(upper) is decimal u && u > 0 ? decimal.Round(l / u * 100, 2) : null;
        var arches = v.Arches.OrderBy(x => x.Arch).Select(x => {
            var required = Sum(x.Arch == "UPPER" ? DentalUpper : DentalLower);
            return new OrthodonticDentalArchResponse(x.Arch, x.AvailableSpaceMm, x.Diagnosis, required,
                x.AvailableSpaceMm.HasValue && required.HasValue ? x.AvailableSpaceMm - required : null);
        }).ToArray();
        return new(v.Id,v.Revision,v.UpdatedAt,v.UpdatedByUserId,widths,arches,v.BoltonAnteriorDiagnosis,v.BoltonTotalDiagnosis,
            v.UpperArchShape,v.LowerArchShape,v.ArchHeight,v.ArchWidth,v.OverbiteMm,v.OverjetMm,v.DentalAlignment,v.AngleClass,v.AngleDivision,
            v.SpeeCurve,v.PosteriorCrossbite,v.CrossbiteType,v.CrossbiteLeft,v.CrossbiteRight,v.IntermolarDistanceMm,v.IntercanineDistanceMm,
            v.RadiographicFindings,v.Radiographs.OrderBy(x=>x.Kind).ThenBy(x=>x.RadiographId).Select(x=>new OrthodonticDentalRadiographInput(x.Kind,x.RadiographId)).ToArray(),
            v.Referrals.OrderBy(x=>x.Code).Select(x=>new OrthodonticDentalReferralInput(x.Code,x.Details)).ToArray(),
            Ratio(DentalAnteriorLower,DentalAnteriorUpper),Ratio(DentalLower,DentalUpper));
    }
    public async Task<OrthodonticDentalContext> GetOrthodonticDental(Guid patientId)
    {
        if (!await Can("clinical_history.view")) throw new ApiException(403,"No tienes permiso para consultar el análisis dental.");
        await new ChartingAccess(db,support).SharedPatient(patientId);
        var record=await (await ConsultationVersions(patientId, DentalVersions(patientId))).AsNoTracking().OrderByDescending(x=>x.Revision).FirstOrDefaultAsync();
        return new(record is null ? null : await DentalDto(record));
    }
    public async Task<OrthodonticDentalRecord[]> GetOrthodonticDentalHistory(Guid patientId)
    {
        if (!await Can("clinical_history.view")) throw new ApiException(403,"No tienes permiso para consultar el análisis dental.");
        await new ChartingAccess(db,support).SharedPatient(patientId);
        var versions=await (await ConsultationVersions(patientId, DentalVersions(patientId))).AsNoTracking().OrderByDescending(x=>x.Revision).ToArrayAsync();
        var result=new List<OrthodonticDentalRecord>();
        foreach(var version in versions) result.Add(await DentalDto(version));
        return result.ToArray();
    }
    private static void ValidateDental(OrthodonticDentalSaveInput input)
    {
        if(input.ExpectedRevision is < 1 || input.ToothWidths is null || input.Arches is null || input.Radiographs is null || input.Referrals is null)
            throw new ApiException(400,"El análisis dental contiene datos incompletos o una revisión inválida.");
        if(input.ToothWidths.Any(x=>x is null) || input.Arches.Any(x=>x is null) || input.Radiographs.Any(x=>x is null) || input.Referrals.Any(x=>x is null))
            throw new ApiException(400,"No incluyas registros vacíos dentro de las listas clínicas.");
        if(input.ToothWidths.Length>24 || input.Arches.Length>2 || input.Radiographs.Length>50 || input.Referrals.Length>8
            || input.ToothWidths.Select(x=>x.FdiCode).Distinct().Count()!=input.ToothWidths.Length
            || input.Arches.Select(x=>x.Arch).Distinct().Count()!=input.Arches.Length
            || input.Radiographs.Select(x=>x.RadiographId).Distinct().Count()!=input.Radiographs.Length
            || input.Referrals.Select(x=>x.Code).Distinct().Count()!=input.Referrals.Length)
            throw new ApiException(400,"No repitas dientes, arcos, radiografías ni interconsultas.");
        foreach(var width in input.ToothWidths) {
            if(!DentalUpper.Contains(width.FdiCode) && !DentalLower.Contains(width.FdiCode)) throw new ApiException(400,"Selecciona dientes permanentes entre primeros molares.");
            OrthodonticMeasure(width.WidthMm,0.01m,30,"Diámetro mesiodistal");
        }
        foreach(var arch in input.Arches) {
            OrthodonticChoice(arch.Arch,"Arco","UPPER","LOWER");
            OrthodonticChoice(arch.Diagnosis,"Diagnóstico de modelos","NONE","MILD_CROWDING","MODERATE_CROWDING","SEVERE_CROWDING","SPACING");
            OrthodonticMeasure(arch.AvailableSpaceMm,0,200,"Espacio disponible");
        }
        foreach(var (field, values) in Persistence.OrthodonticDentalConfiguration.Domains) {
            var value=(string?)typeof(OrthodonticDentalSaveInput).GetProperty(field)!.GetValue(input);
            OrthodonticChoice(value,field,values);
        }
        OrthodonticMeasure(input.OverbiteMm,-30,30,"Sobremordida"); OrthodonticMeasure(input.OverjetMm,-30,30,"Overjet");
        OrthodonticMeasure(input.IntermolarDistanceMm,0,150,"Distancia intermolar"); OrthodonticMeasure(input.IntercanineDistanceMm,0,150,"Distancia intercanina");
        if(input.AngleClass!="CLASS_II" && input.AngleDivision is not null) throw new ApiException(400,"La división corresponde únicamente a la clase II de Angle.");
        if(input.PosteriorCrossbite!=true && (input.CrossbiteType is not null || input.CrossbiteLeft.HasValue || input.CrossbiteRight.HasValue))
            throw new ApiException(400,"Deja sin registrar tipo y lados cuando no hay mordida cruzada posterior.");
        if(input.CrossbiteType=="BILATERAL" && (input.CrossbiteLeft==false || input.CrossbiteRight==false)
            || input.CrossbiteType=="UNILATERAL" && input.CrossbiteLeft==true && input.CrossbiteRight==true)
            throw new ApiException(400,"Los lados de mordida cruzada no corresponden al tipo indicado.");
        if(input.RadiographicFindings?.Length>8000 || input.Referrals.Any(x=>x.Details?.Length>2000)) throw new ApiException(400,"El texto del análisis supera el límite permitido.");
        foreach(var image in input.Radiographs) OrthodonticChoice(image.Kind,"Tipo de radiografía","PANORAMIC","PERIAPICAL");
    }
    public async Task<OrthodonticDentalRecord> SaveOrthodonticDental(Guid patientId,OrthodonticDentalSaveInput input)
    {
        if(!await Can("clinical_history.update")) throw new ApiException(403,"No tienes permiso para modificar el análisis dental.");
        ValidateDental(input);
        OrthodonticDentalVersion? result=null;
        var access=new ChartingAccess(db,support);
        await access.Write(async()=>{
            await access.SharedPatient(patientId);
            if(!await db.PatientProfiles.AnyAsync(x=>x.Id==patientId && x.IsActive && x.User.IsActive)) throw new ApiException(404,"Paciente no disponible para registrar información clínica.");
            var encounterScope=await consultationScope.Resolve(patientId, writing:true);
            var nextRevision=(await DentalVersions(patientId).MaxAsync(x=>(int?)x.Revision)??0)+1;
            var previous=await (await ConsultationVersions(patientId, DentalVersions(patientId))).OrderByDescending(x=>x.Revision).FirstOrDefaultAsync();
            if(input.ExpectedRevision!=previous?.Revision) throw new ApiException(409,"El análisis dental cambió. Recarga antes de guardar; tus cambios se conservan.");
            var fdis=input.ToothWidths.Select(x=>x.FdiCode).ToArray();
            var teeth=await db.Set<DentalTooth>().Where(x=>fdis.Contains(x.FdiCode) && x.DentitionClass=="PERMANENT" && x.IsActive).ToDictionaryAsync(x=>x.FdiCode,x=>x.Id);
            if(teeth.Count!=fdis.Length) throw new ApiException(400,"Un diente no está disponible en el catálogo.");
            var codes=await db.Set<OrthodonticReferralSpecialty>().Select(x=>x.Code).ToArrayAsync();
            if(input.Referrals.Any(x=>!codes.Contains(x.Code))) throw new ApiException(400,"Interconsulta no disponible.");
            var imageIds=input.Radiographs.Select(x=>x.RadiographId).ToArray();
            var images=await db.Set<RadiographStudy>().Where(x=>imageIds.Contains(x.Id) && x.PatientProfileId==patientId && x.ClinicId==Clinic.SingletonId && x.Status=="READY").ToDictionaryAsync(x=>x.Id,x=>x.StudyType);
            if(input.Radiographs.Any(x=>!images.TryGetValue(x.RadiographId,out var kind) || kind!=x.Kind)) throw new ApiException(400,"Selecciona radiografías disponibles del mismo paciente y tipo.");
            var plan=await db.Set<OrthodonticPlan>().SingleOrDefaultAsync(x=>x.PatientProfileId==patientId);
            if(plan is null){plan=new OrthodonticPlan{PatientProfileId=patientId};db.Add(plan);}
            result=new OrthodonticDentalVersion{OrthodonticPlanId=plan.Id,Revision=nextRevision,ClinicalEncounterId=encounterScope?.Id,PreviousVersionId=previous?.Id,UpdatedByUserId=Actor,
                BoltonAnteriorDiagnosis=input.BoltonAnteriorDiagnosis,BoltonTotalDiagnosis=input.BoltonTotalDiagnosis,UpperArchShape=input.UpperArchShape,LowerArchShape=input.LowerArchShape,
                ArchHeight=input.ArchHeight,ArchWidth=input.ArchWidth,OverbiteMm=input.OverbiteMm,OverjetMm=input.OverjetMm,DentalAlignment=input.DentalAlignment,
                AngleClass=input.AngleClass,AngleDivision=input.AngleDivision,SpeeCurve=input.SpeeCurve,PosteriorCrossbite=input.PosteriorCrossbite,CrossbiteType=input.CrossbiteType,
                CrossbiteLeft=input.CrossbiteLeft,CrossbiteRight=input.CrossbiteRight,IntermolarDistanceMm=input.IntermolarDistanceMm,IntercanineDistanceMm=input.IntercanineDistanceMm,
                RadiographicFindings=Optional(input.RadiographicFindings),
                ToothWidths=input.ToothWidths.Select(x=>new OrthodonticDentalWidth{DentalToothId=teeth[x.FdiCode],WidthMm=x.WidthMm}).ToList(),
                Arches=input.Arches.Select(x=>new OrthodonticDentalArch{Arch=x.Arch,AvailableSpaceMm=x.AvailableSpaceMm,Diagnosis=x.Diagnosis}).ToList(),
                Radiographs=input.Radiographs.Select(x=>new OrthodonticDentalRadiograph{RadiographId=x.RadiographId,Kind=x.Kind}).ToList(),
                Referrals=input.Referrals.Select(x=>new OrthodonticDentalReferral{Code=x.Code,Details=Optional(x.Details)}).ToList()};
            db.Add(result);support.Audit("orthodontic_dental_saved","OrthodonticDentalVersion",result.Id,Actor,metadata:new{PatientProfileId=patientId,result.Revision});
            return true;
        });
        return await DentalDto(result!);
    }
}
