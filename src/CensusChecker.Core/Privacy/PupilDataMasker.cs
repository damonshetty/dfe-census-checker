using System.Text.RegularExpressions;

namespace CensusChecker.Core.Privacy;

/// <summary>
/// Removes pupil identifiers before any text reaches the explain or AI step:
/// UPN-shaped strings, dates (DOB) and any names the caller knows about.
/// </summary>
public static partial class PupilDataMasker
{
    public const string UpnToken = "[UPN]";
    public const string DateToken = "[DATE]";
    public const string NameToken = "[NAME]";

    /// <summary>A UPN shape: a letter, 11 digits, then a digit or letter. Used by tests to prove nothing leaks.</summary>
    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Za-z]\d{11}[A-Za-z0-9](?![A-Za-z0-9])", RegexOptions.CultureInvariant)]
    public static partial Regex UpnPattern();

    [GeneratedRegex(@"\b\d{4}-\d{2}-\d{2}\b|\b\d{1,2}[/.-]\d{1,2}[/.-]\d{2,4}\b", RegexOptions.CultureInvariant)]
    private static partial Regex DatePattern();

    [GeneratedRegex(@"(?<![A-Za-z0-9])[A-Za-z]\d{3,}[A-Za-z0-9]*", RegexOptions.CultureInvariant)]
    private static partial Regex UpnLike();

    public static string Mask(string? text, IEnumerable<string>? knownNames = null)
    {
        if (string.IsNullOrEmpty(text))
            return "";
        var masked = UpnPattern().Replace(text, UpnToken);
        masked = UpnLike().Replace(masked, UpnToken);
        masked = DatePattern().Replace(masked, DateToken);
        if (knownNames is not null)
        {
            foreach (var name in knownNames.Where(n => !string.IsNullOrWhiteSpace(n) && n.Trim().Length >= 2).Select(n => n.Trim()).Distinct())
                masked = Regex.Replace(masked, @"\b" + Regex.Escape(name) + @"\b", NameToken, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }
        return masked;
    }

    public static bool ContainsUpn(string? text) => !string.IsNullOrEmpty(text) && UpnPattern().IsMatch(text);
}
