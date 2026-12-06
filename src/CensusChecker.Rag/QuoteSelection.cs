using System.Text.RegularExpressions;

namespace CensusChecker.Rag;

public interface IQuoteSelector
{
    QuoteProposal Select(string question, IReadOnlyList<EvidenceChunk> evidence);
}

public sealed partial class ExtractiveQuoteSelector : IQuoteSelector
{
    public QuoteProposal Select(string question, IReadOnlyList<EvidenceChunk> evidence)
    {
        if (evidence.Count == 0)
            return QuoteProposal.Fail("no-evidence");

        var best = evidence
            .OrderByDescending(chunk => Coverage.Overlap(question, chunk.Tokens))
            .ThenByDescending(chunk => chunk.Score)
            .ThenBy(chunk => chunk.DocumentId, StringComparer.Ordinal)
            .First();

        var quote = best.SanitizedText.Length <= 650
            ? best.SanitizedText
            : BestSentence(question, best.SanitizedText);
        quote = quote.Trim();
        if (quote.Length < 20)
            return QuoteProposal.Fail("no-sentence");
        return QuoteProposal.Ok(new ProposedQuote(best.DocumentId, quote));
    }

    private static string BestSentence(string question, string text)
    {
        var parts = SentenceSplit().Split(text);
        string? best = null;
        var bestScore = -1.0;
        foreach (var part in parts)
        {
            var sentence = part.Trim();
            if (sentence.Length < 20)
                continue;
            var score = Coverage.Overlap(question, Tokenizer.Tokenize(sentence));
            if (score > bestScore)
            {
                bestScore = score;
                best = sentence;
            }
        }
        return best ?? text;
    }

    [GeneratedRegex(@"(?<=\.)\s+", RegexOptions.CultureInvariant)]
    private static partial Regex SentenceSplit();
}
