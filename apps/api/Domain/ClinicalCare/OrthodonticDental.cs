namespace ClinicaRamirez.Api.Domain.ClinicalCare;

public sealed class OrthodonticDentalVersion : IClinicalImmutable
{
    public Guid? ClinicalEncounterId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrthodonticPlanId { get; set; }
    public int Revision { get; set; }
    public Guid? PreviousVersionId { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
    public string? BoltonAnteriorDiagnosis { get; set; }
    public string? BoltonTotalDiagnosis { get; set; }
    public string? UpperArchShape { get; set; }
    public string? LowerArchShape { get; set; }
    public string? ArchHeight { get; set; }
    public string? ArchWidth { get; set; }
    public decimal? OverbiteMm { get; set; }
    public decimal? OverjetMm { get; set; }
    public string? DentalAlignment { get; set; }
    public string? AngleClass { get; set; }
    public string? AngleDivision { get; set; }
    public string? SpeeCurve { get; set; }
    public bool? PosteriorCrossbite { get; set; }
    public string? CrossbiteType { get; set; }
    public bool? CrossbiteLeft { get; set; }
    public bool? CrossbiteRight { get; set; }
    public decimal? IntermolarDistanceMm { get; set; }
    public decimal? IntercanineDistanceMm { get; set; }
    public string? RadiographicFindings { get; set; }
    public List<OrthodonticDentalWidth> ToothWidths { get; set; } = [];
    public List<OrthodonticDentalArch> Arches { get; set; } = [];
    public List<OrthodonticDentalRadiograph> Radiographs { get; set; } = [];
    public List<OrthodonticDentalReferral> Referrals { get; set; } = [];
}
public sealed class OrthodonticDentalWidth : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrthodonticDentalVersionId { get; set; }
    public int DentalToothId { get; set; }
    public decimal WidthMm { get; set; }
}
public sealed class OrthodonticDentalArch : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrthodonticDentalVersionId { get; set; }
    public string Arch { get; set; } = "";
    public decimal? AvailableSpaceMm { get; set; }
    public string? Diagnosis { get; set; }
}
public sealed class OrthodonticDentalRadiograph : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrthodonticDentalVersionId { get; set; }
    public Guid RadiographId { get; set; }
    public string Kind { get; set; } = "";
}
public sealed class OrthodonticReferralSpecialty
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}
public sealed class OrthodonticDentalReferral : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrthodonticDentalVersionId { get; set; }
    public string Code { get; set; } = "";
    public string? Details { get; set; }
}
