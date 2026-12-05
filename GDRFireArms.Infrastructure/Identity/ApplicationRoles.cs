namespace GDRFireArms.Infrastructure.Identity;

public static class ApplicationRoles
{
    public const string Admin = "Admin";

    public const string Employee = "Employee";

    public const string Staff = Admin + "," + Employee;
}