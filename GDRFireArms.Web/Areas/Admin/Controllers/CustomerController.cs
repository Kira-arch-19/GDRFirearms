using GDRFireArms.Application.Services;
using GDRFireArms.Domain.Exceptions;
using GDRFireArms.Infrastructure.Identity;
using GDRFireArms.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GDRFireArms.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = ApplicationRoles.Staff)]
public class CustomerController : Controller
{
    private readonly CustomerService _customerService;

    public CustomerController(CustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        CancellationToken ct)
    {
        return View(await _customerService.GetAllAsync(ct));
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CustomerViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CustomerViewModel model,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _customerService.CreateAsync(
                model.FirstName,
                model.LastName,
                model.PhoneNumber,
                model.BirthPlace,
                model.BirthDate,
                model.ResidenceCity,
                model.Address,
                ct);

            TempData["Success"] =
                "Cliente inserito correttamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        Guid id,
        CancellationToken ct)
    {
        var customer = await _customerService.GetByIdAsync(id, ct);

        if (customer is null)
            return NotFound();

        return View(new CustomerViewModel
        {
            Id = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            PhoneNumber = customer.PhoneNumber,
            BirthPlace = customer.BirthPlace,
            BirthDate = customer.BirthDate,
            ResidenceCity = customer.ResidenceCity,
            Address = customer.Address
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        Guid id,
        CustomerViewModel model,
        CancellationToken ct)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        try
        {
            var updated = await _customerService.UpdateAsync(
                id,
                model.FirstName,
                model.LastName,
                model.PhoneNumber,
                model.BirthPlace,
                model.BirthDate,
                model.ResidenceCity,
                model.Address,
                ct);

            if (!updated)
                return NotFound();

            TempData["Success"] =
                "Cliente aggiornato correttamente.";

            return RedirectToAction(nameof(Index));
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);

            return View(model);
        }
    }
}
