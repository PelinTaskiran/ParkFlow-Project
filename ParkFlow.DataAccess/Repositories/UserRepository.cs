using Microsoft.EntityFrameworkCore;
using ParkFlow.Domain.Entities;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.DataAccess.Repositories;

public class UserRepository(ParkFlowDbContext context) : Repository<User>(context), IUserRepository
{
    public Task<User?> GetByUserNameAsync(string userName, CancellationToken ct = default) =>
        Set.AsNoTracking().SingleOrDefaultAsync(u => u.UserName == userName, ct);
}
