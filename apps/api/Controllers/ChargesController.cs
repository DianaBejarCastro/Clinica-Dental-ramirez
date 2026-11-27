using ClinicaRamirez.Api.Application.Cashier;
using ClinicaRamirez.Api.DTOs.ClinicalCare;
using ClinicaRamirez.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicaRamirez.Api.Controllers;
[ApiController, Authorize, Route("api/cashier/charges"), RequirePermission("payments.view")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class ChargesController(ChargeService service):ControllerBase
{
    [HttpGet] public Task<ChargeRow[]> List([FromQuery]Guid? patient,[FromQuery]string? q,[FromQuery]int page=1)=>service.List(patient,q,false,page);
    [HttpGet("{id:guid}")] public Task<ChargeDetail> Detail(Guid id)=>service.Detail(id,false);
    [HttpPost,RequirePermission("payments.create")]
    public async Task<IActionResult> Open(OpenChargeInput input)=>Ok(new {id=await service.Open(input)});
    [HttpPost("{id:guid}/payments"),RequirePermission("payments.create")]
    public async Task<IActionResult> Pay(Guid id,PaymentInput input){await service.Pay(id,input);return NoContent();}
}
[ApiController, Authorize, Route("api/doctor/charges"), RequirePermission("payments.view")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public sealed class DoctorChargesController(ChargeService service):ControllerBase
{
    [HttpGet] public Task<ChargeRow[]> List([FromQuery]string? q,[FromQuery]int page=1)=>service.List(null,q,true,page);
    [HttpGet("{id:guid}")] public Task<ChargeDetail> Detail(Guid id)=>service.Detail(id,true);
    [HttpPost("{id:guid}/corrections"),RequirePermission("payments.create"),EnableRateLimiting("login")]
    public async Task<IActionResult> Correct(Guid id,CorrectChargeInput input){await service.Correct(id,input);return NoContent();}
}
