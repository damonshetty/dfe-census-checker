using System.Globalization;
using CensusChecker.Core.Csv;
using CensusChecker.Core.Rules;

namespace CensusChecker.Core.Validation;

public sealed record Hit(int? Row, string Field);

/// <summary>Generic check types. Each rule in checks-2026-27.json names one of these and passes its parameters.</summary>
public static class Checks
{
    public static readonly HashSet<string> Known = new(StringComparer.Ordinal)
    {
        "required", "allowedValues", "referenceDateForTerm", "upnCheckLetter", "unique", "upnLaCode",
        "upnCharsNumeric", "upnChar13", "duplicateComposite", "entryDateNotAfter", "proportionInDateRange"
    };

    public static IEnumerable<Hit> Run(CheckBinding b, IReadOnlyList<CensusRow> rows)
    {
        if (rows.Count == 0)
            return [];
        var school = rows[0];
        return b.Check switch
        {
            "required" => b.Scope == "school"
                ? (school.Has(b.Field) ? [] : [new Hit(school.RowNumber, b.Field)])
                : rows.Where(r => !r.Has(b.Field)).Select(r => new Hit(r.RowNumber, b.Field)),
            "allowedValues" => AllowedValues(b, rows, school),
            "referenceDateForTerm" => ReferenceDate(b, school),
            "upnCheckLetter" => PerUpnField(b, rows, v => v.Length == 13 && Upn.ExpectedCheckLetter(v) is { } e && char.ToUpperInvariant(v[0]) != e),
            "upnLaCode" => PerUpnField(b, rows, v => !Upn.InLaRanges(v.Length >= 4 ? v.Substring(1, 3) : "", b.String("laCodes") ?? "")),
            "upnCharsNumeric" => PerUpnField(b, rows, v => !CharsNumeric(v, b.Int("from", 5), b.Int("to", 12))),
            "upnChar13" => PerUpnField(b, rows, v => !Char13Ok(v, b.Strings("omit"))),
            "unique" => Duplicates(rows, r => r.Get(b.Field).ToUpperInvariant(), r => r.Has(b.Field)).Select(r => new Hit(r.RowNumber, b.Field)),
            "duplicateComposite" => Duplicates(rows,
                    r => string.Join('\u001F', b.Strings("fields").Select(f => r.Get(f).ToUpperInvariant())),
                    r => b.Strings("fields").All(r.Has))
                .Select(r => new Hit(r.RowNumber, b.Field)),
            "entryDateNotAfter" => EntryDate(b, rows, school),
            "proportionInDateRange" => Proportion(b, rows, school),
            _ => throw new InvalidOperationException($"Unknown check {b.Check}")
        };
    }

    private static IEnumerable<Hit> AllowedValues(CheckBinding b, IReadOnlyList<CensusRow> rows, CensusRow school)
    {
        var allowed = b.Strings("values").ToHashSet(StringComparer.Ordinal);
        var targets = b.Scope == "school" ? [school] : rows;
        return targets.Where(r => !allowed.Contains(r.Get(b.Field))).Select(r => new Hit(r.RowNumber, b.Field));
    }

    private static IEnumerable<Hit> ReferenceDate(CheckBinding b, CensusRow school)
    {
        var dates = b.Map("dates");
        var term = school.Get(b.String("termField") ?? CensusColumns.Term);
        var ok = dates.TryGetValue(term, out var expected) && school.Get(b.Field) == expected;
        return ok ? [] : [new Hit(school.RowNumber, b.Field)];
    }

    private static IEnumerable<Hit> PerUpnField(CheckBinding b, IReadOnlyList<CensusRow> rows, Func<string, bool> fails)
    {
        var fields = b.Strings("fields");
        foreach (var row in rows)
        {
            foreach (var field in fields)
            {
                var value = row.Get(field);
                if (value.Length > 0 && fails(value.ToUpperInvariant()))
                    yield return new Hit(row.RowNumber, field);
            }
        }
    }

    private static bool CharsNumeric(string v, int from, int to) =>
        v.Length >= to && v.Substring(from - 1, to - from + 1).All(char.IsAsciiDigit);

    private static bool Char13Ok(string v, IReadOnlyList<string> omit)
    {
        if (v.Length < 13)
            return false;
        var c = v[12];
        if (char.IsAsciiDigit(c))
            return true;
        return c is >= 'A' and <= 'Z' && !omit.Contains(c.ToString());
    }

    /// <summary>Every row that shares its key with another row (all members of the duplicate group).</summary>
    private static IEnumerable<CensusRow> Duplicates(IReadOnlyList<CensusRow> rows, Func<CensusRow, string> key, Func<CensusRow, bool> include) =>
        rows.Where(include).GroupBy(key, StringComparer.Ordinal).Where(g => g.Count() > 1).SelectMany(g => g).OrderBy(r => r.RowNumber);

    private static IEnumerable<Hit> EntryDate(CheckBinding b, IReadOnlyList<CensusRow> rows, CensusRow school)
    {
        var dates = b.Map("dates");
        var term = school.Get(b.String("termField") ?? CensusColumns.Term);
        DateOnly? limit = dates.TryGetValue(term, out var d) && TryDate(d, out var parsed) ? parsed : null;
        foreach (var row in rows)
        {
            var present = TryDate(row.Get(b.Field), out var entry);
            if (!present || (limit is not null && entry > limit))
                yield return new Hit(row.RowNumber, b.Field);
        }
    }

    private static IEnumerable<Hit> Proportion(CheckBinding b, IReadOnlyList<CensusRow> rows, CensusRow school)
    {
        var terms = b.Strings("terms");
        if (terms.Count > 0 && !terms.Contains(school.Get(CensusColumns.Term)))
            return [];
        if (b.Strings("excludePhases").Contains(school.Get(CensusColumns.Phase)))
            return [];
        if (!TryDate(b.String("from") ?? "", out var from) || !TryDate(b.String("to") ?? "", out var to))
            return [];
        var inRange = rows.Count(r => TryDate(r.Get(b.Field), out var e) && e >= from && e <= to);
        return inRange / (double)rows.Count > b.Double("maxRatio", 1.0) ? [new Hit(null, b.Field)] : [];
    }

    public static bool TryDate(string text, out DateOnly date) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
