namespace GDRFireArms.Web.Models;

public class RegisterActivitiesViewModel
{
    public Guid CustomerId { get; set; }

    public DateOnly? OperationDate { get; set; }

    public List<ActivityRowViewModel> Rows { get; set; }
        = [new()];
}

public class ActivityRowViewModel
{
    public string Category { get; set; } = "";


    public List<Guid> DocumentIds { get; set; } = [];
}
