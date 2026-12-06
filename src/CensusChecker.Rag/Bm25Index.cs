namespace CensusChecker.Rag;

public sealed class Bm25Index
{
    public const double K1 = 1.2;
    public const double B = 0.75;

    private readonly List<Entry> _docs;
    private readonly Dictionary<string, int> _documentFrequency;
    private readonly double _averageLength;

    private sealed class Entry
    {
        public required CorpusDocument Document { get; init; }
        public required List<string> Tokens { get; init; }
        public required Dictionary<string, int> TermFrequency { get; init; }
    }

    public Bm25Index(IReadOnlyList<(CorpusDocument Document, IReadOnlyList<string> Tokens)> documents)
    {
        _docs = [];
        _documentFrequency = new Dictionary<string, int>(StringComparer.Ordinal);
        var lengthSum = 0;
        foreach (var (document, tokens) in documents)
        {
            var list = tokens.ToList();
            var tf = new Dictionary<string, int>(StringComparer.Ordinal);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var token in list)
            {
                tf[token] = tf.TryGetValue(token, out var count) ? count + 1 : 1;
                if (seen.Add(token))
                    _documentFrequency[token] = _documentFrequency.TryGetValue(token, out var docs) ? docs + 1 : 1;
            }
            lengthSum += list.Count;
            _docs.Add(new Entry { Document = document, Tokens = list, TermFrequency = tf });
        }
        _averageLength = _docs.Count == 0 ? 0 : lengthSum / (double)_docs.Count;
    }

    public int DocumentFrequency(string token) =>
        _documentFrequency.TryGetValue(token, out var count) ? count : 0;

    public IReadOnlyList<RankedDocument> Rank(string query, int limit)
    {
        if (limit <= 0 || _docs.Count == 0 || _averageLength <= 0)
            return [];

        var terms = Tokenizer.Tokenize(query).Distinct(StringComparer.Ordinal).ToList();
        if (terms.Count == 0)
            return [];

        var ranked = new List<RankedDocument>();
        foreach (var doc in _docs)
        {
            double score = 0;
            foreach (var term in terms)
            {
                if (!doc.TermFrequency.TryGetValue(term, out var tf) || tf == 0)
                    continue;
                var df = DocumentFrequency(term);
                var idf = Math.Log(1 + (_docs.Count - df + 0.5) / (df + 0.5));
                var denominator = tf + K1 * (1 - B + B * doc.Tokens.Count / _averageLength);
                score += idf * (tf * (K1 + 1)) / denominator;
            }
            if (score > 0)
                ranked.Add(new RankedDocument(doc.Document, score));
        }

        ranked.Sort(static (a, b) =>
        {
            var byScore = b.Score.CompareTo(a.Score);
            return byScore != 0 ? byScore : string.CompareOrdinal(a.Document.Id, b.Document.Id);
        });
        if (ranked.Count > limit)
            ranked.RemoveRange(limit, ranked.Count - limit);
        return ranked;
    }
}
