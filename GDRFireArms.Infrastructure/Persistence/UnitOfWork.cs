using GDRFireArms.Application.Interfaces;

namespace GDRFireArms.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<int> SaveChangesAsync(
        CancellationToken ct = default)
    {
        return _context.SaveChangesAsync(ct);
    }
}