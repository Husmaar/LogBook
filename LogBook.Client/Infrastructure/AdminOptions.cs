namespace LogBook.Client.Infrastructure;

/// <summary>The "Admin" section of appsettings.json.</summary>
public sealed class AdminOptions
{
    public const string SectionName = "Admin";

    /// <summary>
    /// Show "Medlemmer" in the admin menu. Clubs that maintain members through the import can turn it off; the member
    /// pages stay reachable from links (e.g. Admins, SystemLog) so an administrator can still set a password.
    /// </summary>
    public bool ShowMembersMenu { get; set; } = true;
}
