using CensusChecker.Core.Csv;
using CensusChecker.Core.Synthetic;
using CensusChecker.Core.Validation;

namespace CensusChecker.Tests;

public class UpnTests
{
    [Fact]
    public void Worked_example_from_the_UPN_guide_annex_A_has_check_letter_H()
    {
        // UPNs: guide for schools and local authorities v1.2, Annex A: example H801200001001, remainder 7 = H.
        Assert.Equal('H', Upn.ExpectedCheckLetter("H801200001001"));
        Assert.True(Upn.HasCorrectCheckLetter("H801200001001"));
        Assert.False(Upn.HasCorrectCheckLetter("A801200001001"));
    }

    [Theory]
    [InlineData("0010000260A")]
    [InlineData("00100002601")]
    public void Check_letter_needs_twelve_scoreable_characters(string tooShort) =>
        Assert.Null(Upn.ExpectedCheckLetter("X" + tooShort));

    [Fact]
    public void Letter_at_character_13_is_scored_with_the_check_letter_table()
    {
        var temp = Upn.WithCheckLetter("00100002601A");
        Assert.True(Upn.HasCorrectCheckLetter(temp));
    }

    [Theory]
    [InlineData("001", true)]
    [InlineData("420", true)]
    [InlineData("896", true)]
    [InlineData("006", false)]
    [InlineData("999", false)]
    [InlineData("12A", false)]
    public void LA_code_ranges_match_rule_1530(string code, bool expected)
    {
        var ranges = TestData.Catalog.Find("1530")!.Binding.String("laCodes")!;
        Assert.Equal(expected, Upn.InLaRanges(code, ranges));
    }

    [Fact]
    public void Synthetic_UPNs_are_valid_but_obviously_fake()
    {
        for (var i = 1; i <= 500; i++)
        {
            var upn = SyntheticFileGenerator.FakeUpn(i);
            Assert.True(Upn.HasCorrectCheckLetter(upn), upn);
            Assert.Equal("0010000", upn.Substring(1, 7)); // pseudo LA 001, establishment 0000
        }
    }
}

public class CsvTests
{
    [Fact]
    public void Quoted_fields_with_commas_and_quotes_are_read()
    {
        var csv = SyntheticFileGenerator.Header + "\nAUT,2026-10-01,\"Demo, \"\"Synthetic\"\" School\",PS,X,,A,B,M,2018-01-01,2025-09-01\n";
        var parsed = CensusCsv.Parse(csv);
        Assert.Single(parsed.Rows);
        Assert.Equal("Demo, \"Synthetic\" School", parsed.Rows[0].Get("SchoolName"));
        Assert.Equal(2, parsed.Rows[0].RowNumber);
    }

    [Fact]
    public void Byte_order_mark_and_CRLF_are_accepted()
    {
        var csv = "\uFEFF" + SyntheticFileGenerator.Generate(12, false).Replace("\n", "\r\n");
        var result = TestData.Validator.Validate(csv);
        Assert.Equal(ReturnStatus.Ready, result.Status);
        Assert.Equal(12, result.RowCount);
    }

    [Fact]
    public void Missing_header_columns_are_reported_as_file_problems_not_official_rules()
    {
        var result = TestData.Validator.Validate("Term,SchoolName\nAUT,Demo\n");
        Assert.Equal(ReturnStatus.HasErrors, result.Status);
        Assert.All(result.Errors, e => { Assert.Equal("FILE", e.RuleId); Assert.False(e.Official); });
        Assert.Contains(result.Errors, e => e.Message.Contains("UPN column"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\n")]
    public void Empty_file_is_a_file_problem(string csv)
    {
        var result = TestData.Validator.Validate(csv);
        Assert.Single(result.Errors);
        Assert.Equal("FILE", result.Errors[0].RuleId);
    }

    [Fact]
    public void Header_only_file_is_a_file_problem()
    {
        var result = TestData.Validator.Validate(SyntheticFileGenerator.Header + "\n");
        Assert.Contains(result.Errors, e => e.Message.Contains("no pupil rows"));
    }
}

public class ValidatorTests
{
    [Fact]
    public void Clean_synthetic_file_is_ready_to_submit()
    {
        var result = TestData.Validator.Validate(SyntheticFileGenerator.Generate(30, seedErrors: false));
        Assert.Equal(ReturnStatus.Ready, result.Status);
        Assert.Empty(result.Errors);
        Assert.Empty(result.Queries);
    }

    [Fact]
    public void Seeded_synthetic_file_hits_the_expected_rules()
    {
        var result = TestData.Validator.Validate(SyntheticFileGenerator.Generate(20, seedErrors: true));
        var ids = result.Errors.Concat(result.Queries).Select(i => i.RuleId).ToHashSet();
        Assert.Superset(new HashSet<string> { "1500", "1510", "1520", "1580", "1590", "1610", "1620Q", "1880" }, ids);
        Assert.Equal(ReturnStatus.HasErrors, result.Status);
    }

    [Fact]
    public void Queries_alone_give_queries_to_explain_status()
    {
        var result = TestData.Validator.Validate(TestData.Fixture("1620Q", "fires"));
        Assert.Empty(result.Errors);
        Assert.NotEmpty(result.Queries);
        Assert.Equal(ReturnStatus.QueriesToExplain, result.Status);
    }

    [Fact]
    public void Row_numbers_count_the_header_as_row_one()
    {
        var result = TestData.Validator.Validate(TestData.Fixture("1580", "fires"));
        Assert.Equal(3, result.Errors.Single(e => e.RuleId == "1580").Row);
    }

    [Fact]
    public void Rule_1890Q_only_applies_to_the_spring_census()
    {
        var spring = TestData.Fixture("1890Q", "fires");
        var autumn = spring.Replace("SPR,2027-01-14", "AUT,2026-10-01");
        Assert.Contains(TestData.Validator.Validate(spring).Queries, q => q.RuleId == "1890Q");
        Assert.DoesNotContain(TestData.Validator.Validate(autumn).Queries, q => q.RuleId == "1890Q");
    }

    [Fact]
    public void Results_never_contain_cell_values()
    {
        var csv = SyntheticFileGenerator.Generate(20, seedErrors: true);
        var json = System.Text.Json.JsonSerializer.Serialize(TestData.Validator.Validate(csv));
        Assert.DoesNotMatch(CensusChecker.Core.Privacy.PupilDataMasker.UpnPattern(), json);
        Assert.DoesNotContain("Pupil 0", json);
        Assert.DoesNotContain("Demo Primary", json);
    }
}
