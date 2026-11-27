using ClinicaRamirez.Api.Application.ClinicalCare;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace ClinicaRamirez.Api.Controllers;
[ApiController, Authorize, Route("api/doctor/patients/{patientId:guid}/radiographs")]
public sealed class PatientRadiographsController(RadiographService service) : ControllerBase
{
    [HttpGet, RequirePermission("clinical_history.view")]
    public Task<RadiographPage> List(Guid patientId, CancellationToken ct, int page = 1, int pageSize = 20) => service.List(patientId, page, pageSize, ct);
    [HttpPost, RequirePermission("clinical_history.create"), RequestSizeLimit(65 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 65 * 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid patientId, [FromForm] RadiographUploadRequest input, CancellationToken ct)
    {
        var id = await service.Create(patientId, input, ct);
        return Created($"/api/doctor/patients/{patientId}/radiographs", new { id });
    }
    [HttpGet("{studyId:guid}/files/{fileId:guid}/content"), RequirePermission("clinical_history.view")]
    public async Task<IActionResult> Content(Guid patientId, Guid studyId, Guid fileId, CancellationToken ct, bool download = false)
    {
        var file = await service.Content(patientId, studyId, fileId, download, ct);
        Response.Headers.CacheControl = "no-store, private";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return download ? File(file.Bytes, file.Mime, file.Name) : File(file.Bytes, file.Mime);
    }
}
