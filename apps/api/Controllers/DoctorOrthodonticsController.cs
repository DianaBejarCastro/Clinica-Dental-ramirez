using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaRamirez.Api.Controllers;

[ApiController, Authorize, Route("api/doctor/me/patients/{patientId:guid}/orthodontics")]
public sealed class DoctorOrthodonticsController(ClinicalCareService clinical) : ControllerBase
{
    [HttpGet, RequirePermission("clinical_history.view")]
    public async Task<ActionResult<OrthodonticContext>> Get(Guid patientId) => Ok(await clinical.GetOrthodontics(patientId));

    [HttpGet("history"), RequirePermission("clinical_history.view")]
    public async Task<ActionResult<OrthodonticRecord[]>> History(Guid patientId) => Ok(await clinical.GetOrthodonticHistory(patientId));

    [HttpPut, RequirePermission("clinical_history.update")]
    public async Task<ActionResult<OrthodonticContext>> Save(Guid patientId, [FromBody] OrthodonticSaveInput input)
        => Ok(await clinical.SaveOrthodontics(patientId, input));
}

