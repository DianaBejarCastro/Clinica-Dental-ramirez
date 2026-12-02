using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ClinicaRamirez.Api.Controllers;

[ApiController, Authorize, Route("api/doctor/me/patients/{patientId:guid}/orthodontics/dental-analysis")]
public sealed class DoctorOrthodonticDentalController(ClinicalCareService clinical) : ControllerBase
{
    [HttpGet, RequirePermission("clinical_history.view")]
    public async Task<ActionResult<OrthodonticDentalContext>> Get(Guid patientId) => Ok(await clinical.GetOrthodonticDental(patientId));
    [HttpGet("history"), RequirePermission("clinical_history.view")]
    public async Task<ActionResult<OrthodonticDentalRecord[]>> History(Guid patientId) => Ok(await clinical.GetOrthodonticDentalHistory(patientId));
    [HttpPut, RequirePermission("clinical_history.update")]
    public async Task<ActionResult<OrthodonticDentalRecord>> Save(Guid patientId, OrthodonticDentalSaveInput input)
        => Ok(await clinical.SaveOrthodonticDental(patientId, input));
}
