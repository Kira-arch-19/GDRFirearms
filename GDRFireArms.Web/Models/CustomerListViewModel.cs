using GDRFireArms.Domain.Entities;

namespace GDRFireArms.Web.Models;

public class CustomerListViewModel
{
    public IReadOnlyList<Customer> Customers { get; set; }
        = [];

    public IReadOnlyList<string> Cities { get; set; }
        = [];

    public string Search { get; set; } = "";

    public string City { get; set; } = "";

    public string Status { get; set; } = "all";

    public string Sort { get; set; } = "az";

    public DateOnly? From { get; set; }

    public DateOnly? To { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 25;

    public int TotalCustomers { get; set; }

    public int ActiveCustomers { get; set; }

    public int InactiveCustomers { get; set; }

    public int TotalResults { get; set; }

    public int TotalPages => Math.Max(
        1,
        (int)Math.Ceiling(TotalResults / (double)PageSize));
}
