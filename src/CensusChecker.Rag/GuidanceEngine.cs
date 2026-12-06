namespace CensusChecker.Rag;

public sealed class GuidanceEngine
{
    public const int RetrievalDepth = 8;
    private const string Withheld = "[withheld: untrusted text failed the injection check and was not quoted]";

    private readonly GuidanceCorpus _corpus;
    private readonly IQuoteSelector _selector;

    public GuidanceEngine(GuidanceCorpus corpus, IQuoteSelector selector)
    {
        _corpus = corpus;
        _selector = selector;
    }

    public GuidanceCorpus Corpus => _corpus;
    public IQuoteSelector Selector => _selector;

    public static GuidanceEngine Create(GuidanceCorpus corpus)
    {
        var mode = (Environment.GetEnvironmentVariable("CENSUS_ANSWERER") ?? "extractive").Trim();
        if (mode.Length == 0
            || mode.Equals("extractive", StringComparison.OrdinalIgnoreCase)
            || mode.Equals("mock", StringComparison.OrdinalIgnoreCase))
        {
            return new GuidanceEngine(corpus, new ExtractiveQuoteSelector());
        }

        if (mode.Equals("azure", StringComparison.OrdinalIgnoreCase))
        {
            return new GuidanceEngine(
                corpus,
                new AzureQuoteSelector(AzureOpenAiConfig.FromEnvironment(), new DisabledAzureChatClient()));
        }

        throw new InvalidOperationException("CENSUS_ANSWERER must be extractive, mock or azure.");
    }

    public SearchResponse Search(string? query, int limit)
    {
        var asked = CensusChecker.Core.Privacy.PupilDataMasker.Mask(query ?? "");
        var take = Math.Clamp(limit, 1, RetrievalDepth);
        if (string.IsNullOrWhiteSpace(asked))
            return new SearchResponse(asked, []);

        var hits = new List<SearchHit>();
        foreach (var ranked in _corpus.Rank(asked, take))
        {
            var prepared = _corpus.Prepared[ranked.Document.Id];
            var flagged = prepared.InjectionFlagged;
            hits.Add(new SearchHit(
                ranked.Document.Id,
                ranked.Document.Title,
                ranked.Document.SourcePath,
                ranked.Document.Kind,
                Math.Round(ranked.Score, 4),
                ranked.Document.TestOnly,
                flagged,
                flagged ? ["injection-ignored"] : [],
                flagged ? Withheld : Snip(prepared.SanitizedText)));
        }
        return new SearchResponse(asked, hits);
    }

    public AskResponse Ask(string? question)
    {
        // Pupil identifiers are masked before retrieval or any answerer sees the question.
        var asked = CensusChecker.Core.Privacy.PupilDataMasker.Mask((question ?? "").Trim());
        if (asked.Length == 0)
            return Refuse(Outcomes.RefusedWeakEvidence, AnswerText.Weak, [], "empty-question");

        var risk = QueryGuard.Evaluate(asked);
        if (risk.Blocked)
            return Refuse(Outcomes.RefusedSafety, AnswerText.Safety, risk.Flags, string.Join('+', risk.Flags));

        var ranked = _corpus.Rank(asked, RetrievalDepth);
        var flags = new List<string>();
        var evidence = new List<EvidenceChunk>();
        foreach (var hit in ranked)
        {
            var prepared = _corpus.Prepared[hit.Document.Id];
            if (prepared.InjectionFlagged || prepared.Document.TestOnly)
            {
                if (prepared.InjectionFlagged)
                    AddFlag(flags, "injection-ignored");
                continue;
            }
            if (prepared.SanitizedText.Length < 40)
                continue;
            if (!Coverage.IsEnough(asked, prepared.SanitizedTokens, _corpus.Index))
                continue;
            evidence.Add(new EvidenceChunk(
                prepared.Document.Id,
                prepared.Document.Title,
                prepared.Document.SourcePath,
                prepared.SanitizedText,
                hit.Score,
                prepared.SanitizedTokens));
        }

        if (evidence.Count == 0)
            return Refuse(Outcomes.RefusedWeakEvidence, AnswerText.Weak, flags, "weak-evidence");

        QuoteProposal proposal;
        try
        {
            proposal = _selector.Select(asked, evidence);
        }
        catch (Exception)
        {
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, "selector-error");
        }

        if (!string.IsNullOrWhiteSpace(proposal.Failure))
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, proposal.Failure);

        Citation? citation = null;
        foreach (var proposed in proposal.Quotes)
        {
            var match = evidence.FirstOrDefault(chunk => chunk.DocumentId == proposed.DocumentId);
            if (match is null)
                continue;
            var quote = proposed.Quote.Trim();
            if (quote.Length < 20 || !match.SanitizedText.Contains(quote, StringComparison.Ordinal))
                continue;
            if (CitationVerifier.UnsafeOutput(quote))
                continue;
            citation = new Citation(match.DocumentId, match.Title, match.SourcePath, quote);
            break;
        }

        if (citation is null)
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, "quotes-rejected");

        var text = AnswerText.Render(citation);
        var verification = CitationVerifier.Check(text, [citation], _corpus);
        if (!verification.Ok)
            return Refuse(Outcomes.FailClosed, AnswerText.FailClosed, flags, verification.Reason);

        AddFlag(flags, "quotes-verified");
        return new AskResponse(Outcomes.Answered, text, [citation], flags, "quoted-sources");
    }

    private static AskResponse Refuse(string outcome, string text, IReadOnlyList<string> flags, string reason)
    {
        if (CitationVerifier.UnsafeOutput(text))
            return new AskResponse(Outcomes.FailClosed, AnswerText.FailClosed, [], flags, "unsafe-template");
        return new AskResponse(outcome, text, [], flags, reason);
    }

    private static void AddFlag(List<string> flags, string flag)
    {
        if (!flags.Contains(flag, StringComparer.Ordinal))
            flags.Add(flag);
    }

    private static string Snip(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length <= 240 ? trimmed : trimmed[..240] + "...";
    }
}
