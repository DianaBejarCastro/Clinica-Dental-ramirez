using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ClinicaRamirez.Api.Controllers;

[ApiController, Authorize, Route("api/doctor/me/patients/{patientId:guid}/plans-payments")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DoctorPatientTreatmentBillingController(ClinicalCareService clinical) : ControllerBase
{
    [HttpGet, RequirePermission("treatments.view")]
    public Task<PatientTreatmentBillingContext> Get(Guid patientId) => clinical.GetPatientTreatmentBilling(patientId);
    [HttpGet("{planId:guid}/history"), RequirePermission("treatments.view")]
    public Task<PatientTreatmentBillingMetadata[]> History(Guid patientId, Guid planId) => clinical.GetPatientTreatmentBillingHistory(patientId, planId);
    [HttpPut("{planId:guid}"), RequirePermission("treatments.update")]
    public Task<PatientTreatmentBillingPlan> Save(Guid patientId, Guid planId, PatientTreatmentBillingInput input) => clinical.SavePatientTreatmentBilling(patientId, planId, input);
    [HttpPost("{planId:guid}/payments"), RequirePermission("payments.create")]
    public Task<PatientTreatmentPaymentResult> Pay(Guid patientId, Guid planId, PatientTreatmentPaymentInput input) => clinical.PayPatientTreatmentBilling(patientId, planId, input);
}
