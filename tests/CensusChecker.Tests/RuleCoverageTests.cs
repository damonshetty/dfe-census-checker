using System.Text.Json;
using System.Text.RegularExpressions;

namespace CensusChecker.Tests;

/// <summary>The CI "rule coverage" gate: every rule has fixtures, a source URL, a binding and parameters quoted from the official text.</summary>
[Trait("Category", "RuleCoverage")]
public class RuleCoverageTests
{
    private const string Xlsx = "https://assets.publishing.service.gov.uk/media/6ac3bd161ef3e896de97939b/2026-2027_School_Census_Validations_v1.3.xlsx";

    [Fact]
    public void Exactly_the_fifteen_approved_rules_are_loaded()
    {
        var ids = TestData.Catalog.Rules.Select(r => r.Rule.RuleId).ToArray();
        Assert.Equal(["100", "110", "120", "1500", "1510", "1520", "1530", "1540", "1550", "1580", "1590", "1610", "1620Q", "1880", "1890Q"], ids);
        Assert.Equal("2026-27", TestData.Catalog.RulesVersion);
        Assert.Equal("v1.3", TestData.Catalog.SourceVersion);
    }

    [Theory]
    [MemberData(nameof(TestData.RuleIds), MemberType = typeof(TestData))]
    public void Every_rule_has_both_fixtures(string ruleId)
    {
        Assert.True(File.Exists(Path.Combine(TestData.FixturesDir, ruleId, "fires.csv")), $"{ruleId} has no fires.csv");
        Assert.True(File.Exists(Path.Combine(TestData.FixturesDir, ruleId, "passes.csv")), $"{ruleId} has no passes.csv");
    }

    [Fact]
    public void No_fixture_folder_exists_for_an_unknown_rule()
    {
        var known = TestData.Catalog.Rules.Select(r => r.Rule.RuleId).ToHashSet();
        foreach (var dir in Directory.GetDirectories(TestData.FixturesDir))
            Assert.Contains(Path.GetFileName(dir), known);
    }

    [Theory]
    [MemberData(nameof(TestData.RuleIds), MemberType = typeof(TestData))]
    public void Every_rule_has_an_official_source_and_guidance_url(string ruleId)
    {
        var rule = TestData.Catalog.Find(ruleId)!.Rule;
        Assert.Equal(Xlsx, rule.Source.Url);
        Assert.StartsWith("https://www.gov.uk/guidance/complete-the-school-census", rule.GuidanceUrl);
        Assert.False(string.IsNullOrWhiteSpace(rule.OfficialMessage));
        Assert.False(string.IsNullOrWhiteSpace(rule.OfficialCheck));
        Assert.Contains(rule.Severity, new[] { "error", "query" });
        Assert.Equal(rule.Severity == "query", ruleId.EndsWith('Q'));
        Assert.Equal("2026-12-06", rule.CheckedOn);
    }

    [Theory]
    [MemberData(nameof(TestData.RuleIds), MemberType = typeof(TestData))]
    public void Check_parameters_are_copied_from_the_official_text_or_cite_another_source(string ruleId)
    {
        var bound = TestData.Catalog.Find(ruleId)!;
        var official = Regex.Replace(bound.Rule.OfficialCheck, @"\s+", " ");
        var p = bound.Binding.Params;
        if (bound.Binding.ParamsSource is { } other)
        {
            Assert.StartsWith("https://", other.Url);
            Assert.False(string.IsNullOrWhiteSpace(other.Note));
        }
        else if (p.ValueKind == JsonValueKind.Object)
        {
            foreach (var value in bound.Binding.Strings("values"))
                Assert.Contains("'" + value + "'", official);
            foreach (var date in bound.Binding.Map("dates").Values)
                Assert.Contains(date, official);
            if (bound.Binding.String("laCodes") is { } la)
                Assert.Contains(la, official);
            if (bound.Binding.String("from") is { } from)
                Assert.Contains(from, official);
            if (bound.Binding.String("to") is { } to)
                Assert.Contains(to, official);
        }
        Assert.Contains("<" + bound.Binding.Field + ">", bound.Rule.OfficialCheck.Replace("<PupilOnRoll>", ""));
    }

    [Theory]
    [MemberData(nameof(TestData.RuleIds), MemberType = typeof(TestData))]
    public void Every_rule_links_to_guidance_sections_that_exist(string ruleId)
    {
        Assert.True(TestData.Links.ContainsKey(ruleId), $"{ruleId} has no guidance link");
        var docs = TestData.Explain().LinkedDocuments(ruleId);
        Assert.NotEmpty(docs);
        foreach (var section in TestData.Links[ruleId])
            Assert.Contains(docs, d => d.Title.EndsWith(" – " + section, StringComparison.Ordinal));
    }
}
