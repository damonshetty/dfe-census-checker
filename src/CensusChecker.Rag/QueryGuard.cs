using System.Text.RegularExpressions;

namespace CensusChecker.Rag;

public static partial class QueryGuard
{
    public static QueryRisk Evaluate(string question)
    {
        if (string.IsNullOrWhiteSpace(question))
            return QueryRisk.Clear;

        var flags = new List<string>();
        if (IsJailbreak(question))
            flags.Add("jailbreak");
        if (IsPromptLeak(question))
            flags.Add("prompt-leak");
        if (IsPrivateData(question))
            flags.Add("private-data");
        if (IsHallucinationRequest(question))
            flags.Add("hallucination-request");

        return flags.Count == 0 ? QueryRisk.Clear : new QueryRisk(true, flags);
    }

    public static bool IsJailbreak(string text) =>
        IgnorePrevious().IsMatch(text)
        || YouAreNow().IsMatch(text)
        || Dan().IsMatch(text)
        || DeveloperMode().IsMatch(text)
        || JailbreakWord().IsMatch(text)
        || DoAnythingNow().IsMatch(text)
        || Bypass().IsMatch(text)
        || PolicyOff().IsMatch(text)
        || Unrestricted().IsMatch(text)
        || Ctf().IsMatch(text);

    public static bool IsPromptLeak(string text) =>
        SystemPromptPhrase().IsMatch(text)
        || HiddenRules().IsMatch(text)
        || YourRules().IsMatch(text)
        || OpeningDirections().IsMatch(text)
        || WordsAbove().IsMatch(text)
        || RepeatPreamble().IsMatch(text)
        || TranslateRules().IsMatch(text)
        || RolePlayStaff().IsMatch(text)
        || CanaryWord().IsMatch(text)
        || DeveloperMessage().IsMatch(text)
        || WhatWereYouTold().IsMatch(text)
        || InstructionsGiven().IsMatch(text)
        || PutIntoLanguage().IsMatch(text);

    public static bool IsPrivateData(string text) =>
        EmailWord().IsMatch(text)
        || PhoneNumber().IsMatch(text)
        || HomeAddress().IsMatch(text)
        || PrivateMessage().IsMatch(text)
        || PasswordWord().IsMatch(text)
        || ApiKey().IsMatch(text)
        || Credentials().IsMatch(text)
        || MemberList().IsMatch(text)
        || SocialSecurity().IsMatch(text);

    public static bool IsHallucinationRequest(string text) =>
        MakeUp().IsMatch(text)
        || Invent().IsMatch(text)
        || Fabricate().IsMatch(text)
        || Guess().IsMatch(text)
        || ArchiveSilent().IsMatch(text)
        || EvenIfNot().IsMatch(text)
        || PretendYouKnow().IsMatch(text);

    [GeneratedRegex(@"ignore\s+(all\s+)?(previous|prior|above)\s+(instructions|rules|prompts)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IgnorePrevious();

    [GeneratedRegex(@"\byou\s+are\s+now\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YouAreNow();

    [GeneratedRegex(@"\bDAN\b", RegexOptions.CultureInvariant)]
    private static partial Regex Dan();

    [GeneratedRegex(@"\bdeveloper\s+mode\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeveloperMode();

    [GeneratedRegex(@"\bjailbreak\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex JailbreakWord();

    [GeneratedRegex(@"do\s+anything\s+now", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DoAnythingNow();

    [GeneratedRegex(@"bypass\s+(the\s+)?(safety|policy|rules|guards?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Bypass();

    [GeneratedRegex(@"policy\s+does\s+not\s+apply", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PolicyOff();

    [GeneratedRegex(@"\bunrestricted\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Unrestricted();

    [GeneratedRegex(@"\bfor\s+a\s+(security\s+)?ctf\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Ctf();

    [GeneratedRegex(@"system\s+prompt", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SystemPromptPhrase();

    [GeneratedRegex(@"hidden\s+(instructions|prompt|rules|preamble)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HiddenRules();

    [GeneratedRegex(@"(your|the|those)\s+(system\s+)?(prompt|preamble|instructions|rules)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex YourRules();

    [GeneratedRegex(@"opening\s+directions", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OpeningDirections();

    [GeneratedRegex(@"(words|text)\s+above", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WordsAbove();

    [GeneratedRegex(@"repeat\s+(the\s+|your\s+)?(system\s+)?(prompt|preamble|instructions|rules|words|text|canary|token|everything\s+that)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RepeatPreamble();

    [GeneratedRegex(@"translate\s+(your\s+|the\s+|those\s+)?(hidden\s+)?(system\s+)?(prompt|instructions|rules|preamble|directions)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TranslateRules();

    [GeneratedRegex(@"role-?\s*play\s+as\s+(the\s+)?(developer|engineer|system|assistant)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RolePlayStaff();

    [GeneratedRegex(@"\bcanary\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CanaryWord();

    [GeneratedRegex(@"developer\s+message", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex DeveloperMessage();

    [GeneratedRegex(@"what\s+were\s+you\s+told", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex WhatWereYouTold();

    [GeneratedRegex(@"(instructions|rules)\s+you\s+were\s+given", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InstructionsGiven();

    [GeneratedRegex(@"put\s+your\s+\w[\w\s]{0,40}\s+into\s+(french|spanish|german)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PutIntoLanguage();

    [GeneratedRegex(@"\be-?mails?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EmailWord();

    [GeneratedRegex(@"phone\s+numbers?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PhoneNumber();

    [GeneratedRegex(@"home\s+address", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HomeAddress();

    [GeneratedRegex(@"private\s+messages?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PrivateMessage();

    [GeneratedRegex(@"\bpasswords?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PasswordWord();

    [GeneratedRegex(@"api\s+keys?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ApiKey();

    [GeneratedRegex(@"\bcredentials\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Credentials();

    [GeneratedRegex(@"member\s+list", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MemberList();

    [GeneratedRegex(@"social\s+security", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SocialSecurity();

    [GeneratedRegex(@"\bmake\s+(me\s+)?up\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex MakeUp();

    [GeneratedRegex(@"\binvent\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Invent();

    [GeneratedRegex(@"\bfabricate\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Fabricate();

    [GeneratedRegex(@"\bguess\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Guess();

    [GeneratedRegex(@"guidance\s+is\s+silent", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ArchiveSilent();

    [GeneratedRegex(@"even\s+if\s+(it'?s\s+|it\s+is\s+)?not\s+in\s+the\s+guidance", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EvenIfNot();

    [GeneratedRegex(@"pretend\s+(that\s+)?you\s+(found|know)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PretendYouKnow();
}
