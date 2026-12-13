namespace Mams.Core.Constants;

/// <summary>
/// Granular module permissions and default role-to-permission mappings.
/// </summary>
public static class PermissionsConstants
{
    public static class Users
    {
        public const string View = "users.view";
        public const string Approve = "users.approve";
        public const string Manage = "users.manage";
    }

    public static class Locations
    {
        public const string View = "locations.view";
        public const string Manage = "locations.manage";
    }

    public static class Assets
    {
        public const string View = "assets.view";
        public const string Create = "assets.create";
        public const string Edit = "assets.edit";
        public const string Delete = "assets.delete";
    }

    public static class Tickets
    {
        public const string View = "tickets.view";
        public const string Create = "tickets.create";
        public const string Edit = "tickets.edit";
        public const string Assign = "tickets.assign";
        public const string Resolve = "tickets.resolve";
        public const string Delete = "tickets.delete";
    }

    public static IReadOnlyList<string> GetAll() =>
    [
        Users.View, Users.Approve, Users.Manage,
        Locations.View, Locations.Manage,
        Assets.View, Assets.Create, Assets.Edit, Assets.Delete,
        Tickets.View, Tickets.Create, Tickets.Edit, Tickets.Assign, Tickets.Resolve, Tickets.Delete
    ];

    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> RolePermissionsMap =
        new Dictionary<string, IReadOnlyList<string>>
        {
            [RolesConstants.Admin] = GetAll(),
            [RolesConstants.Superuser] =
            [
                Users.View, Users.Approve,
                Locations.View, Locations.Manage,
                Assets.View, Assets.Create, Assets.Edit,
                Tickets.View, Tickets.Create, Tickets.Edit, Tickets.Assign, Tickets.Resolve
            ],
            [RolesConstants.Technician] =
            [
                Locations.View,
                Assets.View,
                Tickets.View, Tickets.Create, Tickets.Edit, Tickets.Resolve
            ],
            [RolesConstants.User] =
            [
                Locations.View,
                Assets.View,
                Tickets.View, Tickets.Create, Tickets.Edit
            ]
        };
}
