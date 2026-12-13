namespace Mams.Core.Constants;

/// <summary>
/// Medical asset lifecycle statuses and equipment categories.
/// </summary>
public static class AssetConstants
{
    public static class Statuses
    {
        public const string Active = "Active";
        public const string InMaintenance = "InMaintenance";
        public const string OutOfService = "OutOfService";
        public const string Retired = "Retired";

        public static IReadOnlyList<string> GetAll() =>
        [
            Active,
            InMaintenance,
            OutOfService,
            Retired
        ];
    }

    public static class Categories
    {
        public const string Diagnostic = "Diagnostic";
        public const string Monitoring = "Monitoring";
        public const string LifeSupport = "LifeSupport";
        public const string Surgical = "Surgical";
        public const string Laboratory = "Laboratory";
        public const string Imaging = "Imaging";
        public const string Therapeutic = "Therapeutic";
        public const string Other = "Other";

        public static IReadOnlyList<string> GetAll() =>
        [
            Diagnostic,
            Monitoring,
            LifeSupport,
            Surgical,
            Laboratory,
            Imaging,
            Therapeutic,
            Other
        ];
    }
}
