using Microsoft.EntityFrameworkCore;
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
        [FromServices]
        GDRFireArms.Infrastructure.Persistence.ApplicationDbContext db,
        CancellationToken ct,
        string? search = null,
        string? city = null,
        string status = "all",
        string sort = "az",
        DateOnly? from = null,
        DateOnly? to = null,
        int page = 1,
        int pageSize = 25)
    {
        Response.Headers["Cache-Control"] = "no-store";

        search = (search ?? "").Trim();
        city = (city ?? "").Trim();

        if (search.Length > 120)
            search = search[..120];

        if (status is not ("all" or "active" or "inactive"))
            status = "all";

        if (sort is not ("az" or "za" or "new" or "old"))
            sort = "az";

        if (pageSize is not (10 or 25 or 50 or 100))
            pageSize = 25;

        var all = db.Customers.AsNoTracking();

        var totalCustomers = await all.CountAsync(ct);

        var activeCustomers = await all
            .CountAsync(x => x.IsActive, ct);

        var cities = await all
            .Where(x => x.ResidenceCity != null &&
                        x.ResidenceCity != "")
            .Select(x => x.ResidenceCity!)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(ct);

        var query = all;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var terms = search.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

            foreach (var term in terms)
            {
                var value = term.ToLowerInvariant();

                query = query.Where(x =>
                    x.FirstName.ToLower().Contains(value) ||
                    x.LastName.ToLower().Contains(value) ||
                    (x.PhoneNumber ?? "").ToLower().Contains(value) ||
                    (x.BirthPlace ?? "").ToLower().Contains(value) ||
                    (x.ResidenceCity ?? "").ToLower().Contains(value) ||
                    (x.Address ?? "").ToLower().Contains(value));
            }
        }

        if (!string.IsNullOrWhiteSpace(city))
        {
            query = query.Where(
                x => x.ResidenceCity == city);
        }

        if (status == "active")
            query = query.Where(x => x.IsActive);

        if (status == "inactive")
            query = query.Where(x => !x.IsActive);

        if (from.HasValue && to.HasValue && from > to)
        {
            ModelState.AddModelError(
                "",
                "La data iniziale supera quella finale.");
        }

        var timezone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Rome");

        if (from.HasValue)
        {
            var start = TimeZoneInfo.ConvertTimeToUtc(
                from.Value.ToDateTime(TimeOnly.MinValue),
                timezone);

            query = query.Where(x => x.CreatedAt >= start);
        }

        if (to.HasValue && to.Value < DateOnly.MaxValue)
        {
            var end = TimeZoneInfo.ConvertTimeToUtc(
                to.Value.AddDays(1)
                    .ToDateTime(TimeOnly.MinValue),
                timezone);

            query = query.Where(x => x.CreatedAt < end);
        }

        var totalResults = await query.CountAsync(ct);

        var totalPages = Math.Max(
            1,
            (int)Math.Ceiling(
                totalResults / (double)pageSize));

        page = Math.Clamp(page, 1, totalPages);

        query = sort switch
        {
            "za" => query
                .OrderByDescending(x => x.LastName)
                .ThenByDescending(x => x.FirstName)
                .ThenBy(x => x.Id),

            "new" => query
                .OrderByDescending(x => x.CreatedAt)
                .ThenBy(x => x.Id),

            "old" => query
                .OrderBy(x => x.CreatedAt)
                .ThenBy(x => x.Id),

            _ => query
                .OrderBy(x => x.LastName)
                .ThenBy(x => x.FirstName)
                .ThenBy(x => x.Id)
        };

        var customers = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return View(new GDRFireArms.Web.Models.CustomerListViewModel
        {
            Customers = customers,
            Cities = cities,
            Search = search,
            City = city,
            Status = status,
            Sort = sort,
            From = from,
            To = to,
            Page = page,
            PageSize = pageSize,
            TotalCustomers = totalCustomers,
            ActiveCustomers = activeCustomers,
            InactiveCustomers = totalCustomers - activeCustomers,
            TotalResults = totalResults
        });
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

