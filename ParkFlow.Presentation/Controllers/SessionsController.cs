using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkFlow.Business.Facade;
using ParkFlow.Business.Models;
using ParkFlow.Presentation.Contracts;

namespace ParkFlow.Presentation.Controllers;

/// <summary>Rezervasyonsuz araç girişi ve çıkışı. Yönetici kontrolünü Protection Proxy yapar.</summary>
[ApiController]
[Authorize]
[Route("api/sessions")]
public class SessionsController(IParkingFacade parking) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ParkingSessionDto>> List(CancellationToken ct) => parking.ListParkedVehiclesAsync(ct);

    /// <summary>Plakayla süre ve ücret sorgusu; sürücüler kullandığı için oturum istemez.</summary>
    [HttpGet("by-plate")]
    [AllowAnonymous]
    public Task<VehicleStatusDto> ByPlate(string plate, CancellationToken ct) => parking.FindVehicleAsync(plate, ct);

    [HttpPost]
    public async Task<ActionResult<ParkingSessionDto>> Park(ParkVehicleRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created,
            await parking.ParkVehicleAsync(request.SpotId, request.PlateNumber, ct));

    [HttpPost("{id:int}/exit")]
    public Task<ParkingSessionDto> Exit(int id, CancellationToken ct) => parking.ExitVehicleAsync(id, ct);
}
