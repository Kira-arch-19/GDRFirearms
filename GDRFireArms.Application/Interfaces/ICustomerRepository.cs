using GDRFireArms.Domain.Entities;

namespace GDRFireArms.Application.Interfaces;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default);

    Task<IReadOnlyList<Customer>> GetAllAsync(
        CancellationToken ct = default);

    Task AddAsync(
        Customer customer,
        CancellationToken ct = default);

    void Remove(Customer customer);
}