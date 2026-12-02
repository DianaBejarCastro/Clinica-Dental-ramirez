namespace ClinicaRamirez.Api.Domain.ClinicalCare;

public sealed class OrthodonticPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientProfileId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class OrthodonticVersion : IClinicalImmutable
{
    public Guid? ClinicalEncounterId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrthodonticPlanId { get; set; }
    public int Revision { get; set; }
    public Guid? PreviousVersionId { get; set; }
    public Guid? MedicalHistoryReviewId { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? OrthodonticReason { get; set; }
    public decimal? HeightM { get; set; }
    public decimal? WeightKg { get; set; }
    public bool? FamilyOrthodonticTreatment { get; set; }
    public string? FacialResemblance { get; set; }
    public int? BrothersCount { get; set; }
    public int? SistersCount { get; set; }
    public string? MedicalTreatmentDetails { get; set; }
    public int? MenarcheAge { get; set; }
    public bool? VoiceChanged { get; set; }
    public string? VoiceChangeDetails { get; set; }
    public string? CephalicProportion { get; set; }
    public decimal? UpperThirdPercent { get; set; }
    public decimal? MiddleThirdPercent { get; set; }
    public decimal? LowerThirdPercent { get; set; }
    public string? FacialSymmetry { get; set; }
    public string? FacialConvexity { get; set; }
    public string? FacialDivergence { get; set; }
    public string? LipPosture { get; set; }
    public string? PerioralMuscleTone { get; set; }
    public string? NoseType { get; set; }
    public decimal? MouthOpeningMm { get; set; }
    public string? MandibularDeviation { get; set; }
    public decimal? MandibularDeviationMm { get; set; }
    public bool? AsymmetryCorrespondence { get; set; }
    public string? UpperDentalMidline { get; set; }
    public string? LowerDentalMidline { get; set; }
    public bool? RcOcDiscrepancy { get; set; }
    public decimal? RcOcMagnitudeMm { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
    public List<OrthodonticRelative> Relatives { get; set; } = [];
    public List<OrthodonticMedicalAnswer> MedicalHistory { get; set; } = [];
}

public sealed class OrthodonticRelative : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrthodonticVersionId { get; set; }
    public string Role { get; set; } = "";
    public string? Name { get; set; }
    public decimal? HeightM { get; set; }
}

public sealed class OrthodonticMedicalCondition
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public sealed class OrthodonticMedicalAnswer : IClinicalImmutable
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrthodonticVersionId { get; set; }
    public string Code { get; set; } = "";
    public bool? Answer { get; set; }
}

