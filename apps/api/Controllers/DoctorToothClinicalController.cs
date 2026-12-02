using ClinicaRamirez.Api.Application.DentalCharting;
using ClinicaRamirez.Api.DTOs.DentalCharting;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ClinicaRamirez.Api.Controllers;

[ApiController, Authorize, Route("api/doctor/patients/{patientId:guid}/odontogram-teeth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DoctorToothClinicalController(ToothClinicalService service) : ControllerBase
{
    [HttpPut, RequirePermission("clinical_history.update")]
    public Task<OdontogramDetail> SaveBatch(Guid patientId, ToothBatchSaveInput input) => service.SaveBatch(patientId, input);
    [HttpGet("{toothId:int}"), RequirePermission("clinical_history.view")]
    public Task<ToothClinicalContext> Get(Guid patientId, int toothId) => service.Get(patientId, toothId);
    [HttpPut("{toothId:int}"), RequirePermission("clinical_history.update")]
    public Task<OdontogramDetail> Save(Guid patientId, int toothId, ToothSaveInput input) => service.Save(patientId, toothId, input);
    [HttpGet("{toothId:int}/history"), RequirePermission("clinical_history.view")]
    public Task<ToothHistoryPage> History(Guid patientId, int toothId, [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => service.History(patientId, toothId, from, to, page, pageSize);
}
