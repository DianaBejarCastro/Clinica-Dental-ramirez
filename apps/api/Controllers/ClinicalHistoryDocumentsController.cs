using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaRamirez.Api.Controllers;

[ApiController, Authorize, Route("api/doctor/patients/{patientId:guid}/history/document")]
[RequirePermission("clinical_history.view")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClinicalHistoryDocumentsController(ClinicalHistoryDocumentService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(Guid patientId, [FromQuery] bool download = false, [FromQuery] string form = "complete", CancellationToken ct = default)
    {
        PrivateHeaders();
        var bytes = await service.Generate(patientId, download, ct, form);
        Response.Headers.ContentDisposition = $"{(download ? "attachment" : "inline")}; filename=historia-clinica.pdf";
        return File(bytes, "application/pdf");
    }

    [HttpGet("record")]
    public async Task<ActionResult<ClinicalHistoryDocumentData>> Record(Guid patientId, CancellationToken ct)
    {
        PrivateHeaders();
        return Ok(await service.SharedHistory(patientId, ct));
    }

    [HttpPost("events")]
    public async Task<IActionResult> Event(Guid patientId, ClinicalHistoryDocumentEvent input, CancellationToken ct)
    {
        PrivateHeaders();
        await service.RecordEvent(patientId, input.Action, ct);
        return NoContent();
    }

    private void PrivateHeaders()
    {
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.Pragma = "no-cache";
        Response.Headers.XContentTypeOptions = "nosniff";
    }
}
