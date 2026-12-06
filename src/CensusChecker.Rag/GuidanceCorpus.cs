using System.Text.Json;
using CensusChecker.Core;
using CensusChecker.Core.Rules;

namespace CensusChecker.Rag;

/// <summary>
/// The searchable corpus: dated snapshots of GOV.UK school census guidance (Open Government Licence v3.0)
/// plus the wording of each official validation rule from rules-2026-27.json.
/// </summary>
public sealed class GuidanceCorpus
{
    public const string KindGuidance = "guidance";
    public const string KindRule = "rule";

    public IReadOnlyList<CorpusDocument> Documents { get; }
    public IReadOnlyDictionary<string, PreparedDocument> Prepared { get; }
    public Bm25Index Index { get; }
    public string SnapshotDate { get; }

    private sealed class SnapshotFile
    {
        public string SnapshotDate { get; set; } = "";
        public List<SnapshotDoc> Documents { get; set; } = [];
    }

    private sealed class SnapshotDoc
    {
        public string Id { get; set; } = "";
        public string Page { get; set; } = "";
        public string Section { get; set; } = "";
        public string Url { get; set; } = "";
        public string Text { get; set; } = "";
    }

    public GuidanceCorpus(IReadOnlyList<CorpusDocument> documents, string snapshotDate)
    {
        Documents = documents;
        SnapshotDate = snapshotDate;
        var prepared = new Dictionary<string, PreparedDocument>(StringComparer.Ordinal);
        var indexInput = new List<(CorpusDocument, IReadOnlyList<string>)>();
        foreach (var doc in documents)
        {
            var clean = ContentSanitizer.Clean(doc.Text);
            // Section headings are indexed twice with the text so "census dates" finds the census dates section.
            var tokens = Tokenizer.Tokenize(doc.Title + " " + doc.Title + " " + clean.Text);
            prepared[doc.Id] = new PreparedDocument
            {
                Document = doc,
                SanitizedText = clean.Text,
                InjectionFlagged = clean.InjectionFlagged,
                Reasons = clean.Reasons,
                RawTokens = Tokenizer.Tokenize(doc.Text),
                SanitizedTokens = tokens
            };
            indexInput.Add((doc, clean.InjectionFlagged ? [] : tokens));
        }
        Prepared = prepared;
        Index = new Bm25Index(indexInput);
    }

    public IReadOnlyList<RankedDocument> Rank(string query, int limit) => Index.Rank(query, limit);

    public static string RuleDocId(string ruleId) => "rule-" + ruleId;

    /// <summary>The rule wording as one searchable text: the error message, then the validation check.</summary>
    public static string RuleText(RuleDefinition rule) => rule.OfficialMessage + "\n" + rule.OfficialCheck;

    public static GuidanceCorpus Load(string dataDir, RuleCatalog catalog)
    {
        var file = JsonSerializer.Deserialize<SnapshotFile>(
            File.ReadAllText(Path.Combine(dataDir, "guidance", "corpus.json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new SnapshotFile();
        var docs = new List<CorpusDocument>();
        foreach (var d in file.Documents)
        {
            docs.Add(new CorpusDocument
            {
                Id = d.Id,
                Title = d.Page + " – " + d.Section,
                Text = d.Text,
                SourcePath = d.Url,
                Kind = KindGuidance
            });
        }
        foreach (var bound in catalog.Rules)
        {
            var rule = bound.Rule;
            docs.Add(new CorpusDocument
            {
                Id = RuleDocId(rule.RuleId),
                Title = $"{rule.Source.Document} – rule {rule.RuleId} ({rule.Source.Sheet})",
                Text = RuleText(rule),
                SourcePath = rule.Source.Url,
                Kind = KindRule
            });
        }
        return new GuidanceCorpus(docs, file.SnapshotDate);
    }

    public static GuidanceCorpus LoadDefault(RuleCatalog catalog) => Load(DataPaths.FindDataDir(), catalog);
}
