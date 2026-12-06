using System.ComponentModel;
using System.Text.Json;
using CensusChecker.Core.Validation;
using CensusChecker.Rag;
using ModelContextProtocol.Server;

namespace CensusChecker.Mcp;

/// <summary>The same validator and guidance engine as the web API, exposed as MCP tools. Results never contain cell values.</summary>
[McpServerToolType]
public sealed class CensusTools(ICensusValidator validator, ExplainService explain, GuidanceEngine guidance)
{
    public const int MaxCsvChars = 1_048_576;

    [McpServerTool(Name = "validate_file")]
    [Description("Validate a synthetic school census CSV against 15 official DfE 2026 to 2027 rules (v1.3). Returns JSON with status, errors (block submission) and queries (need an explanation note). Never echoes cell values. Use synthetic data only.")]
    public string ValidateFile(
        [Description("The full CSV text, header row first: Term,ReferenceDate,SchoolName,Phase,UPN,FormerUPN,Surname,Forename,Sex,DOB,EntryDate")] string csv)
    {
        if (string.IsNullOrEmpty(csv) || csv.Length > MaxCsvChars)
            return JsonSerializer.Serialize(new { error = "Provide CSV text up to 1 MB." }, RagJson.Options);
        return JsonSerializer.Serialize(validator.Validate(csv), RagJson.Options);
    }

    [McpServerTool(Name = "explain_error")]
    [Description("Explain one error or query by quoting the official rule wording and GOV.UK school census guidance, with links. Refuses if the rule is unknown. Pupil identifiers in context are masked.")]
    public string ExplainError(
        [Description("Official rule id, for example 1510 or 1620Q.")] string ruleId,
        [Description("Optional CSV column name, for example UPN.")] string? field = null,
        [Description("Optional extra context. UPNs, dates and names are masked before use.")] string? context = null)
    {
        try { return JsonSerializer.Serialize(explain.Explain(new ExplainRequest(ruleId, field, context)), RagJson.Options); }
        catch (Exception) { return JsonSerializer.Serialize(new { outcome = Outcomes.FailClosed, reason = "tool-error" }, RagJson.Options); }
    }

    [McpServerTool(Name = "search_guidance")]
    [Description("Search dated snapshots of GOV.UK school census guidance and the official rule wording. Returns JSON hits with source links.")]
    public string SearchGuidance(
        [Description("Words to look up.")] string query,
        [Description("Maximum hits, 1 to 8.")] int limit = 5)
    {
        try { return JsonSerializer.Serialize(guidance.Search(query, limit), RagJson.Options); }
        catch (Exception) { return JsonSerializer.Serialize(new SearchResponse(query ?? "", []), RagJson.Options); }
    }

    [McpServerTool(Name = "ask_guidance")]
    [Description("Answer a question only by quoting the school census guidance. Refuses when the guidance does not cover it or the request is unsafe.")]
    public string AskGuidance([Description("The question.")] string question)
    {
        try { return JsonSerializer.Serialize(guidance.Ask(question), RagJson.Options); }
        catch (Exception) { return JsonSerializer.Serialize(new AskResponse(Outcomes.FailClosed, AnswerText.FailClosed, [], [], "tool-error"), RagJson.Options); }
    }
}
