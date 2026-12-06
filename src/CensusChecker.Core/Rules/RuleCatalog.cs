using CensusChecker.Core.Validation;
using System.Text.Json;

namespace CensusChecker.Core.Rules;

public sealed record BoundRule(RuleDefinition Rule, CheckBinding Binding);

/// <summary>The loaded rule set. Rules are data: wording and severity come only from rules-2026-27.json.</summary>
public sealed class RuleCatalog
{
    public string RulesVersion { get; }
    public string SourceVersion { get; }
    public string CheckedOn { get; }
    public IReadOnlyList<BoundRule> Rules { get; }

    private RuleCatalog(RuleFile rules, CheckFile checks)
    {
        RulesVersion = rules.RulesVersion;
        SourceVersion = rules.SourceVersion;
        CheckedOn = rules.CheckedOn;
        if (!string.Equals(rules.RulesVersion, checks.RulesVersion, StringComparison.Ordinal)
            || !string.Equals(rules.SourceVersion, checks.SourceVersion, StringComparison.Ordinal))
            throw new InvalidDataException("Rule file and check bindings are for different versions.");

        var bound = new List<BoundRule>();
        foreach (var rule in rules.Rules)
        {
            if (rule.Severity is not (Severity.Error or Severity.Query))
                throw new InvalidDataException($"Rule {rule.RuleId} has an unknown severity.");
            var binding = checks.Bindings.SingleOrDefault(b => b.RuleId == rule.RuleId)
                ?? throw new InvalidDataException($"Rule {rule.RuleId} has no check binding.");
            if (!Checks.Known.Contains(binding.Check))
                throw new InvalidDataException($"Rule {rule.RuleId} uses unknown check '{binding.Check}'.");
            bound.Add(new BoundRule(rule, binding));
        }
        var orphan = checks.Bindings.FirstOrDefault(b => rules.Rules.All(r => r.RuleId != b.RuleId));
        if (orphan is not null)
            throw new InvalidDataException($"Binding {orphan.RuleId} has no official rule.");
        Rules = bound;
    }

    public BoundRule? Find(string? ruleId) =>
        Rules.FirstOrDefault(r => string.Equals(r.Rule.RuleId, ruleId?.Trim(), StringComparison.OrdinalIgnoreCase));

    public static RuleCatalog Load(string dataDir)
    {
        var rules = JsonSerializer.Deserialize<RuleFile>(File.ReadAllText(Path.Combine(dataDir, "rules", "rules-2026-27.json")), RulesJson.Options)
            ?? throw new InvalidDataException("rules-2026-27.json is empty.");
        var checks = JsonSerializer.Deserialize<CheckFile>(File.ReadAllText(Path.Combine(dataDir, "rules", "checks-2026-27.json")), RulesJson.Options)
            ?? throw new InvalidDataException("checks-2026-27.json is empty.");
        return new RuleCatalog(rules, checks);
    }

    public static RuleCatalog LoadDefault() => Load(DataPaths.FindDataDir());
}
