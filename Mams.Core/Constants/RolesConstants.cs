namespace Mams.Core.Constants;

/// <summary>
/// System roles ordered by authority.
/// </summary>
public static class RolesConstants
{
    public const string Admin = "admin";
    public const string Superuser = "superuser";
    public const string Technician = "technician";
    public const string User = "user";

    public static IReadOnlyList<string> GetAll() =>
    [
        Admin,
        Superuser,
        Technician,
        User
    ];
}
