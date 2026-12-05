using GDRFireArms.Application.DTOs;
using GDRFireArms.Application.Interfaces;
using GDRFireArms.Domain.Entities;

namespace GDRFireArms.Application.Services;

public class CustomerService
{
    private readonly ICustomerRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CustomerService(
        ICustomerRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<CustomerDto>> GetAllAsync(
        CancellationToken ct = default)
    {
        var customers = await _repository.GetAllAsync(ct);

        return customers.Select(Map).ToList();
    }

    public async Task<CustomerDto?> GetByIdAsync(
        Guid id,
        CancellationToken ct = default)
    {
        var customer = await _repository.GetByIdAsync(id, ct);

        return customer is null ? null : Map(customer);
    }

    public async Task<Guid> CreateAsync(
        string firstName,
        string lastName,
        string? phoneNumber,
        string? birthPlace,
        DateOnly? birthDate,
        string? residenceCity,
        string? address,
        CancellationToken ct = default)
    {
        var customer = new Customer(
            firstName,
            lastName,
            phoneNumber);

        customer.UpdatePersonalDetails(
            birthPlace,
            birthDate,
            residenceCity,
            address);

        await _repository.AddAsync(customer, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return customer.Id;
    }

    public async Task<bool> UpdateAsync(
        Guid id,
        string firstName,
        string lastName,
        string? phoneNumber,
        string? birthPlace,
        DateOnly? birthDate,
        string? residenceCity,
        string? address,
        CancellationToken ct = default)
    {
        var customer = await _repository.GetByIdAsync(id, ct);

        if (customer is null)
            return false;

        customer.Update(
            firstName,
            lastName,
            phoneNumber);

        customer.UpdatePersonalDetails(
            birthPlace,
            birthDate,
            residenceCity,
            address);

        await _unitOfWork.SaveChangesAsync(ct);

        return true;
    }

    private static CustomerDto Map(Customer customer)
    {
        return new CustomerDto(
            customer.Id,
            customer.FirstName,
            customer.LastName,
            customer.PhoneNumber,
            customer.BirthPlace,
            customer.BirthDate,
            customer.ResidenceCity,
            customer.Address);
    }
}
