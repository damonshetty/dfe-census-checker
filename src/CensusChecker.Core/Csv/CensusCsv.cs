using System.Text;

namespace CensusChecker.Core.Csv;

/// <summary>The simplified, flat CSV layout this demo accepts. It is not the official CBDS XML format.</summary>
public static class CensusColumns
{
    public const string Term = "Term";
    public const string ReferenceDate = "ReferenceDate";
    public const string SchoolName = "SchoolName";
    public const string Phase = "Phase";
    public const string Upn = "UPN";
    public const string FormerUpn = "FormerUPN";
    public const string Surname = "Surname";
    public const string Forename = "Forename";
    public const string Sex = "Sex";
    public const string Dob = "DOB";
    public const string EntryDate = "EntryDate";

    public static readonly string[] All = [Term, ReferenceDate, SchoolName, Phase, Upn, FormerUpn, Surname, Forename, Sex, Dob, EntryDate];
    public static readonly string[] Required = [Term, ReferenceDate, SchoolName, Phase, Upn, Surname, Forename, Sex, Dob, EntryDate];
    public static readonly string[] SchoolLevel = [Term, ReferenceDate, SchoolName, Phase];
}

/// <summary>One data row. RowNumber is the line in the file, counting the header as row 1.</summary>
public sealed class CensusRow
{
    private readonly Dictionary<string, string> _values;
    public int RowNumber { get; }

    public CensusRow(int rowNumber, Dictionary<string, string> values)
    {
        RowNumber = rowNumber;
        _values = values;
    }

    public string Get(string column) => _values.TryGetValue(column, out var v) ? v.Trim() : "";
    public bool Has(string column) => Get(column).Length > 0;
}

public sealed record CsvParseResult(IReadOnlyList<string> Headers, IReadOnlyList<CensusRow> Rows, IReadOnlyList<string> Problems);

public static class CensusCsv
{
    public const int MaxRows = 10_000;

    public static CsvParseResult Parse(string text)
    {
        var problems = new List<string>();
        if (text.Length > 0 && text[0] == '\uFEFF')
            text = text[1..];
        var records = ReadRecords(text);
        if (records.Count == 0 || records[0].All(string.IsNullOrWhiteSpace))
            return new CsvParseResult([], [], ["The file is empty. Add a header row and at least one pupil row."]);

        var headers = records[0].Select(h => h.Trim()).ToList();
        var map = new Dictionary<int, string>();
        for (var i = 0; i < headers.Count; i++)
        {
            var known = CensusColumns.All.FirstOrDefault(c => string.Equals(c, headers[i], StringComparison.OrdinalIgnoreCase));
            if (known is not null && !map.ContainsValue(known))
                map[i] = known;
        }
        foreach (var required in CensusColumns.Required)
        {
            if (!map.ContainsValue(required))
                problems.Add($"The header row is missing the {required} column.");
        }

        var rows = new List<CensusRow>();
        for (var r = 1; r < records.Count; r++)
        {
            var record = records[r];
            if (record.All(string.IsNullOrWhiteSpace))
                continue;
            if (rows.Count >= MaxRows)
            {
                problems.Add($"The file has more than {MaxRows} pupil rows. This demo checks up to {MaxRows}.");
                break;
            }
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (index, column) in map)
                values[column] = index < record.Count ? record[index] : "";
            rows.Add(new CensusRow(r + 1, values));
        }
        if (rows.Count == 0 && problems.Count == 0)
            problems.Add("The file has a header row but no pupil rows.");
        return new CsvParseResult(headers, rows, problems);
    }

    /// <summary>RFC 4180 style reader: commas, double-quoted fields, doubled quotes, CRLF or LF.</summary>
    private static List<List<string>> ReadRecords(string text)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else quoted = false;
                }
                else field.Append(c);
                continue;
            }
            switch (c)
            {
                case '"' when field.Length == 0: quoted = true; break;
                case ',': record.Add(field.ToString()); field.Clear(); break;
                case '\r': break;
                case '\n':
                    record.Add(field.ToString()); field.Clear();
                    records.Add(record); record = [];
                    break;
                default: field.Append(c); break;
            }
        }
        if (field.Length > 0 || record.Count > 0)
        {
            record.Add(field.ToString());
            records.Add(record);
        }
        return records;
    }
}
