namespace CensusChecker.Tests;

/// <summary>One fixture pair per official rule: the rule must fire on fires.csv and must not fire on passes.csv.</summary>
public class RuleTheoryTests
{
    [Theory]
    [MemberData(nameof(TestData.RuleIds), MemberType = typeof(TestData))]
    public void Rule_fires_on_its_failing_fixture(string ruleId)
    {
        var result = TestData.Validator.Validate(TestData.Fixture(ruleId, "fires"));
        var all = result.Errors.Concat(result.Queries).ToList();
        Assert.Contains(all, i => i.RuleId == ruleId);
        Assert.DoesNotContain(all, i => i.RuleId == "FILE");
    }

    [Theory]
    [MemberData(nameof(TestData.RuleIds), MemberType = typeof(TestData))]
    public void Rule_passes_on_its_passing_fixture(string ruleId)
    {
        var result = TestData.Validator.Validate(TestData.Fixture(ruleId, "passes"));
        var all = result.Errors.Concat(result.Queries).ToList();
        Assert.DoesNotContain(all, i => i.RuleId == ruleId);
        Assert.DoesNotContain(all, i => i.RuleId == "FILE");
    }

    [Theory]
    [MemberData(nameof(TestData.RuleIds), MemberType = typeof(TestData))]
    public void Finding_uses_the_official_severity_and_wording(string ruleId)
    {
        var rule = TestData.Catalog.Find(ruleId)!.Rule;
        var result = TestData.Validator.Validate(TestData.Fixture(ruleId, "fires"));
        var issue = result.Errors.Concat(result.Queries).First(i => i.RuleId == ruleId);
        Assert.Equal(rule.Severity, issue.Severity);
        Assert.Equal(rule.OfficialMessage, issue.Message);
        Assert.Equal(rule.Source.Url, issue.SourceUrl);
        Assert.True(issue.Official);
        if (rule.Severity == "error") Assert.Contains(issue, result.Errors); else Assert.Contains(issue, result.Queries);
    }
}
