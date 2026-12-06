using System.Text.Json;
using System.Text.Json.Serialization;

namespace CensusChecker.Core.Rules;

public static class Severity
{
    public const string Error = "error";
    public const string Query = "query";
}

public sealed class RuleSource
{
    public string Document { get; init; } = "";
    public string Url { get; init; } = "";
    public string Sheet { get; init; } = "";
}

/// <summary>One official rule, exactly as published in the DfE validation rules spreadsheet.</summary>
public sealed class RuleDefinition
{
    public string RuleId { get; init; } = "";
    public string Level { get; init; } = "";
    public string Severity { get; init; } = "";
    public string OfficialCheck { get; init; } = "";
    public string OfficialMessage { get; init; } = "";
    public RuleSource Source { get; init; } = new();
    public string GuidanceUrl { get; init; } = "";
    public string CheckedOn { get; init; } = "";
}

public sealed class RuleFile
{
    public string RulesVersion { get; init; } = "";
    public string SourceVersion { get; init; } = "";
    public string CheckedOn { get; init; } = "";
    public List<RuleDefinition> Rules { get; init; } = [];
}

public sealed class ParamsSource
{
    public string Note { get; init; } = "";
    public string Url { get; init; } = "";
}

/// <summary>How a rule is evaluated: a generic check type plus parameters copied from the official text.</summary>
public sealed class CheckBinding
{
    public string RuleId { get; init; } = "";
    public string Check { get; init; } = "";
    public string Scope { get; init; } = "";
    public string Field { get; init; } = "";
    public JsonElement Params { get; init; }
    public ParamsSource? ParamsSource { get; init; }

    public string? String(string name) =>
        Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    public IReadOnlyList<string> Strings(string name) =>
        Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
            : [];

    public IReadOnlyDictionary<string, string> Map(string name) =>
        Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Object
            ? v.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "", StringComparer.Ordinal)
            : new Dictionary<string, string>();

    public int Int(string name, int fallback) =>
        Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty(name, out var v) && v.TryGetInt32(out var i) ? i : fallback;

    public double Double(string name, double fallback) =>
        Params.ValueKind == JsonValueKind.Object && Params.TryGetProperty(name, out var v) && v.TryGetDouble(out var d) ? d : fallback;
}

public sealed class CheckFile
{
    public string RulesVersion { get; init; } = "";
    public string SourceVersion { get; init; } = "";
    public List<CheckBinding> Bindings { get; init; } = [];
}

public static class RulesJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
