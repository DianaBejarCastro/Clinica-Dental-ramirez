using ClinicaRamirez.Api.Application.ClinicAdministration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaRamirez.Api.Controllers;
[ApiController, Tags("Public Specialties")]
public sealed class ClinicServicesController(FeaturedDoctorsService service) : ControllerBase
{
    [HttpGet("api/clinic/services"), AllowAnonymous]
    public async Task<IActionResult> Public(CancellationToken ct) => Ok(await service.PublicServices(ct));
}
