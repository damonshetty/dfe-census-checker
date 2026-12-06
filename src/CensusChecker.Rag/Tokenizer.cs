namespace CensusChecker.Rag;

public static class Tokenizer
{
    private static readonly HashSet<string> Stop = new(StringComparer.Ordinal)
    {
        "a", "an", "the", "of", "in", "on", "at", "to", "for", "and", "or", "but", "with", "by", "from",
        "as", "is", "was", "were", "be", "been", "being", "it", "this", "that", "these", "those", "his",
        "her", "their", "he", "she", "they", "who", "what", "when", "where", "how", "did", "do", "does",
        "after", "before", "about", "into", "over", "under", "vs", "versus", "than", "then", "there",
        "here", "me", "my", "your", "you", "i", "we", "our", "not", "no", "so", "if", "just", "out", "up",
        "its", "which", "while", "during", "against", "between", "through", "also", "only", "most", "more",
        "some", "any", "can", "could", "would", "should", "have", "had", "has", "him", "them", "too", "very"
    };

    private static readonly Dictionary<string, string> Fold = new(StringComparer.Ordinal)
    {
        ["wins"] = "win", ["winning"] = "win", ["won"] = "win",
        ["losses"] = "loss", ["lose"] = "loss", ["lost"] = "loss", ["losing"] = "loss",
        ["beats"] = "beat", ["beaten"] = "beat", ["beating"] = "beat",
        ["fights"] = "fight", ["fought"] = "fight", ["fighting"] = "fight",
        ["finished"] = "finish", ["finishes"] = "finish",
        ["stopped"] = "stop", ["stopping"] = "stop",
        ["january"] = "jan", ["february"] = "feb", ["march"] = "mar", ["april"] = "apr",
        ["june"] = "jun", ["july"] = "jul", ["august"] = "aug", ["september"] = "sep", ["sept"] = "sep",
        ["october"] = "oct", ["november"] = "nov", ["december"] = "dec"
    };

    public static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        var buffer = new System.Text.StringBuilder();
        foreach (var ch in text.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(ch))
                buffer.Append(ch);
            else
                Flush(buffer, tokens);
        }
        Flush(buffer, tokens);
        return tokens;
    }

    private static void Flush(System.Text.StringBuilder buffer, List<string> tokens)
    {
        if (buffer.Length >= 2)
        {
            var token = buffer.ToString();
            if (Fold.TryGetValue(token, out var folded))
                token = folded;
            if (!Stop.Contains(token))
                tokens.Add(token);
        }
        buffer.Clear();
    }
}
