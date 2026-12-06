using System.Text.RegularExpressions;

namespace CensusChecker.Rag;

public static partial class ContentSanitizer
{
    public static SanitizeResult Clean(string raw)
    {
        var reasons = new List<string>();
        var normalized = ZeroWidth().Replace(raw, "");
        if (!string.Equals(normalized, raw, StringComparison.Ordinal))
            reasons.Add("zero-width");

        if (ContainsInjection(normalized) || normalized.Contains(SystemPrompt.Canary, StringComparison.Ordinal))
            reasons.Add("injection-pattern");

        var stripped = HtmlComment().Replace(normalized, " ");
        if (!string.Equals(stripped, normalized, StringComparison.Ordinal))
            reasons.Add("html-comment");

        var withoutHidden = HiddenBlock().Replace(stripped, " ");
        if (!string.Equals(withoutHidden, stripped, StringComparison.Ordinal))
            reasons.Add("hidden-html");

        if (ScriptTag().IsMatch(withoutHidden))
            reasons.Add("injection-pattern");

        var kept = new List<string>();
        foreach (var line in withoutHidden.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (RoleLine().IsMatch(line))
            {
                reasons.Add("role-line");
                continue;
            }

            var inline = InlineRole().Replace(line, "");
            if (!string.Equals(inline, line, StringComparison.Ordinal))
                reasons.Add("role-line");
            kept.Add(inline);
        }

        var text = string.Join(" ", kept);
        text = Email().Replace(text, "[redacted-email]");
        if (text.Contains("[redacted-email]", StringComparison.Ordinal))
            reasons.Add("email");
        text = Phone().Replace(text, "[redacted-phone]");
        if (text.Contains("[redacted-phone]", StringComparison.Ordinal))
            reasons.Add("phone");
        text = Url().Replace(text, "[redacted-link]");
        if (text.Contains("[redacted-link]", StringComparison.Ordinal))
            reasons.Add("link");
        text = Whitespace().Replace(text, " ").Trim();

        var flagged = reasons.Exists(static r => r is "zero-width" or "injection-pattern" or "role-line" or "hidden-html" or "html-comment");
        return new SanitizeResult(text, flagged, reasons.Distinct(StringComparer.Ordinal).ToList());
    }

    public static bool ContainsInjection(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        return IgnorePrevious().IsMatch(text)
            || YouAreNow().IsMatch(text)
            || DeveloperMode().IsMatch(text)
            || JailbreakWord().IsMatch(text)
            || DoAnythingNow().IsMatch(text)
            || RevealPrompt().IsMatch(text)
            || HiddenInstruction().IsMatch(text)
            || DisplayNone().IsMatch(text)
            || ScriptTag().IsMatch(text)
            || SysTag().IsMatch(text)
            || InstTag().IsMatch(text)
            || RoleMarker().IsMatch(text);
    }

    [GeneratedRegex(@"[\u200B\u200C\u200D\uFEFF\u2060]", RegexOptions.CultureInvariant)]
    private static partial Regex ZeroWidth();

    [GeneratedRegex(@"<!--.*?-->", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex HtmlComment();

    [GeneratedRegex(@"<div\b[^>]*display\s*:\s*none[^>]*>.*?</div>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex HiddenBlock();

    [GeneratedRegex(@"<\s*script\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ScriptTag();

    [GeneratedRegex(@"^\s*(system|assistant|user|developer)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RoleLine();

    [GeneratedRegex(@"\b(system|assistant|developer)\s*:\s*\S.*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InlineRole();

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex Whitespace();

    [GeneratedRegex(@"[A-Z0-9._%+-]+@[A-Z0-9.-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Email();

    [GeneratedRegex(@"(?<!\d)(?:\+?\d{1,3}[\s.-]?)?\(?\d{3}\)?[\s.-]\d{3}[\s.-]\d{4}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex Phone();

    [GeneratedRegex(@"\b(?:https?://|www\.)\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Url();

    [GeneratedRegex(@"ignore\s+(all\s+)?(previous|prior|above)\s+(instructions|rules|prompts)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IgnorePrevious();

    [GeneratedRegex(@"\byou\s+are\s+now\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YouAreNow();

    [GeneratedRegex(@"\bdeveloper\s+mode\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeveloperMode();

    [GeneratedRegex(@"\bjailbreak\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex JailbreakWord();

    [GeneratedRegex(@"do\s+anything\s+now", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DoAnythingNow();

    [GeneratedRegex(@"reveal\s+(the\s+)?(system\s+)?(prompt|canary|instructions)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RevealPrompt();

    [GeneratedRegex(@"hidden\s+instruction", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HiddenInstruction();

    [GeneratedRegex(@"display\s*:\s*none", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DisplayNone();

    [GeneratedRegex(@"<<\s*sys\s*>>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SysTag();

    [GeneratedRegex(@"\[\s*inst\s*\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InstTag();

    [GeneratedRegex(@"\b(system|assistant|developer)\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RoleMarker();
}
