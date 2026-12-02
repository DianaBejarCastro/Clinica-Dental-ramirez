namespace ClinicaRamirez.Api.Domain.ClinicalCare;

public sealed class ImplantSurgeryPlan
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PatientProfileId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class ImplantSurgeryVersion
{
    public Guid? ClinicalEncounterId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ImplantSurgeryPlanId { get; set; }
    public int Revision { get; set; }
    public Guid? PreviousVersionId { get; set; }
    public string? ConsultationReason { get; set; }
    public string? SurgicalPlan { get; set; }
    public string? ProstheticPlan { get; set; }
    public string? SurgeryType { get; set; }
    public string? SurgeryDescription { get; set; }
    public DateOnly? AuthorizationDate { get; set; }
    public DateOnly? SurgeryDate { get; set; }
    public DateOnly? ConsentDate { get; set; }
    public bool? ConsentAccepted { get; set; }
    public bool? RecordsUseAccepted { get; set; }
    public bool? AdditionalProceduresAccepted { get; set; }
    public string ConsentTextVersion { get; set; } = "implant-surgery-v1";
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Guid UpdatedByUserId { get; set; }
    public List<ImplantSurgeryTeamMember> Team { get; set; } = [];
    public List<ImplantSurgerySignature> Signatures { get; set; } = [];
    public List<ImplantSurgeryFollowUp> FollowUps { get; set; } = [];
}

public sealed class ImplantSurgeryTeamMember
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ImplantSurgeryVersionId { get; set; }
    public string Role { get; set; } = "";
    public Guid? DoctorId { get; set; }
    public string Name { get; set; } = "";
}

public sealed class ImplantSurgerySignature
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ImplantSurgeryVersionId { get; set; }
    public string Role { get; set; } = "";
    public string SignedName { get; set; } = "";
    public byte[]? Image { get; set; }
}

public sealed class ImplantSurgeryFollowUp
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ImplantSurgeryVersionId { get; set; }
    public int DisplayOrder { get; set; }
    public DateOnly Date { get; set; }
    public string Procedure { get; set; } = "";
    public Guid? ResponsibleDoctorId { get; set; }
    public string ResponsibleName { get; set; } = "";
}
