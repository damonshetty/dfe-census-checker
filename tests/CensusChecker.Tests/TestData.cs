using CensusChecker.Core;
using CensusChecker.Core.Rules;
using CensusChecker.Core.Validation;
using CensusChecker.Rag;

namespace CensusChecker.Tests;

public static class TestData
{
    public static readonly string DataDir = DataPaths.FindDataDir();
    public static readonly RuleCatalog Catalog = RuleCatalog.Load(DataDir);
    public static readonly GuidanceCorpus Corpus = GuidanceCorpus.Load(DataDir, Catalog);
    public static readonly CensusValidator Validator = new(Catalog);
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Links = ExplainService.LoadLinks(DataDir);

    public static string FixturesDir => Path.Combine(AppContext.BaseDirectory, "Fixtures", "rules");

    public static string Fixture(string ruleId, string kind) => File.ReadAllText(Path.Combine(FixturesDir, ruleId, kind + ".csv"));

    public static ExplainService Explain(IQuoteSelector? selector = null) =>
        new(Catalog, Corpus, selector ?? new ExtractiveQuoteSelector(), Links);

    public static IEnumerable<object[]> RuleIds() => Catalog.Rules.Select(r => new object[] { r.Rule.RuleId });
}
