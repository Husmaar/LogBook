#nullable enable
namespace LogBook.Core.Auth
{
    /// <summary>Authorization policy names (Docs/Concepts/Authorization.md, section 4.2). Registered by AddLogBookAuth.</summary>
    public static class Policies
    {
        /// <summary>Any admin role. The whole /Admin folder and admin-only API writes.</summary>
        public const string AdminArea = "AdminArea";

        /// <summary>SuperAdmin only: the SystemLog viewer (Pages/Admin/Site/Log) and future site settings.</summary>
        public const string SuperAdmin = "SuperAdmin";

        /// <summary>A valid X-Api-Key header (the ApiKey scheme): the statistics API for the club's website (Docs/StatisticsApi.md).</summary>
        public const string StatisticsApi = "StatisticsApi";
    }
}
