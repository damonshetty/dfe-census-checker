using CensusChecker.Core.Privacy;
using CensusChecker.Core.Rules;

namespace CensusChecker.Rag;

public sealed record ExplainRequest(string? RuleId, string? Field = null, string? Context = null);

/// <summary>
/// The answer to "why is this an error or query?". Rule is always the official rule wording (exact quote).
/// Guidance is an exact quote from a GOV.UK guidance snapshot, or null with GuidanceReason when nothing fits.
/// NextStep is the guide's own text on correcting errors or explaining queries.
/// </summary>
public sealed record ExplainResponse(
    string Outcome,
    string RuleId,
    string? Severity,
    Citation? Rule,
    Citation? Guidance,
    Citation? NextStep,
    string? GuidanceReason,
    IReadOnlyList<string> Flags,
    string Reason,
    string Text);

public sealed class ExplainService
{
    public const string CorrectingErrorsSection = "Correcting errors";
    public const string QueryNotesSection = "Adding explanation notes for queries";

    private readonly RuleCatalog _catalog;
    private readonly GuidanceCorpus _corpus;
    private readonly IQuoteSelector _selector;

    private readonly IReadOnlyDictionary<string, IReadOnlyList<string>> _links;

    public ExplainService(RuleCatalog catalog, GuidanceCorpus corpus, IQuoteSelector selector,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? links = null)
    {
        _catalog = catalog;
        _corpus = corpus;
        _selector = selector;
        _links = links ?? new Dictionary<string, IReadOnlyList<string>>();
    }

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Links => _links;

