using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaRamirez.Api.Controllers;

[ApiController, Authorize, Route("api/doctor/me/patients/{patientId:guid}/summary")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DoctorPatientSummaryController(PatientSummaryService summary) : ControllerBase
{
    [HttpGet, RequirePermission("clinical_history.view")]
    public async Task<ActionResult<PatientSummary>> Get(Guid patientId, CancellationToken ct)
        => Ok(await summary.Get(patientId, ct));
}
