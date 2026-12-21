using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.DataAccess.Repositories;

public class ParkingSpotRepository(ParkFlowDbContext context)
    : Repository<ParkingSpot>(context), IParkingSpotRepository;
