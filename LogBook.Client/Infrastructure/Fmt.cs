using System.Globalization;

namespace LogBook.Client.Infrastructure;

/// <summary>
/// Display formatting that follows the request's UI culture. Model binding runs invariant (see Program.cs),
/// so every value shown to the user goes through here instead of plain ToString().
/// </summary>
public static class Fmt
{
    private static CultureInfo Culture => CultureInfo.CurrentUICulture;

    public const string Dash = "–";

    public static string Date(DateTime? value) => value?.ToString("d", Culture) ?? Dash;

    public static string DateTime(DateTime? value) => value?.ToString("g", Culture) ?? Dash;

    public static string Text(string? value) => string.IsNullOrWhiteSpace(value) ? Dash : value;

    public static string Num<T>(T? value) where T : struct, IFormattable
        => value?.ToString(null, Culture) ?? Dash;

    public static string Num<T>(T value) where T : struct, IFormattable
        => value.ToString(null, Culture);

    public static string Money(decimal? value) => value?.ToString("N2", Culture) ?? Dash;
}
