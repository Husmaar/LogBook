namespace LogBook.Client.Infrastructure;

/// <summary>The "Features" section of appsettings.json: "Admin" for the admin area, "Client" for the kiosk (no settings yet).</summary>
public sealed class FeaturesOptions
{
    public const string SectionName = "Features";

    public AdminFeatures Admin { get; set; } = new();
}

/// <summary>The "Features:Admin" section of appsettings.json.</summary>
public sealed class AdminFeatures
{
    public AdminMenuFeatures Menu { get; set; } = new();
}

/// <summary>The "Features:Admin:Menu" section of appsettings.json: which entries the admin menu shows.</summary>
public sealed class AdminMenuFeatures
{
    /// <summary>
    /// Show "Medlemmer" in the admin menu. Clubs that maintain members through the import can turn it off; the member
    /// pages stay reachable from links (e.g. Admins, SystemLog) so an administrator can still set a password.
    /// </summary>
    public bool Members { get; set; } = true;
}
