using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkFlow.Business.Facade;
using ParkFlow.Business.Models;
using ParkFlow.Domain.Enums;
using ParkFlow.Presentation.Contracts;

namespace ParkFlow.Presentation.Controllers;

[ApiController]
[Route("api/spots")]
public class SpotsController(IParkingFacade parking) : ControllerBase
{
    [HttpGet("occupancy")]
    public Task<OccupancySnapshot> Occupancy(CancellationToken ct) => parking.GetOccupancyAsync(ct);

    [HttpGet("available")]
    public Task<IReadOnlyList<AvailableSpotDto>> Available(
        VehicleType vehicleType, DateTimeOffset start, DateTimeOffset end, CancellationToken ct) =>
        parking.GetAvailableSpotsAsync(vehicleType, start.UtcDateTime, end.UtcDateTime, ct);

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<SpotDto>> Create(CreateSpotRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created,
            await parking.CreateSpotAsync(request.Code, request.VehicleType, ct));

    [HttpPut("{id:int}/active")]
    [Authorize]
    public Task<SpotDto> SetActive(int id, SetSpotActiveRequest request, CancellationToken ct) =>
        parking.SetSpotActiveAsync(id, request.IsActive, ct);
}
