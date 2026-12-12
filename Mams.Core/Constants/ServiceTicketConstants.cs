namespace Mams.Core.Constants;

public static class ServiceTicketConstants
{
    public static class Type
    {
        public const string Maintenance = "maintenance";
        public const string Defect = "defect";
        public const string Inspection = "inspection";
        public const string Calibration = "calibration";
        public const string Installation = "installation";
        public const string Decommission = "decommission";
        public const string Training = "training";
        public const string Upgrade = "upgrade";
        public const string SoftwareIssue = "software.issue";
        public const string Transportation = "transportation";
        public const string MissingAsset = "missing.asset";
        public const string Other = "other";
    }

    public static IReadOnlyList<string> GetAllTypes() =>
        [
            Type.Maintenance,
            Type.Defect,
            Type.Inspection,
            Type.Calibration,
            Type.Installation,
            Type.Decommission,
            Type.Training,
            Type.Upgrade,
            Type.SoftwareIssue,
            Type.Transportation,
            Type.MissingAsset,
            Type.Other,
        ];

    public static class Stage
    {
        public const string New = "new";
        public const string Assigned = "assigned";
        public const string InProgress = "in.progress";

        public const string AwaitingUser = "awaiting.user";
        public const string AwaitingVendor = "awaiting.vendor";
        public const string AwaitingOffer = "awaiting.offer";
        public const string AwaitingParts = "awaiting.parts";
        public const string AwaitingManagement = "awaiting.management";

        public const string Resolved = "resolved";
        public const string Closed = "closed";

        public const string OnHold = "on.hold";
        public const string Cancelled = "cancelled";

    }

    public static IReadOnlyList<string> GetAllStages() =>
        [
            Stage.New,
            Stage.Assigned,
            Stage.InProgress,
            Stage.AwaitingUser,
            Stage.AwaitingVendor,
            Stage.AwaitingOffer,
            Stage.AwaitingParts,
            Stage.AwaitingManagement,
            Stage.Resolved,
            Stage.Closed,
            Stage.OnHold,
            Stage.Cancelled,
        ];
}