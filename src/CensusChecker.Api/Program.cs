using System.Text;
using System.Threading.RateLimiting;
using CensusChecker.Core.Rules;
using CensusChecker.Core.Synthetic;
using CensusChecker.Core.Validation;
using CensusChecker.Rag;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var maxUpload = builder.Configuration.GetValue("Limits:MaxUploadBytes", 1_048_576);
var perMinute = builder.Configuration.GetValue("Limits:RequestsPerMinute", 60);
var validationsPerMinute = builder.Configuration.GetValue("Limits:ValidationsPerMinute", 20);
var origins = (builder.Configuration["Cors:AllowedOrigins"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = maxUpload + 64 * 1024);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = maxUpload);
builder.Services.AddProblemDetails();

// Rules, guidance and engines are loaded once. All request processing is in memory.
var catalog = RuleCatalog.LoadDefault();
var corpus = GuidanceCorpus.LoadDefault(catalog);
var engine = GuidanceEngine.Create(corpus);
builder.Services.AddSingleton(catalog);
builder.Services.AddSingleton<ICensusValidator>(new CensusValidator(catalog));
builder.Services.AddSingleton(corpus);
builder.Services.AddSingleton(engine);
builder.Services.AddSingleton(new ExplainService(catalog, corpus, engine.Selector, ExplainService.LoadLinks(CensusChecker.Core.DataPaths.FindDataDir())));

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).WithMethods("GET", "POST").WithHeaders("Content-Type")));

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ClientKey(ctx), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
        }));
    o.AddPolicy("validate", ctx => RateLimitPartition.GetFixedWindowLimiter(ClientKey(ctx), _ => new FixedWindowRateLimiterOptions
    {
        PermitLimit = validationsPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0
    }));
});

var app = builder.Build();
var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("CensusChecker.Api");

app.UseExceptionHandler();
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    h["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    h["Cache-Control"] = "no-store";
    await next();
});
app.UseCors();
app.UseRateLimiter();

app.MapGet("/health", () => Results.Ok(new { status = "ok", rulesVersion = catalog.RulesVersion, sourceVersion = catalog.SourceVersion }));

app.MapGet("/api/rules", () => Results.Ok(new
{
    catalog.RulesVersion,
    catalog.SourceVersion,
    catalog.CheckedOn,
    guidanceSnapshot = corpus.SnapshotDate,
    rules = catalog.Rules.Select(r => new
    {
        r.Rule.RuleId,
        r.Rule.Level,
        r.Rule.Severity,
        r.Rule.OfficialMessage,
        r.Rule.OfficialCheck,
        sourceDocument = r.Rule.Source.Document,
        sourceUrl = r.Rule.Source.Url,
        sheet = r.Rule.Source.Sheet,
        r.Rule.GuidanceUrl,
        field = r.Binding.Field
    })
}));

app.MapPost("/api/validate", async (HttpRequest request, ICensusValidator validator) =>
{
    if (!request.HasFormContentType)
        return Problem(400, "Upload the file as multipart form data in a field called file.");
    if (request.ContentLength > maxUpload + 64 * 1024)
        return Problem(413, $"The selected file must be smaller than {maxUpload / 1024 / 1024} MB.");
    IFormCollection form;
    try { form = await request.ReadFormAsync(); }
    catch (InvalidDataException ex) when (ex.Message.Contains("limit", StringComparison.OrdinalIgnoreCase))
    { return Problem(413, $"The selected file must be smaller than {maxUpload / 1024 / 1024} MB."); }
    catch (Exception ex) when (ex is InvalidDataException or IOException or BadHttpRequestException)
    { return Problem(400, "Select a CSV file."); }
    var file = form.Files.GetFile("file");
    if (file is null || file.Length == 0)
        return Problem(400, "Select a CSV file.");
    if (file.Length > maxUpload)
        return Problem(413, $"The selected file must be smaller than {maxUpload / 1024 / 1024} MB.");
    if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        return Problem(415, "The selected file must be a CSV.");

    string text;
    using (var reader = new StreamReader(file.OpenReadStream(), new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true))
    {
        try { text = await reader.ReadToEndAsync(); }
        catch (DecoderFallbackException) { return Problem(415, "The selected file must be saved as UTF-8 CSV."); }
    }
    var result = validator.Validate(text);
    // Counts only. Row contents, names and UPNs are never logged.
    log.LogInformation("Validated a file: {Rows} rows, {Errors} errors, {Queries} queries", result.RowCount, result.Errors.Count, result.Queries.Count);
    return Results.Ok(result);
}).RequireRateLimiting("validate").DisableAntiforgery();

app.MapPost("/api/explain", (ExplainRequest body, ExplainService explain) => Results.Ok(explain.Explain(body)));

app.MapGet("/api/guidance/search", (string? q, int? limit, GuidanceEngine guidance) =>
    Results.Ok(guidance.Search(q, limit ?? 5)));

app.MapPost("/api/ask", (AskBody body, GuidanceEngine guidance) => Results.Ok(guidance.Ask(body.Question)));

app.MapGet("/api/synthetic", (int? pupils, bool? seedErrors) =>
    Results.File(Encoding.UTF8.GetBytes(SyntheticFileGenerator.Generate(pupils ?? 20, seedErrors ?? true)),
        "text/csv", "synthetic-school-census.csv"));

app.Run();

static string ClientKey(HttpContext ctx) => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

static IResult Problem(int status, string detail) => Results.Problem(detail: detail, statusCode: status);

public sealed record AskBody(string? Question);

public partial class Program;
