using CensusChecker.Core.Csv;
using CensusChecker.Core.Rules;

namespace CensusChecker.Core.Validation;

public interface ICensusValidator
{
    ValidationResult Validate(string csvText);
}

/// <summary>Runs every rule in the catalog over an in-memory CSV. Nothing is stored or logged.</summary>
public sealed class CensusValidator(RuleCatalog catalog) : ICensusValidator
{
    public const string FileProblemId = "FILE";

    public RuleCatalog Catalog => catalog;

    public ValidationResult Validate(string csvText)
    {
        var parsed = CensusCsv.Parse(csvText ?? "");
        var errors = new List<Issue>();
        var queries = new List<Issue>();

        var n = 0;
        foreach (var problem in parsed.Problems)
            errors.Add(new Issue($"file-{++n}", FileProblemId, Severity.Error, problem, null, "File", false, null, null));

        var headerBroken = parsed.Problems.Any(p => p.StartsWith("The header row", StringComparison.Ordinal) || p.StartsWith("The file is empty", StringComparison.Ordinal));
        if (!headerBroken)
        {
            foreach (var bound in catalog.Rules)
            {
                foreach (var hit in Checks.Run(bound.Binding, parsed.Rows))
                {
                    var rule = bound.Rule;
                    var issue = new Issue(
                        $"r{rule.RuleId}-{hit.Row?.ToString() ?? "file"}-{hit.Field}",
                        rule.RuleId,
                        rule.Severity,
                        rule.OfficialMessage,
                        hit.Row,
                        hit.Field,
                        true,
                        rule.Source.Url,
                        rule.GuidanceUrl);
                    (rule.Severity == Severity.Error ? errors : queries).Add(issue);
                }
            }
        }

        static IReadOnlyList<Issue> Sorted(List<Issue> list) =>
            list.OrderBy(i => i.Row ?? 0).ThenBy(i => i.Field, StringComparer.Ordinal).ThenBy(i => i.RuleId, StringComparer.Ordinal).ToList();

        var status = errors.Count > 0 ? ReturnStatus.HasErrors : queries.Count > 0 ? ReturnStatus.QueriesToExplain : ReturnStatus.Ready;
        return new ValidationResult(status, parsed.Rows.Count, Sorted(errors), Sorted(queries), catalog.RulesVersion, catalog.SourceVersion, catalog.CheckedOn);
    }
}
