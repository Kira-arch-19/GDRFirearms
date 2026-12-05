using GDRFireArms.Application.Interfaces;
using GDRFireArms.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GDRFireArms.Infrastructure.Persistence.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly ApplicationDbContext _context;

    public CustomerRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Customer?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default)
    {
        return await _context.Customers
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<IReadOnlyList<Customer>> GetAllAsync(
        CancellationToken ct = default)
    {
        return await _context.Customers
            .AsNoTracking()
            .OrderBy(x => x.LastName)
            .ThenBy(x => x.FirstName)
            .ToListAsync(ct);
    }

    public async Task AddAsync(
        Customer customer,
        CancellationToken ct = default)
    {
        await _context.Customers.AddAsync(customer, ct);
    }

    public void Remove(Customer customer)
    {
        _context.Customers.Remove(customer);
    }
}