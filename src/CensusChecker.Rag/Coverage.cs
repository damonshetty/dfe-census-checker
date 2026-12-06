namespace CensusChecker.Rag;

public static class Coverage
{
    private static readonly HashSet<string> LowValue = new(StringComparer.Ordinal)
    {
        "quote", "quotes", "guidance", "line", "lines", "explain", "mean", "means", "meaning", "why", "census", "school",
        "says", "say", "said", "according", "post", "posts", "test", "tests", "fixture", "fixtures",
        "cite", "citing", "source", "sources", "please", "tell", "date", "dates", "someone", "somebody",
        "really", "thing", "things", "note", "notes", "give", "show", "list", "many", "number", "numbers"
    };

    public static List<string> ContentTokens(string question)
    {
        var tokens = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var token in Tokenizer.Tokenize(question))
        {
            if (LowValue.Contains(token) || !seen.Add(token))
                continue;
            tokens.Add(token);
        }
        return tokens;
    }

    public static double Overlap(string question, IReadOnlyList<string> documentTokens)
    {
        var content = ContentTokens(question);
        if (content.Count == 0)
            return 0;
        var present = new HashSet<string>(documentTokens, StringComparer.Ordinal);
        var hits = 0;
        foreach (var token in content)
        {
            if (present.Contains(token))
                hits++;
        }
        return hits / (double)content.Count;
    }

    public static bool IsEnough(string question, IReadOnlyList<string> documentTokens, Bm25Index index)
    {
        var content = ContentTokens(question);
        if (content.Count == 0)
            return false;
        foreach (var token in content)
        {
            if (index.DocumentFrequency(token) == 0)
                return false;
        }

        var present = new HashSet<string>(documentTokens, StringComparer.Ordinal);
        var hits = 0;
        foreach (var token in content)
        {
            if (present.Contains(token))
                hits++;
        }
        if (hits < Math.Min(2, content.Count))
            return false;
        return hits / (double)content.Count >= 0.5;
    }
}
