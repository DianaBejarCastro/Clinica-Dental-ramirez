using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaRamirez.Api.Controllers;

[ApiController, Authorize, Route("api/doctor/me/patients/{patientId:guid}/consultations")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DoctorPatientConsultationsController(PatientConsultationService service) : ControllerBase
{
    [HttpGet("options"), RequirePermission("clinical_history.view")]
    public async Task<ActionResult<PatientConsultationOptions>> Options(Guid patientId, CancellationToken ct) => Ok(await service.Options(patientId, ct));
    [HttpGet("active"), RequirePermission("clinical_history.view")]
    public async Task<ActionResult<PatientConsultationContext?>> Active(Guid patientId, CancellationToken ct) => Ok(await service.Active(patientId, ct));
    [HttpGet("{id:guid}"), RequirePermission("clinical_history.view")]
    public async Task<ActionResult<PatientConsultationContext>> Get(Guid patientId, Guid id, CancellationToken ct) => Ok(await service.Get(patientId, id, ct));
    [HttpPost, RequirePermission("clinical_history.create")]
    public async Task<ActionResult<PatientConsultationContext>> Create(Guid patientId, PatientConsultationCreateInput input, CancellationToken ct) => Ok(await service.Create(patientId, input, ct));
    [HttpPost("{id:guid}/treatments"), RequirePermission("clinical_history.update")]
    public async Task<ActionResult<PatientConsultationContext>> AddTreatment(Guid patientId, Guid id, ConsultationAddTreatmentInput input, CancellationToken ct) => Ok(await service.AddTreatment(patientId, id, input, ct));
    [HttpPut("{id:guid}/active-treatment"), RequirePermission("clinical_history.update")]
    public async Task<ActionResult<PatientConsultationContext>> Select(Guid patientId, Guid id, ConsultationSelectTreatmentInput input, CancellationToken ct) => Ok(await service.Select(patientId, id, input, ct));
    [HttpPost("{id:guid}/complete"), RequirePermission("clinical_history.update")]
    public async Task<ActionResult<PatientConsultationContext>> Complete(Guid patientId, Guid id, ConsultationRevisionInput input, CancellationToken ct) => Ok(await service.Complete(patientId, id, input, ct));
    [HttpPut("{id:guid}/soap"), RequirePermission("clinical_history.update")]
    public async Task<ActionResult<PatientConsultationContext>> Soap(Guid patientId, Guid id, ConsultationSoapInput input, CancellationToken ct) => Ok(await service.SaveSoap(patientId, id, input, ct));
    [HttpPost("{id:guid}/soap/addenda"), RequirePermission("clinical_history.update")]
    public async Task<ActionResult<PatientConsultationContext>> Addendum(Guid patientId, Guid id, ConsultationAddendumInput input, CancellationToken ct) => Ok(await service.Addendum(patientId, id, input, ct));
}
