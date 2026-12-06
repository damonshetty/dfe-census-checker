namespace CensusChecker.Core.Validation;

/// <summary>
/// UPN helpers. The check-letter table (0=A ... 22=Z, no I, O or S) is from rule 1510 in the v1.3 spreadsheet.
/// The weights (each character multiplied by its character number, 2 to 13) are from the UPN guide, Annex A.
/// </summary>
public static class Upn
{
    public const string CheckLetters = "ABCDEFGHJKLMNPQRTUVWXYZ";

    /// <summary>Returns the expected check letter, or null when characters 2-13 cannot be scored.</summary>
    public static char? ExpectedCheckLetter(string upn)
    {
        if (upn.Length != 13)
            return null;
        var sum = 0;
        for (var position = 2; position <= 13; position++)
        {
            var c = char.ToUpperInvariant(upn[position - 1]);
            int value;
            if (char.IsAsciiDigit(c))
                value = c - '0';
            else if (position == 13 && CheckLetters.IndexOf(c) >= 0)
                value = CheckLetters.IndexOf(c);
            else
                return null;
            sum += value * position;
        }
        return CheckLetters[sum % 23];
    }

    public static bool HasCorrectCheckLetter(string upn)
    {
        var expected = ExpectedCheckLetter(upn);
        return expected is not null && char.ToUpperInvariant(upn[0]) == expected;
    }

    /// <summary>Builds a UPN with the correct check letter from its 12 trailing characters (LA, establishment, year, serial).</summary>
    public static string WithCheckLetter(string last12)
    {
        if (last12.Length != 12)
            throw new ArgumentException("Need 12 characters.", nameof(last12));
        var letter = ExpectedCheckLetter("A" + last12) ?? throw new ArgumentException("Characters cannot be scored.", nameof(last12));
        return letter + last12;
    }

    public static bool InLaRanges(string code, string ranges)
    {
        if (code.Length != 3 || !code.All(char.IsAsciiDigit))
            return false;
        var n = int.Parse(code, System.Globalization.CultureInfo.InvariantCulture);
        foreach (var part in ranges.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bits = part.Split('-', StringSplitOptions.TrimEntries);
            var lo = int.Parse(bits[0], System.Globalization.CultureInfo.InvariantCulture);
            var hi = bits.Length > 1 ? int.Parse(bits[1], System.Globalization.CultureInfo.InvariantCulture) : lo;
            if (n >= lo && n <= hi)
                return true;
        }
        return false;
    }
}
