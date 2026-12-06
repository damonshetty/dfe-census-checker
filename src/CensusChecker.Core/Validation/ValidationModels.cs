namespace CensusChecker.Core.Validation;

public static class ReturnStatus
{
    /// <summary>At least one error. Errors block submission.</summary>
    public const string HasErrors = "has_errors";
    /// <summary>No errors, but queries need checking. A query can be accepted with an explanation note.</summary>
    public const string QueriesToExplain = "queries_to_explain";
    /// <summary>No errors and no queries.</summary>
    public const string Ready = "ready_to_submit";
}

/// <summary>
/// One finding. It never carries a cell value, so results cannot leak pupil data.
/// Row is the file line (header = 1). Row is null for file-level findings.
/// </summary>
public sealed record Issue(
    string Id,
    string RuleId,
    string Severity,
    string Message,
    int? Row,
    string Field,
    bool Official,
    string? SourceUrl,
    string? GuidanceUrl);

public sealed record ValidationResult(
    string Status,
    int RowCount,
    IReadOnlyList<Issue> Errors,
    IReadOnlyList<Issue> Queries,
    string RulesVersion,
    string SourceVersion,
    string CheckedOn);