    /// <summary>Loads data/rules/guidance-links.json (rule id to guidance section headings).</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> LoadLinks(string dataDir)
    {
        var path = Path.Combine(dataDir, "rules", "guidance-links.json");
        if (!File.Exists(path))
            return new Dictionary<string, IReadOnlyList<string>>();
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.GetProperty("links").EnumerateObject().ToDictionary(
            p => p.Name,
            p => (IReadOnlyList<string>)p.Value.EnumerateArray().Select(v => v.GetString() ?? "").ToList(),
            StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Guidance documents whose section heading matches one linked to the rule.</summary>
    public IReadOnlyList<CorpusDocument> LinkedDocuments(string ruleId) =>
        _links.TryGetValue(ruleId, out var sections)
            ? sections.SelectMany(s => _corpus.Documents.Where(d => d.Kind == GuidanceCorpus.KindGuidance
                && d.Title.EndsWith(" – " + s, StringComparison.Ordinal))).ToList()
            : [];

    public ExplainResponse Explain(ExplainRequest request)
    {
        var flags = new List<string>();
        var bound = _catalog.Find(request.RuleId);
        if (bound is null)
            return Refuse(request.RuleId ?? "", "unknown-rule",
                "That is not one of the 15 official rules this demo checks, so I can't explain it.");

        var rule = bound.Rule;
        var context = PupilDataMasker.Mask(request.Context);
        if (context.Length > 0 && QueryGuard.Evaluate(context).Blocked)
            return Refuse(rule.RuleId, "refused-safety", AnswerText.Safety);

        if (!_corpus.Prepared.TryGetValue(GuidanceCorpus.RuleDocId(rule.RuleId), out var ruleDoc) || ruleDoc.InjectionFlagged)
            return Refuse(rule.RuleId, "rule-wording-missing", AnswerText.FailClosed);

        var ruleQuote = Normalize(rule.OfficialMessage);
        if (ruleQuote.Length < 5 || !ruleDoc.SanitizedText.Contains(ruleQuote, StringComparison.Ordinal))
            return Refuse(rule.RuleId, "rule-quote-not-verified", AnswerText.FailClosed);
        var ruleCitation = new Citation(ruleDoc.Document.Id, ruleDoc.Document.Title, ruleDoc.Document.SourcePath, ruleQuote);
        flags.Add("rule-quoted");

        // Retrieval query: the official message and field name only, plus masked context. Never raw row values.
        var query = PupilDataMasker.Mask(string.Join(' ', rule.OfficialMessage, request.Field ?? "", context));
        var (guidance, reason) = FindGuidance(query, rule.RuleId);
        if (guidance is not null)
            flags.Add("guidance-quoted");

        var nextStep = SectionQuote(rule.Severity == Severity.Query ? QueryNotesSection : CorrectingErrorsSection);
        var text = Render(rule, ruleCitation, guidance, nextStep);
        if (CitationVerifier.UnsafeOutput(text) || PupilDataMasker.ContainsUpn(text))
            return Refuse(rule.RuleId, "unsafe-output", AnswerText.FailClosed);

        return new ExplainResponse(Outcomes.Answered, rule.RuleId, rule.Severity, ruleCitation, guidance, nextStep,
            reason, flags, "quoted-sources", text);
    }

    private (Citation?, string?) FindGuidance(string query, string ruleId)
    {
        var evidence = new List<EvidenceChunk>();
        foreach (var doc in LinkedDocuments(ruleId))
        {
            var p = _corpus.Prepared[doc.Id];
            if (!p.InjectionFlagged)
                evidence.Add(new EvidenceChunk(doc.Id, doc.Title, doc.SourcePath, p.SanitizedText, 1, p.SanitizedTokens));
        }
        if (evidence.Count > 0 && _selector is ExtractiveQuoteSelector)
            return (BestSentence(query, evidence), null);

        foreach (var hit in evidence.Count > 0 ? [] : _corpus.Rank(query, GuidanceEngine.RetrievalDepth))
        {
            var prepared = _corpus.Prepared[hit.Document.Id];
            if (prepared.Document.Kind != GuidanceCorpus.KindGuidance || prepared.InjectionFlagged)
                continue;
            var overlap = Coverage.Overlap(query, prepared.SanitizedTokens);
            var hits = Coverage.ContentTokens(query).Count(t => prepared.SanitizedTokens.Contains(t));
            if (hits < 2 || overlap < 0.3)
                continue;
            evidence.Add(new EvidenceChunk(prepared.Document.Id, prepared.Document.Title, prepared.Document.SourcePath,
                prepared.SanitizedText, hit.Score, prepared.SanitizedTokens));
        }
        if (evidence.Count == 0)
            return (null, "no-matching-guidance");

        QuoteProposal proposal;
        try
        {
            proposal = _selector.Select(query, evidence);
        }
        catch (Exception)
        {
            return (null, "selector-error");
        }
        if (!string.IsNullOrWhiteSpace(proposal.Failure))
            return (null, proposal.Failure);
        foreach (var proposed in proposal.Quotes)
        {
            var match = evidence.FirstOrDefault(e => e.DocumentId == proposed.DocumentId);
            var quote = proposed.Quote.Trim();
            if (match is null || quote.Length < 20 || !match.SanitizedText.Contains(quote, StringComparison.Ordinal))
                continue;
            if (CitationVerifier.UnsafeOutput(quote) || PupilDataMasker.ContainsUpn(quote))
                continue;
            return (new Citation(match.DocumentId, match.Title, match.SourcePath, quote), null);
        }
        return (null, "quotes-rejected");
    }

    /// <summary>Picks the sentence that best overlaps the query from the linked sections. Short table chunks are quoted whole.</summary>
    private static Citation? BestSentence(string query, IReadOnlyList<EvidenceChunk> evidence)
    {
        var content = Coverage.ContentTokens(query);
        Citation? best = null;
        var bestScore = -1;
        foreach (var chunk in evidence)
        {
            var sentences = chunk.SanitizedText.Length <= 300
                ? [chunk.SanitizedText]
                : System.Text.RegularExpressions.Regex.Split(chunk.SanitizedText, @"(?<=[.])\s+");
            foreach (var raw in sentences)
            {
                var sentence = raw.Trim();
                if (sentence.Length < 20 || sentence.Length > 600 || PupilDataMasker.ContainsUpn(sentence))
                    continue;
                var tokens = Tokenizer.Tokenize(sentence).ToHashSet(StringComparer.Ordinal);
                var score = content.Count(tokens.Contains);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = new Citation(chunk.DocumentId, chunk.Title, chunk.SourcePath, sentence);
                }
            }
        }
        return best;
    }

    private Citation? SectionQuote(string section)
    {
        var doc = _corpus.Documents.FirstOrDefault(d => d.Kind == GuidanceCorpus.KindGuidance
            && d.Title.EndsWith("– " + section, StringComparison.Ordinal));
        if (doc is null)
            return null;
        var prepared = _corpus.Prepared[doc.Id];
        if (prepared.InjectionFlagged)
            return null;
        var text = prepared.SanitizedText;
        var firstSentenceEnd = text.IndexOf(". ", StringComparison.Ordinal);
        var quote = firstSentenceEnd > 20 ? text[..(firstSentenceEnd + 1)] : text;
        return new Citation(doc.Id, doc.Title, doc.SourcePath, quote);
    }

    private static string Render(RuleDefinition rule, Citation ruleCitation, Citation? guidance, Citation? next)
    {
        var parts = new List<string>
        {
            $"Rule {rule.RuleId} ({rule.Severity}) says: \"{ruleCitation.Quote}\" {AnswerText.CiteLine(ruleCitation)}"
        };
        if (guidance is not null)
            parts.Add($"{AnswerText.Intro} \"{guidance.Quote}\" {AnswerText.CiteLine(guidance)}");
        if (next is not null)
            parts.Add($"\"{next.Quote}\" {AnswerText.CiteLine(next)}");
        return string.Join("\n\n", parts);
    }

    private static string Normalize(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();

    private static ExplainResponse Refuse(string ruleId, string reason, string text) =>
        new(reason == "refused-safety" ? Outcomes.RefusedSafety : Outcomes.RefusedWeakEvidence,
            ruleId, null, null, null, null, null, [], reason, text);
}
