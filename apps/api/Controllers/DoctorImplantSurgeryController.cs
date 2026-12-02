using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaRamirez.Api.Controllers;

[ApiController, Authorize, Route("api/doctor/me/patients/{patientId:guid}/implant-surgery")]
public sealed class DoctorImplantSurgeryController(ClinicalCareService clinical) : ControllerBase
{
    [HttpGet, RequirePermission("clinical_history.view")]
    public async Task<ActionResult<ImplantSurgeryContext>> Get(Guid patientId) => Ok(await clinical.GetImplantSurgery(patientId));

    [HttpGet("history"), RequirePermission("clinical_history.view")]
    public async Task<ActionResult<ImplantSurgeryRecord[]>> History(Guid patientId) => Ok(await clinical.GetImplantSurgeryHistory(patientId));

    [HttpPut, RequirePermission("clinical_history.update")]
    public async Task<ActionResult<ImplantSurgeryRecord>> Save(Guid patientId, [FromBody] ImplantSurgerySaveInput input)
        => Ok(await clinical.SaveImplantSurgery(patientId, input));
}
