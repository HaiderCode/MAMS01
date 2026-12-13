namespace Mams.Core.Constants;

/// <summary>
/// Service ticket categories, priorities, and workflow statuses.
/// </summary>
public static class TicketConstants
{
    public static class Categories
    {
        public const string CorrectiveRepair = "CorrectiveRepair";
        public const string PreventiveMaintenance = "PreventiveMaintenance";
        public const string Calibration = "Calibration";
        public const string Inspection = "Inspection";
        public const string Installation = "Installation";
        public const string Other = "Other";

        public static IReadOnlyList<string> GetAll() =>
        [
            CorrectiveRepair,
            PreventiveMaintenance,
            Calibration,
            Inspection,
            Installation,
            Other
        ];
    }

    public static class Priorities
    {
        public const string Low = "Low";
        public const string Medium = "Medium";
        public const string High = "High";
        public const string Critical = "Critical";

        public static IReadOnlyList<string> GetAll() =>
        [
            Low,
            Medium,
            High,
            Critical
        ];
    }

    public static class Statuses
    {
        public const string New = "New";
        public const string Assigned = "Assigned";
        public const string InProgress = "InProgress";
        public const string OnHold = "OnHold";
        public const string Resolved = "Resolved";
        public const string Closed = "Closed";

        public static IReadOnlyList<string> GetAll() =>
        [
            New,
            Assigned,
            InProgress,
            OnHold,
            Resolved,
            Closed
        ];
    }
}
