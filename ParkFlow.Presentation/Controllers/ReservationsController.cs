using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkFlow.Business.Abstractions;
using ParkFlow.Business.Facade;
using ParkFlow.Business.Models;
using ParkFlow.Presentation.Contracts;

namespace ParkFlow.Presentation.Controllers;

/// <summary>[Authorize] yalnızca geçerli token ister; rol ve sahiplik kararını Protection Proxy verir.</summary>
[ApiController]
[Authorize]
[Route("api/reservations")]
public class ReservationsController(IParkingFacade parking, ICurrentUser currentUser) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ReservationDto>> Create(CreateReservationRequest request, CancellationToken ct)
    {
        var reservation = await parking.CreateReservationAsync(new CreateReservationCommand(
            request.UserId ?? currentUser.UserId!.Value,
            request.SpotId,
            request.PlateNumber,
            request.VehicleType,
            request.StartTime.UtcDateTime,
            request.EndTime.UtcDateTime), ct);
        return CreatedAtAction(nameof(Get), new { id = reservation.Id }, reservation);
    }

    [HttpGet("{id:int}")]
    public Task<ReservationDto> Get(int id, CancellationToken ct) => parking.GetReservationAsync(id, ct);

    [HttpGet]
    public Task<IReadOnlyList<ReservationDto>> List(CancellationToken ct, bool all = false) =>
        parking.ListReservationsAsync(all ? null : currentUser.UserId!.Value, ct);

    [HttpPost("{id:int}/cancel")]
    public Task<ReservationDto> Cancel(int id, CancellationToken ct) => parking.CancelReservationAsync(id, ct);
}
