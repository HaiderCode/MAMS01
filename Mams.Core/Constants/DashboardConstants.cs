// DashboardConstants.cs

namespace Mams.Core.Constants;

/// <summary>
/// Defines constants for dashboard categories, labels, and actions.
/// Used to configure dashboard cards.
/// </summary>
public static class DashboardConstants
{
    public static class Categories
    {
        public const string General = "general"; // general category for common dashboard items for users
        public const string Management = "management"; // management category for admin and management related dashboard items
        public const string Settings = "settings"; // settings category for configuration and setup related dashboard items
    }

    public static class Labels
    {
        public const string Dashboard = "dashboard";
        public const string Asset = "asset";
        public const string User = "user";
        public const string Report = "report";
        public const string Department = "department";
        public const string Location = "location";
        public const string DepartmentRepresentative = "department_representative";
        public const string ServiceTicket = "service_ticket";

        // Settings related labels
        public const string EmailTemplate = "email_template";
        public const string SystemEmail = "system_email";
        public const string Notification = "notification";
        public const string AdminEmailAddress = "admin_email_address";
        public const string SystemSettings = "system_settings";
        public const string License = "license";

    }

    public static class Actions
    {
        public const string Read = "read";
        public const string Create = "create";
        public const string Edit = "edit";
        public const string Delete = "delete";
        public const string Export = "export";
        public const string Manage = "manage";
    }

    public static IReadOnlyList<string> GetAllCategories() =>
        [
        Categories.General,
        Categories.Management,
        Categories.Settings
        ];


    // Mapping : which labels are associated with which categories
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> LabelsByCategory =
        new Dictionary<string, IReadOnlyList<string>>
        {
            { Categories.General, [ Labels.Dashboard, Labels.Asset, Labels.User, Labels.Report,Labels.Department,Labels.Location, Labels.DepartmentRepresentative, Labels.ServiceTicket] },
            { Categories.Management, [ Labels.Dashboard, Labels.Asset, Labels.User, Labels.Report,Labels.Department,Labels.Location, Labels.DepartmentRepresentative, Labels.ServiceTicket] },
            { Categories.Settings, [ Labels.EmailTemplate, Labels.SystemEmail, Labels.Notification, Labels.AdminEmailAddress, Labels.SystemSettings, Labels.License]},
        };

    // Mapping : which actions are associated with which labels & categories
    public static readonly IReadOnlyDictionary<(string Category, string Label), IReadOnlyList<string>> ActionsByLabelAndCategory =
        new Dictionary<(string, string), IReadOnlyList<string>>
        {
            // General Category
            {(Categories.General, Labels.Dashboard), [Actions.Read]},
            {(Categories.General, Labels.Asset), [Actions.Read]},
            {(Categories.General, Labels.User), [Actions.Read]},
            {(Categories.General, Labels.Report), [Actions.Read]},
            {(Categories.General, Labels.Department), [Actions.Read]},
            {(Categories.General, Labels.Location), [Actions.Read] },
            {(Categories.General, Labels.DepartmentRepresentative), [Actions.Read]},
            {(Categories.General, Labels.ServiceTicket), [Actions.Read]},

            // Management Category
            {(Categories.Management, Labels.Dashboard), [Actions.Create,Actions.Edit, Actions.Delete]},
            {(Categories.Management, Labels.Asset), [Actions.Create, Actions.Edit, Actions.Delete]},
            {(Categories.Management, Labels.User), [Actions.Create, Actions.Edit, Actions.Delete]},
            {(Categories.Management, Labels.Report), [Actions.Create, Actions.Edit, Actions.Delete, Actions.Export]},
            {(Categories.Management, Labels.Department), [Actions.Create, Actions.Edit, Actions.Delete]},
            {(Categories.Management, Labels.Location), [Actions.Create, Actions.Edit, Actions.Delete] },
            {(Categories.Management, Labels.DepartmentRepresentative), [Actions.Create, Actions.Edit, Actions.Delete]},
            {(Categories.Management, Labels.ServiceTicket), [Actions.Create, Actions.Edit, Actions.Delete]},
            
            // Settings Category
            {(Categories.Settings, Labels.EmailTemplate), [Actions.Manage]},
            {(Categories.Settings, Labels.SystemEmail),  [Actions.Manage]},
            {(Categories.Settings, Labels.Notification),  [Actions.Manage]},
            {(Categories.Settings, Labels.AdminEmailAddress),  [Actions.Manage]},
            {(Categories.Settings, Labels.SystemSettings),  [Actions.Manage]},
            {(Categories.Settings, Labels.License),  [Actions.Manage]},
        };
}
