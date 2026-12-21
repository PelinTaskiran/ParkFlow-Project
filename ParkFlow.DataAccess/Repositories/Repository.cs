using Microsoft.EntityFrameworkCore;
using ParkFlow.Domain.Repositories;

namespace ParkFlow.DataAccess.Repositories;

public abstract class Repository<T>(ParkFlowDbContext context) : IRepository<T> where T : class
{
    protected DbSet<T> Set { get; } = context.Set<T>();

    public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await Set.FindAsync([id], ct);

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default) =>
        await Set.AsNoTracking().ToListAsync(ct);

    public void Add(T entity) => Set.Add(entity);
}
